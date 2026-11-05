// Compiled only into the generated diagnostic harness, never the application.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;

static class StageProbe
{
 static readonly ConcurrentDictionary<string,(long Ticks,long Bytes,long Calls)> totals=new();
 static readonly ConcurrentDictionary<string,byte> first=new();
 static readonly ConcurrentDictionary<string,byte> payloadFirst=new();
 static long commandAt=Stopwatch.GetTimestamp();
 static string command="startup";
 static readonly string log=Environment.GetEnvironmentVariable("LANMSG_STAGE_LOG")??throw new Exception("LANMSG_STAGE_LOG missing");
 static StageProbe(){AppDomain.CurrentDomain.ProcessExit+=(_,_)=>Dump();}
 public static void Mark(string name){command=name;Interlocked.Exchange(ref commandAt,Stopwatch.GetTimestamp());}
 public static void First(string id,long done,long size){if(done>0&&first.TryAdd(id,0))File.AppendAllText(log,$"FIRST_PROGRESS|command={command}|id={id}|bytes={done}|total={size}|ms={Stopwatch.GetElapsedTime(Interlocked.Read(ref commandAt)).TotalMilliseconds:F3}\n");}
 public static void Payload(string label,int bytes){if(bytes>0&&label.StartsWith("payload/")&&payloadFirst.TryAdd(label,0))File.AppendAllText(log,$"FIRST_PAYLOAD_READ|{label}|bytes={bytes}|ms={Stopwatch.GetElapsedTime(Interlocked.Read(ref commandAt)).TotalMilliseconds:F3}\n");}
 public static void Add(string label,long start,long bytes=0){long ticks=Stopwatch.GetTimestamp()-start;totals.AddOrUpdate(label,(ticks,bytes,1),(_,old)=>(old.Ticks+ticks,old.Bytes+bytes,old.Calls+1));}
 sealed class Scope(string label):IDisposable{readonly long start=Stopwatch.GetTimestamp();public void Dispose()=>Add(label,start);}
 public static IDisposable Measure(string label)=>new Scope(label);
 public static FileStream OpenRead(string path)=>new StageFile(path,FileMode.Open,FileAccess.Read,FileShare.Read);
 public static byte[] HashData(byte[] bytes){using var t=Measure("hash-data");return SHA256.HashData(bytes);}
 public static byte[] HashData(Stream stream){using var t=Measure("hash-stream-inclusive-read");return SHA256.HashData(stream);}
 public static async ValueTask<byte[]> HashDataAsync(Stream stream,CancellationToken token=default){using var t=Measure("hash-stream-inclusive-read");return await SHA256.HashDataAsync(stream,token);}
 static void Dump(){using var writer=new StreamWriter(log,true);foreach(var pair in totals.OrderBy(x=>x.Key))writer.WriteLine($"STAGE|{pair.Key}|calls={pair.Value.Calls}|bytes={pair.Value.Bytes}|inclusiveMs={pair.Value.Ticks*1000.0/Stopwatch.Frequency:F3}");}
}
sealed class StageHash:IDisposable
{
 readonly IncrementalHash inner;
 StageHash(HashAlgorithmName name)=>inner=IncrementalHash.CreateHash(name);
 public static StageHash CreateHash(HashAlgorithmName name)=>new(name);
 public void AppendData(byte[] bytes,int offset,int count){using var t=StageProbe.Measure("hash-update");inner.AppendData(bytes,offset,count);}
 public void AppendData(byte[] bytes)=>AppendData(bytes,0,bytes.Length);
 public byte[] GetHashAndReset(){using var t=StageProbe.Measure("hash-final");return inner.GetHashAndReset();}
 public void Dispose()=>inner.Dispose();
}
sealed class StageFile:FileStream
{
 readonly string label;
 readonly AsyncLocal<int> nesting=new();
 public StageFile(string path,FileMode mode,FileAccess access,FileShare share=FileShare.None,int buffer=4096,bool async=false):base(path,mode,access,share,buffer,async)=>label=Path.GetFileName(path);
 public StageFile(string path,FileMode mode,FileAccess access,FileShare share,int buffer,FileOptions options):base(path,mode,access,share,buffer,options)=>label=Path.GetFileName(path);
 public override int Read(byte[] b,int o,int n){long t=Stopwatch.GetTimestamp();bool outer=nesting.Value++==0;try{int read=base.Read(b,o,n);if(outer)StageProbe.Add("file-read/"+label,t,read);return read;}finally{nesting.Value--;}}
 public override async ValueTask<int> ReadAsync(Memory<byte> b,CancellationToken token=default){long t=Stopwatch.GetTimestamp();bool outer=nesting.Value++==0;try{int read=await base.ReadAsync(b,token);if(outer)StageProbe.Add("file-read/"+label,t,read);return read;}finally{nesting.Value--;}}
 public override void Write(byte[] b,int o,int n){long t=Stopwatch.GetTimestamp();bool outer=nesting.Value++==0;try{base.Write(b,o,n);if(outer)StageProbe.Add("file-write/"+label,t,n);}finally{nesting.Value--;}}
 public override void Write(ReadOnlySpan<byte> b){long t=Stopwatch.GetTimestamp();bool outer=nesting.Value++==0;try{base.Write(b);if(outer)StageProbe.Add("file-write/"+label,t,b.Length);}finally{nesting.Value--;}}
 public override async ValueTask WriteAsync(ReadOnlyMemory<byte> b,CancellationToken token=default){long t=Stopwatch.GetTimestamp();bool outer=nesting.Value++==0;try{await base.WriteAsync(b,token);if(outer)StageProbe.Add("file-write/"+label,t,b.Length);}finally{nesting.Value--;}}
}
sealed class StageStream(Stream inner,string label):Stream
{
 public override bool CanRead=>inner.CanRead;public override bool CanWrite=>inner.CanWrite;public override bool CanSeek=>inner.CanSeek;public override bool CanTimeout=>inner.CanTimeout;
 public override long Length=>inner.Length;public override long Position{get=>inner.Position;set=>inner.Position=value;}
 public override int ReadTimeout{get=>inner.ReadTimeout;set=>inner.ReadTimeout=value;}public override int WriteTimeout{get=>inner.WriteTimeout;set=>inner.WriteTimeout=value;}
 public override void Flush()=>inner.Flush();public override long Seek(long offset,SeekOrigin origin)=>inner.Seek(offset,origin);public override void SetLength(long value)=>inner.SetLength(value);
 public override int Read(byte[] b,int o,int n){long t=Stopwatch.GetTimestamp();int read=inner.Read(b,o,n);StageProbe.Add(label+"-read",t,read);return read;}
 public override void Write(byte[] b,int o,int n){long t=Stopwatch.GetTimestamp();inner.Write(b,o,n);StageProbe.Add(label+"-write",t,n);}
 public override async ValueTask<int> ReadAsync(Memory<byte> b,CancellationToken token=default){long t=Stopwatch.GetTimestamp();int read=await inner.ReadAsync(b,token);StageProbe.Add(label+"-read",t,read);StageProbe.Payload(label,read);return read;}
 public override async ValueTask WriteAsync(ReadOnlyMemory<byte> b,CancellationToken token=default){long t=Stopwatch.GetTimestamp();await inner.WriteAsync(b,token);StageProbe.Add(label+"-write",t,b.Length);}
 protected override void Dispose(bool disposing){if(disposing)inner.Dispose();base.Dispose(disposing);}
}
