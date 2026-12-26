using System.Diagnostics;
using System.Threading.Channels;

namespace LanMessenger;

internal static class LinuxProcess
{
    public static Process Start(string command,IEnumerable<string> arguments,bool input=false,bool output=false)
    {
        var info=new ProcessStartInfo(command){UseShellExecute=false,RedirectStandardInput=input,RedirectStandardOutput=output,RedirectStandardError=true};
        foreach(var arg in arguments)info.ArgumentList.Add(arg);
        var process=Process.Start(info)??throw new IOException($"Could not start {command}.");
        // Always drain diagnostic output so a full stderr pipe cannot deadlock media.
        process.ErrorDataReceived+=(_,_)=>{}; process.BeginErrorReadLine();
        return process;
    }
    public static void Stop(Process? process) { if(process==null)return;try{if(!process.HasExited)process.Kill(true);}catch{} process.Dispose(); }
}

// PulseAudio protocol is also supported by PipeWire's Pulse server on modern Mint.
public sealed class CallAudioCapture : IDisposable
{
    public const int FrameBytes=640;
    public event Action<byte[]>? FrameReady;
    public event Action? DeviceFailed;
    Process? process; readonly CancellationTokenSource stop=new();
    public void Start() {
        if(process!=null)return;
        process=LinuxProcess.Start("parec",["--raw","--format=s16le","--rate=16000","--channels=1","--latency-msec=40","--client-name=LAN Messenger"],output:true);
        var stream=process.StandardOutput.BaseStream;
        _=Task.Run(async()=>{try{while(!stop.IsCancellationRequested){var frame=new byte[FrameBytes];await stream.ReadExactlyAsync(frame,stop.Token);FrameReady?.Invoke(frame);}}catch{if(!stop.IsCancellationRequested)DeviceFailed?.Invoke();}});
    }
    public void Dispose(){stop.Cancel();LinuxProcess.Stop(process);process=null;}
}
public sealed class CallAudioPlayback : IDisposable
{
    public event Action? DeviceFailed;
    readonly Channel<byte[]> queue=Channel.CreateBounded<byte[]>(new BoundedChannelOptions(25){FullMode=BoundedChannelFullMode.DropOldest,SingleReader=true});
    readonly CancellationTokenSource stop=new(); Process? process;
    public void Start(){
        if(process!=null)return;
        process=LinuxProcess.Start("pacat",["--raw","--format=s16le","--rate=16000","--channels=1","--latency-msec=60","--client-name=LAN Messenger"],input:true);
        var stream=process.StandardInput.BaseStream;
        _=Task.Run(async()=>{try{await foreach(var frame in queue.Reader.ReadAllAsync(stop.Token)){await stream.WriteAsync(frame,stop.Token);}}catch{if(!stop.IsCancellationRequested)DeviceFailed?.Invoke();}});
    }
    public void Enqueue(byte[] frame){if(!stop.IsCancellationRequested)queue.Writer.TryWrite(frame);}
    public void Dispose(){stop.Cancel();queue.Writer.TryComplete();LinuxProcess.Stop(process);process=null;}
}
