using System.Globalization;
using System.Text;
namespace LanMessenger;

// Text conventions shared by the message list, the conversation preview, replies and search.
// Android has the same rules in its own MessageText class; both sides must agree on the quote
// format because it travels as ordinary message text.
public static class MessageText
{
    public const int MaxLength=2000,ExcerptLength=100;

    static string OneLine(string text)
    {
        var line=new StringBuilder(Math.Min(text.Length,ExcerptLength*2));bool space=false;
        foreach(var c in text){
            if(char.IsWhiteSpace(c)||char.IsControl(c)){space=line.Length>0;continue;}
            if(space){line.Append(' ');space=false;}
            line.Append(c);
        }
        return line.ToString();
    }
    static string Cut(string text,int length)
    {
        if(text.Length<=length)return text;
        int end=length-1;if(char.IsHighSurrogate(text[end-1]))end--;
        return text[..end].TrimEnd()+"…";
    }
    public static string Excerpt(PeerEngine.Message m)
    {
        if(VoiceMarker.TryParse(m.FileName,out _))return "Voice message";
        if(m.FileName.Length>0)return Cut(OneLine(m.FileName),ExcerptLength);
        return Cut(OneLine(SplitQuote(m.Text).Body),ExcerptLength);
    }
    public static string QuoteLine(string name,PeerEngine.Message m)=>"> "+OneLine(name)+": "+Excerpt(m);
    // A quote with nothing written under it is not a reply, so it is not sent, unless a file or a
    // voice message is the answer.
    public static string Reply(string quoteLine,string body,bool file=false)=>quoteLine.Length==0?body:string.IsNullOrWhiteSpace(body)?file?quoteLine:"":quoteLine+"\n"+body.Trim();
    // A leading "> " line followed by at least one more line is a quoted reply.
    public static (string Quote,string Body) SplitQuote(string text)
    {
        if(!text.StartsWith("> ",StringComparison.Ordinal))return ("",text);
        int end=text.IndexOf('\n');
        if(end<3)return ("",text);
        var body=text[(end+1)..].Trim();
        return body.Length==0?("",text):(text[2..end].Trim(),body);
    }
    // With a file, a quote line alone is a reply too: the file is what answers it.
    public static (string Quote,string Body) SplitQuote(PeerEngine.Message m)
    {
        var parts=SplitQuote(m.Text);var line=m.Text.Trim();
        return m.FileName.Length>0&&parts.Quote.Length==0&&line.Length>2&&line.StartsWith("> ",StringComparison.Ordinal)&&!line.Contains('\n')?(line[2..].Trim(),""):parts;
    }

    // Case-insensitive matching that also ignores Arabic vowel marks, tatweel and the letter
    // hamza and the letter variants people type interchangeably (أ إ آ ا, ى ي, ة ه).
    public static string Fold(string text)
    {
        var result=new StringBuilder(text.Length);
        foreach(var c in text){
            if(c is >='\u064B' and <='\u065F' or '\u0670' or '\u0640' or '\u0621')continue;
            result.Append(c switch{'\u0622' or '\u0623' or '\u0625' or '\u0671'=>'\u0627','\u0624'=>'\u0648','\u0649' or '\u0626'=>'\u064A','\u0629'=>'\u0647',_=>char.ToLowerInvariant(c)});
        }
        return result.ToString();
    }

    // The direction of the first strong character, as chat apps do for mixed-language threads.
    public static bool IsRightToLeft(string text)
    {
        foreach(var rune in text.EnumerateRunes()){
            int c=rune.Value;
            if(c is >=0x0590 and <=0x08FF or >=0xFB1D and <=0xFDFF or >=0xFE70 and <=0xFEFC)
                if(Rune.IsLetter(rune))return true;
                else continue;
            if(Rune.IsLetter(rune))return false;
        }
        return false;
    }

    public static string DayLabel(DateTime day,DateTime today)
        =>day.Date==today.Date?"Today":day.Date==today.Date.AddDays(-1)?"Yesterday":
          day.ToString(day.Year==today.Year?"dddd, MMM d":"MMM d, yyyy",CultureInfo.InvariantCulture);
}

public sealed partial class PeerEngine
{
    // One result and how many messages from the end it sits, so the view can load far enough back.
    public sealed record SearchHit(Message Message,int FromEnd);
    public SearchHit[] Search(string conversation,string query,int limit=200)
    {
        var wanted=MessageText.Fold(query.Trim());if(wanted.Length==0||limit<=0)return [];
        Message[] source;lock(gate)source=messages.Where(m=>m.GroupId.Length>0?m.GroupId==conversation:m.From==conversation||m.To==conversation).ToArray();
        var seen=new HashSet<(string,string)>();var distinct=new List<Message>();
        foreach(var m in source)if(seen.Add((m.From,m.Id)))distinct.Add(m);
        var hits=new List<SearchHit>();
        for(int i=distinct.Count-1;i>=0&&hits.Count<limit;i--){var m=distinct[i];
            if(CallLogMarker.TryParse(m.FileName)!=null)continue;
            var name=VoiceMarker.TryParse(m.FileName,out _)?"Voice message":m.FileName;
            if(MessageText.Fold(m.Text).Contains(wanted,StringComparison.Ordinal)||name.Length>0&&MessageText.Fold(name).Contains(wanted,StringComparison.Ordinal))hits.Add(new(m,distinct.Count-i));
        }
        return hits.ToArray();
    }

    // How many messages from the end this one sits now, or 0 when it is not in the conversation.
    public int FromEnd(string conversation,string from,string id)
    {
        lock(gate){
            var seen=new HashSet<(string,string)>();int at=0;
            foreach(var m in messages)if((m.GroupId.Length>0?m.GroupId==conversation:m.From==conversation||m.To==conversation)&&seen.Add((m.From,m.Id))&&m.From==from&&m.Id==id)at=seen.Count;
            return at==0?0:seen.Count-at+1;
        }
    }

    // Removes one message from this device only. This device stops sending it, but other devices
    // keep their copies and group members can pass theirs on. The id stays hidden so a retransmission
    // or a group sync cannot bring it back.
    public void DeleteMessage(string from,string id)
    {
        Message[] removed;
        using(WriteState()){
            removed=messages.Where(m=>m.From==from&&m.Id==id).ToArray();if(removed.Length==0)return;
            var old=messages.ToArray();var key=from+"/"+id;bool added=hidden.Add(key);
            messages.RemoveAll(m=>m.From==from&&m.Id==id);
            try{Save();}catch{messages.Clear();messages.AddRange(old);if(added)hidden.Remove(key);throw;}
            try{Save();} // Replace the backup too; deleted content must not return on recovery.
            finally{if(removed[0].FileName.Length>0)DeleteTransfer(removed[0]);}
        }
        Notify();
    }

    public static bool CanForward(Message m)=>CallLogMarker.TryParse(m.FileName)==null;
    // Sends an existing message to another conversation as a new message from this device.
    public async Task ForwardAsync(Message m,string conversation)
    {
        if(!CanForward(m))throw new IOException("Call history cannot be forwarded.");
        var text=MessageText.SplitQuote(m).Body;
        if(m.FileName.Length==0){await QueueContentAsync(conversation,text,"",null,0,null);return;}
        if(!HasAttachment(m))throw new IOException("Download this file before forwarding it.");
        if(m.FileSize>MaxFileSize)throw new IOException("Files over 1 GB cannot be forwarded. Send the saved copy with Fast file.");
        var id=Guid.NewGuid().ToString();
        // A voice message's name carries its own message id, so it gets a new one.
        var name=VoiceMarker.TryParse(m.FileName,out _)?VoiceMarker.FileName(id):m.FileName;
        await QueueContentAsync(conversation,text,name,OpenContent(m),(int)m.FileSize,null,id,m.FileHash);
    }
}
