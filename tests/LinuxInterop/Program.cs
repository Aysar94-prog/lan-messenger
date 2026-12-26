using LanMessenger;
using System.Text;
using System.Text.Json;

// Actual Windows DPAPI, TLS and winmm/SIPSorcery adapters, in an isolated profile.
// This is a test peer, not a production UI or an automatic trust mechanism.
using var engine=new PeerEngine(args[0],"Windows interoperability test",new WindowsProtector());
var calls=new CallController(engine,new CallSettings(args[0])){MediaFactory=new WebRtcCallMedia.Factory()};
engine.CallConnectReceived+=(peer,stream,_)=>CallChannel.AdoptIncoming(stream,peer,calls);
engine.CallEngineOffline+=calls.OnOffline;
engine.Start("0.0.0.0",int.Parse(args[1]),45989);
Console.WriteLine("READY\t"+engine.Id);
string? line;while((line=Console.ReadLine())!=null){try{var a=line.Split('\t');switch(a[0]){
    case "STOP":calls.Shutdown();return;
    case "ADD":await engine.AddAddress(a[1]);break;
    case "PEERS":Console.WriteLine(JsonSerializer.Serialize(engine.Peers));break;
    case "CODE":Console.WriteLine("CODE\t"+engine.PairingCode(a[1]));break;
    case "VERIFY":engine.Verify(a[1],a[2]);break;
    case "SEND":engine.Queue(a[1],Encoding.UTF8.GetString(Convert.FromBase64String(a[2])));break;
    case "FILE":await engine.QueueFileFromPathAsync(a[1],a[2],a[3]);break;
    case "FAST":await engine.QueueFastFileAsync(a[1],a[2],a[3]);break;
    case "DOWNLOAD":await engine.DownloadToAsync(engine.Messages(a[1]).First(m=>m.Id==a[2]),a[3]);break;
    case "READ":engine.MarkRead(a[1]);break;
    case "MESSAGES":Console.WriteLine(JsonSerializer.Serialize(engine.Messages(a[1])));break;
    case "CALL":calls.StartCall(a[1],new Transport(engine,calls,a[1]),false,true);break;
    case "ACCEPT":await calls.AcceptAsync();break;
    case "HANGUP":calls.Hangup();break;
    case "CALLSTATE":Console.WriteLine(JsonSerializer.Serialize(calls.Snapshot()));break;
}Console.WriteLine("END");}catch(Exception e){Console.WriteLine("ERROR\t"+e.Message);Console.WriteLine("END");}}
calls.Shutdown();
sealed class Transport(PeerEngine engine,CallController calls,string peer):CallController.ITransportFactory{public CallController.ITransport Open(string id)=>CallChannel.OpenOutgoing(engine.OpenCallConnectionAsync(peer,id).GetAwaiter().GetResult(),peer,id,calls);}
