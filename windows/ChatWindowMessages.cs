using System.Globalization;
namespace LanMessenger;
sealed partial class ChatWindow
{
    // Mnemonics are off: an "&" in a name or message is text, not a shortcut marker.
    static Label MessageLabel(string text,float size,Color color,int width,bool bold=false)=>new(){Text=text,AutoSize=true,UseMnemonic=false,MaximumSize=new Size(width,0),Font=Theme.Font(size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,Margin=new Padding(0,2,0,2)};
    internal static void StyleFlat(Button b)
    {
        b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=1;b.FlatAppearance.BorderColor=Theme.Border;b.BackColor=Theme.Pill;b.ForeColor=Theme.Ink;b.Cursor=Cursors.Hand;
    }

    // Usable width of one row in the feed; the scroll bar's room is always reserved so that its
    // appearance never rewraps the messages.
    int RowWidth=>Math.Max(S(280),feed.Width-SystemInformation.VerticalScrollBarWidth-feed.Padding.Horizontal-2);
    int BubbleWidth=>Math.Min(S(560),RowWidth*3/4);
    static string Clock(long time)=>DateTimeOffset.FromUnixTimeMilliseconds(time).LocalDateTime.ToString("HH:mm",CultureInfo.InvariantCulture);

    // A call-history entry (PeerEngine.AppendCallLog) renders as a centered system-style pill, not
    // a chat bubble — no sender name, no delivery ticks — as Android does.
    Control? CallLogCard(PeerEngine.Message message)
    {
        var info=CallLogMarker.TryParse(message.FileName);
        if(info==null)return null;
        var name=engine.DisplayName(message.From==engine.Id?message.To:message.From);
        bool missed=!info.IsCaller&&!info.Connected;
        string label=missed?"Missed call":(info.IsCaller?"You called "+name:name+" called you")+(info.Connected?" · "+FormatCallDuration(info.DurationMs):" · No answer");
        var row=new FlowLayoutPanel{WrapContents=false,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Anchor=AnchorStyles.Top,Margin=new Padding(0,S(8),0,S(4)),BackColor=Theme.ChatBg,ContextMenuStrip=messageMenu};
        row.Controls.Add(new PillLabel{Text=label+"  ·  "+Clock(message.Time),AutoSize=true,UseMnemonic=false,MaximumSize=new Size(BubbleWidth,0),Font=Theme.Font(9.5f),ForeColor=missed?Theme.Danger:Theme.Muted,BackColor=Theme.Pill,Padding=new Padding(S(12),S(6),S(12),S(6)),Margin=Padding.Empty});
        return row;
    }
    static string FormatCallDuration(long ms){var s=Math.Max(0,ms/1000);return s>=3600?$"{s/3600}:{(s%3600)/60:D2}:{s%60:D2}":$"{s/60}:{s%60:D2}";}

    Control DaySeparator(string text)=>new PillLabel{Text=text,AutoSize=true,Anchor=AnchorStyles.Top,Font=Theme.Font(9,FontStyle.Bold),ForeColor=Theme.Muted,BackColor=Theme.Pill,Padding=new Padding(S(12),S(4),S(12),S(4)),Margin=new Padding(0,S(10),0,S(6))};

    Control MessageCard(PeerEngine.Message message)
    {
        if(CallLogCard(message) is {} callLog)return callLog;
        bool mine=message.From==engine.Id;int width=BubbleWidth,inner=width-S(24);
        var card=new MessageBubble{FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,MinimumSize=new Size(S(76),0),MaximumSize=new Size(width,0),Padding=new Padding(S(12),S(7),S(12),S(6)),BackColor=mine?Theme.Mine:Theme.Other,Radius=S(14),Mine=mine,Anchor=AnchorStyles.Top|(mine?AnchorStyles.Right:AnchorStyles.Left),ContextMenuStrip=messageMenu};
        card.SetRun(false,S(10),S(2));
        // Only a group needs to say who wrote each message.
        if(message.GroupId.Length>0&&!mine){var name=MessageLabel(engine.DisplayName(message.From),9.5f,Theme.Name(message.From),inner,true);name.Margin=new Padding(0,0,0,S(2));card.Controls.Add(name);card.Sender=name;}
        var (quote,body)=MessageText.SplitQuote(message.Text);
        if(quote.Length>0)AddQuote(card,quote,inner);
        if(message.FileName.Length==0)AddText(card,body,inner);
        // "Normal" is assumed here since the UI cannot see actual store type before a fetch
        // attempt (see PLAN-VOICE-MESSAGES-WINDOWS.md's W06 note); the id-match half of
        // Classify still correctly routes a mismatched marker straight to the ordinary
        // attachment branch below, matching marker-mismatched in the shared fixture manifest.
        //
        // Routed for the sender's own sent message too (no `!mine` gate), matching Android
        // 2.2.2's identical change: the sender should see a proper voice-message player, not a
        // generic file entry, for a message they just sent. ClassifyVoiceMessage needs no
        // change for this — the sender's own message always already has the attachment locally
        // right after sending, so it resolves straight to Playable/Invalid, never touching the
        // Candidate/Fetching/Unavailable retrieval states that only apply to a peer's recording.
        else if(VoiceMarker.Classify(message.FileName,"Normal",message.Id)==VoiceMarkerClassification.Candidate&&AddVoiceCard(card,message,width))AddText(card,body,inner);
        else{AddFile(card,message,inner);AddText(card,body,inner);}
        var statusLabel=MessageLabel("",8.5f,Theme.Muted,inner);statusLabel.Anchor=AnchorStyles.Right;statusLabel.Margin=new Padding(S(16),0,0,0);statusLabels[message.From+"/"+message.Id]=statusLabel;card.Controls.Add(statusLabel);
        SetStatus(message,statusLabel);
        return card;
    }
    void AddQuote(Control card,string quote,int width)
    {
        var font=Theme.Font(9.5f);int natural=TextRenderer.MeasureText(quote,font,Size.Empty,TextFormatFlags.NoPrefix).Width+S(26);
        card.Controls.Add(new QuoteLabel{Text=quote,Font=font,AutoSize=false,Size=new Size(Math.Min(width,natural),S(30)),TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(S(10),0,S(10),0),Margin=new Padding(0,S(2),0,S(4)),
            BackColor=Theme.Blend(card.BackColor,Theme.Ink,0.07),ForeColor=Theme.Ink,RightToLeft=MessageText.IsRightToLeft(quote)?RightToLeft.Yes:RightToLeft.No});
    }
    void AddText(Control card,string text,int width)
    {
        if(text.Length==0)return;
        var links=Links(text).ToArray();Label label;
        if(links.Length==0)label=MessageLabel(text,11.5f,Theme.Ink,width);
        else{
            var linked=new LinkLabel{Text=text,AutoSize=true,UseMnemonic=false,MaximumSize=new Size(width,0),Font=Theme.Font(11.5f),ForeColor=Theme.Ink,LinkColor=Theme.AccentText,ActiveLinkColor=Theme.Ink,LinkBehavior=LinkBehavior.AlwaysUnderline,Margin=new Padding(0,2,0,2)};
            linked.Links.Clear();foreach(var (start,url) in links)linked.Links.Add(start,url.Length,url);
            linked.LinkClicked+=(_,e)=>{if(e.Button==MouseButtons.Left&&e.Link?.LinkData is string url)OpenLink(url);};label=linked;
        }
        if(MessageText.IsRightToLeft(text)){label.RightToLeft=RightToLeft.Yes;label.Anchor=AnchorStyles.Right;}
        card.Controls.Add(label);
    }
    void AddFile(MessageBubble card,PeerEngine.Message message,int inner)
    {
        int thumbWidth=Math.Min(S(420),inner);var thumbKey=ThumbKey(message,thumbWidth,S(320));
        var thumbnail=CachedThumbnail(message,thumbKey,thumbWidth,S(320));
        if(thumbnail!=null){
            // The picture is the content: it takes its own proportions and opens on a click.
            var picture=new PictureBox{Image=thumbnail,SizeMode=PictureBoxSizeMode.Zoom,Size=new Size(Math.Max(S(120),thumbnail.Width),Math.Max(S(60),thumbnail.Height)),Cursor=Cursors.Hand,Margin=new Padding(0,S(3),0,S(3)),AccessibleName="Open "+message.FileName};
            picture.Click+=(_,e)=>{if(e is not MouseEventArgs{Button:MouseButtons.Right})PreviewImage(message);};picture.Disposed+=(_,_)=>thumbnails.Release(thumbKey);card.Controls.Add(picture);
            var caption=MessageLabel($"{message.FileName}  ·  {FormatSize(message.FileSize)}",9,Theme.Muted,Math.Max(S(120),thumbnail.Width));caption.Cursor=Cursors.Hand;caption.Click+=(_,e)=>{if(e is not MouseEventArgs{Button:MouseButtons.Right})_=FileAction(message);};card.Controls.Add(caption);
            return;
        }
        var row=new FlowLayoutPanel{FlowDirection=FlowDirection.LeftToRight,WrapContents=false,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=new Padding(0,S(3),0,S(3))};
        row.Controls.Add(new IconTile{Glyph=FileGlyph(message.FileName),Size=new Size(S(42),S(42)),Margin=new Padding(0,0,S(10),0)});
        var details=new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=Padding.Empty};
        var fileLabel=MessageLabel(message.FileName,10.5f,Theme.Ink,inner-S(56),true);fileLabel.Margin=Padding.Empty;fileLabel.Cursor=Cursors.Hand;fileLabel.Click+=(_,e)=>{if(e is not MouseEventArgs{Button:MouseButtons.Right})_=FileAction(message);};details.Controls.Add(fileLabel);
        details.Controls.Add(MessageLabel(FormatSize(message.FileSize),9,Theme.Muted,inner-S(56)));row.Controls.Add(details);card.Controls.Add(row);
        var actions=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=new Padding(0,S(2),0,S(4))};
        actions.Controls.Add(FileButton(message));card.Controls.Add(actions);
    }
    RoundButton FileButton(PeerEngine.Message message)
    {
        var button=new RoundButton{Text=engine.HasAttachment(message)?"Open":engine.Downloading(message)?"Pause":engine.PendingDestination(message).Length>0?"Resume":"Download",AutoSize=true,Font=Theme.Font(9,FontStyle.Bold),Margin=Padding.Empty};
        button.Primary=button.Text is "Download" or "Resume";button.AccessibleName=button.Text+" "+message.FileName;button.Click+=async(_,_)=>await FileAction(message);return button;
    }
    static string FileGlyph(string name)=>Path.GetExtension(name).ToLowerInvariant() switch{
        ".zip" or ".7z" or ".rar" or ".gz" or ".tar"=>"\uE8B7",
        ".mp4" or ".mkv" or ".mov" or ".avi" or ".webm"=>"\uE714",
        ".mp3" or ".wav" or ".flac" or ".m4a" or ".ogg" or ".aac"=>"\uE8D6",
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp"=>"\uEB9F",
        _=>"\uE8A5"};
    void SetStatus(PeerEngine.Message message,Label label)
    {
        bool mine=message.From==engine.Id;var text=Clock(message.Time);var color=Theme.Muted;
        if(mine){
            bool seen=message.Status.StartsWith("Seen"),delivered=message.Status.StartsWith("Delivered");
            // The two final states are the familiar ticks; anything else (queued, or part of a
            // group) also needs its words.
            var words=message.Status is "Seen" or "Delivered"?"":" "+message.Status;
            if(message.Status=="Queued"&&message.FileName.Length>0&&transferProgress.TryGetValue(message.Id,out var progress)&&progress.total>0)words=$" Sending {progress.done*100/progress.total}%";
            text+=(seen||delivered?"  ✓✓":"  ✓")+words;if(seen)color=Theme.Seen;
            label.AccessibleName=Clock(message.Time)+", "+message.Status;
        }else if(engine.Downloading(message))text+=transferProgress.TryGetValue(message.Id,out var p)&&p.total>0?$"  ·  Downloading {p.done*100/p.total}%":"  ·  Waiting for sender…";
        if(label.Text!=text)label.Text=text;if(label.ForeColor!=color)label.ForeColor=color;
    }
    void UpdateTransferLabels(){if(selected==null)return;foreach(var pair in cards.Values)if(statusLabels.TryGetValue(pair.message.From+"/"+pair.message.Id,out var label))SetStatus(pair.message,label);}
    // Guarded by size: decoding an inline thumbnail means fully decrypting the attachment into
    // memory (ReadAttachment), which must stay off the table for anything near the 1 GB cap —
    // rendering a whole conversation's history would otherwise decrypt every large file in it.
    Image? TryImageThumbnail(PeerEngine.Message message,int maxWidth,int maxHeight){if(message.FileSize>ThumbnailPreviewCap)return null;try{return TryImageThumbnail(engine.ReadAttachment(message),maxWidth,maxHeight);}catch{return null;}}
    // Bounded LRU access for decoded attachment thumbnails (plan W05). Non-image files are
    // skipped without any read attempt. Keys cover owner message, hash, and preview size.
    string ThumbKey(PeerEngine.Message m,int w,int h)=>selected+"/"+m.From+"/"+m.Id+"/"+m.FileHash+"/"+w+"x"+h;
    Image? CachedThumbnail(PeerEngine.Message m,string key,int w,int h)
    {
        if(m.FileName.Length==0||!PeerEngine.IsImageAttachment(m))return null;
        return thumbnails.Acquire(key,selected!,()=>TryImageThumbnail(m,w,h));
    }
    static Image? TryImageThumbnail(byte[] data,int maxWidth,int maxHeight){try{using var stream=new MemoryStream(data);using var source=Image.FromStream(stream);if((long)source.Width*source.Height>32000000)throw new IOException();double scale=Math.Min(1,Math.Min((double)maxWidth/source.Width,(double)maxHeight/source.Height));var result=new Bitmap(Math.Max(1,(int)(source.Width*scale)),Math.Max(1,(int)(source.Height*scale)));using var graphics=Graphics.FromImage(result);graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;graphics.DrawImage(source,new Rectangle(0,0,result.Width,result.Height));return result;}catch{return null;}}
    static string FormatSize(long bytes)=>bytes>=1L<<30?$"{bytes/1073741824.0:0.##} GB":bytes>=1024*1024?$"{bytes/1024.0/1024.0:0.#} MB":$"{bytes/1024.0:0.#} KB";
}
