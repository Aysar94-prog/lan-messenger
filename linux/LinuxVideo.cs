using System.Buffers.Binary;
using System.Diagnostics;
using System.Threading.Channels;
using SIPSorcery.Net;
using SIPSorceryMedia.Abstractions;

namespace LanMessenger;

// Video owns a separate DTLS/SRTP connection. FFmpeg is a local VP8 codec/capture
// process, never a signaling server. No camera is opened until the consent gate passes.
public sealed class LinuxVideo : ICallVideoMedia
{
    RTCPeerConnection? pc; long generation; Func<bool> captureGate=()=>false;
    ICallVideoMediaListener? listener;
    ICallVideoFrameSink? local,remote;
    Process? camera; IvfDecoder? localDecoder,remoteDecoder;
    CancellationTokenSource? captureStop;
    readonly string? testPattern;
    public LinuxVideo(string? testPattern=null){this.testPattern=testPattern;}
    public void Initialize(long gen,Func<bool> gate){
        Dispose(); generation=gen; captureGate=gate;
        pc=new RTCPeerConnection(null);
        pc.addTrack(new MediaStreamTrack(new VideoFormat(VideoCodecsEnum.VP8,100),MediaStreamStatusEnum.SendRecv));
        pc.onicecandidate+=c=>{if(c!=null)listener?.OnIce(gen,c.candidate,c.sdpMid,c.sdpMLineIndex);};
        pc.onconnectionstatechange+=state=>{if(generation!=gen)return;if(state==RTCPeerConnectionState.connected)listener?.OnReady(gen);else if(state==RTCPeerConnectionState.failed)listener?.OnError(gen,"Video transport failed.");};
        remoteDecoder=new IvfDecoder(frame=>remote?.OnFrame(frame));
        pc.OnVideoFrameReceived+=(_,_,bytes,_)=>{if(generation==gen)remoteDecoder?.Enqueue(bytes);};
    }
    RTCPeerConnection Current(long gen)=>gen==generation&&pc!=null?pc:throw new InvalidOperationException("Stale video generation.");
    public string CreateOffer(long gen){var p=Current(gen);var offer=p.createOffer(null);p.setLocalDescription(offer).GetAwaiter().GetResult();return offer.sdp;}
    public string CreateAnswer(long gen,string sdp){var p=Current(gen);if(p.setRemoteDescription(new(){type=RTCSdpType.offer,sdp=sdp})!=SetDescriptionResultEnum.OK)throw new IOException("Invalid video offer.");var answer=p.createAnswer(null);p.setLocalDescription(answer).GetAwaiter().GetResult();return answer.sdp;}
    public void SetRemoteAnswer(long gen,string sdp){if(Current(gen).setRemoteDescription(new(){type=RTCSdpType.answer,sdp=sdp})!=SetDescriptionResultEnum.OK)throw new IOException("Invalid video answer.");}
    public void AddIce(long gen,string candidate,string mid,int index)=>Current(gen).addIceCandidate(new(){candidate=candidate,sdpMid=mid,sdpMLineIndex=(ushort)index});
    public void StartCamera(long gen){
        var p=Current(gen);
        if(!captureGate())throw new IOException("Camera capture was not authorized.");
        if(camera!=null)return;
        var args=new List<string>{"-hide_banner","-loglevel","error"};
        if(testPattern!=null)args.AddRange(["-re","-f","lavfi","-i",testPattern]);
        else {
            var device=Directory.GetFiles("/dev","video*").Order().FirstOrDefault()??throw new IOException("No camera is connected.");
            // Acquisition occurs here, after the actual consent recheck.
            if(!captureGate())throw new IOException("Camera permission changed.");
            args.AddRange(["-f","v4l2","-framerate","10","-i",device]);
        }
        args.AddRange(["-an","-vf","scale=320:240","-r","10","-c:v","libvpx","-deadline","realtime","-cpu-used","8","-threads","2","-b:v","350k","-g","20","-f","ivf","pipe:1"]);
        var stop=captureStop=new();var process=camera=LinuxProcess.Start("ffmpeg",args,output:true);
        localDecoder=new IvfDecoder(frame=>local?.OnFrame(frame));
        _=Task.Run(async()=>{
            try{
                var stream=process.StandardOutput.BaseStream;var header=new byte[32];await stream.ReadExactlyAsync(header,stop.Token);
                if(!header.AsSpan(0,4).SequenceEqual("DKIF"u8))throw new IOException("Invalid camera stream.");
                while(!stop.IsCancellationRequested){
                    var frameHeader=new byte[12];await stream.ReadExactlyAsync(frameHeader,stop.Token);
                    int length=BinaryPrimitives.ReadInt32LittleEndian(frameHeader);
                    if(length<=0||length>2*1024*1024)throw new IOException("Camera frame exceeds the limit.");
                    var bytes=new byte[length];await stream.ReadExactlyAsync(bytes,stop.Token);
                    if(gen!=generation||!captureGate())break;
                    p.SendVideo(9000,bytes); localDecoder?.Enqueue(bytes);
                }
            }catch(Exception e){if(!stop.IsCancellationRequested&&gen==generation)listener?.OnCameraStopped(gen);Console.Error.WriteLine("Camera: "+e.Message);}
            finally{if(!stop.IsCancellationRequested&&gen==generation)StopCamera(gen);}
        });
    }
    public void StopCamera(long gen){if(gen!=generation)return;captureStop?.Cancel();LinuxProcess.Stop(camera);camera=null;localDecoder?.Dispose();localDecoder=null;}
    public void SwitchCamera(long gen)=>throw new NotSupportedException("Linux uses the first connected camera.");
    public void AttachLocal(ICallVideoFrameSink? sink)=>local=sink;
    public void DetachLocal(ICallVideoFrameSink? sink){if(ReferenceEquals(local,sink))local=null;}
    public void AttachRemote(ICallVideoFrameSink? sink)=>remote=sink;
    public void DetachRemote(ICallVideoFrameSink? sink){if(ReferenceEquals(remote,sink))remote=null;}
    public ICallVideoRendererLease? AcquireRendererLease()=>null;
    public void SetListener(ICallVideoMediaListener? value)=>listener=value;
    public bool LocalMirror=>false;
    public bool SupportsCameraFacing=>false;
    public void Dispose(long gen){if(gen==generation)Dispose();}
    public void Dispose(){StopCamera(generation);remoteDecoder?.Dispose();remoteDecoder=null;var old=pc;pc=null;generation=0;try{old?.close();old?.Dispose();}catch{}}

    // Keep one decoder per stream, with a bounded input queue and one owned reader.
    // A dropped delta frame waits for the next keyframe before resuming decoding.
    sealed class IvfDecoder : IDisposable
    {
        readonly Channel<byte[]> frames=Channel.CreateBounded<byte[]>(8);
        readonly CancellationTokenSource stop=new(); readonly Action<CallVideoFrame> sink;
        Process? process; volatile bool needKey=true; ulong timestamp;
        public IvfDecoder(Action<CallVideoFrame> sink){this.sink=sink;_=Run();}
        public void Enqueue(byte[] bytes){
            if(bytes.Length==0||bytes.Length>2*1024*1024||stop.IsCancellationRequested)return;
            if(!frames.Writer.TryWrite(bytes))needKey=true;
        }
        async Task Run(){
            try{
                await foreach(var frame in frames.Reader.ReadAllAsync(stop.Token)){
                    var key=(frame[0]&1)==0;
                    if(needKey&&!key)continue;
                    if(key)needKey=false;
                    if(process==null){
                        if(!key||frame.Length<10||frame[3]!=0x9d||frame[4]!=1||frame[5]!=0x2a)continue;
                        int w=BinaryPrimitives.ReadUInt16LittleEndian(frame.AsSpan(6))&0x3fff,h=BinaryPrimitives.ReadUInt16LittleEndian(frame.AsSpan(8))&0x3fff;
                        if(w<1||h<1||w>4096||h>4096)continue;
                        process=LinuxProcess.Start("ffmpeg",["-hide_banner","-loglevel","error","-threads","1","-probesize","32","-analyzeduration","0","-f","ivf","-i","pipe:0","-an","-vf","scale=320:240","-pix_fmt","bgra","-threads","1","-f","rawvideo","pipe:1"],true,true);
                        var header=new byte[32];"DKIF"u8.CopyTo(header);BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(6),32);"VP80"u8.CopyTo(header.AsSpan(8));BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(12),(ushort)w);BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(14),(ushort)h);BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(16),10);BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(20),1);
                        await process.StandardInput.BaseStream.WriteAsync(header,stop.Token);
                        var output=process.StandardOutput.BaseStream;
                        _=Task.Run(async()=>{try{while(!stop.IsCancellationRequested){var bgra=new byte[320*240*4];await output.ReadExactlyAsync(bgra,stop.Token);sink(new(bgra,320,240,1280));}}catch{}});
                    }
                    var fh=new byte[12];BinaryPrimitives.WriteInt32LittleEndian(fh,frame.Length);BinaryPrimitives.WriteUInt64LittleEndian(fh.AsSpan(4),timestamp++);
                    var input=process.StandardInput.BaseStream;await input.WriteAsync(fh,stop.Token);await input.WriteAsync(frame,stop.Token);await input.FlushAsync(stop.Token);
                }
            }catch(Exception e){if(!stop.IsCancellationRequested)Console.Error.WriteLine("Video decoder: "+e.Message);}
        }
        public void Dispose(){stop.Cancel();frames.Writer.TryComplete();LinuxProcess.Stop(process);process=null;}
    }
}
