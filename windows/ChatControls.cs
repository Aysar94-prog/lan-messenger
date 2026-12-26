namespace LanMessenger;
sealed class BufferedFeed : FlowLayoutPanel
{
    public BufferedFeed(){DoubleBuffered=true;}
    // Fired when the user scrolls upward while already at (or above) the top edge — the signal
    // to page in older messages. Guarded by the owning form so it cannot auto-repeat without
    // a fresh gesture.
    public event Action? TopReached;
    public event Action? Scrolled;
    // Buffer the entire child-window subtree: buffering the panel alone leaves
    // native labels/buttons/pictures painted independently during ScrollWindowEx.
    protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle|=0x02000000;return cp;}}
    protected override void OnScroll(ScrollEventArgs e){base.OnScroll(e);Invalidate(true);Scrolled?.Invoke();if(e.NewValue<e.OldValue&&-AutoScrollPosition.Y<=24)TopReached?.Invoke();}
    protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);Invalidate(true);Scrolled?.Invoke();if(e.Delta>0&&-AutoScrollPosition.Y<=24)TopReached?.Invoke();}
    protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);Invalidate(true);}
}
sealed class MessageBubble : FlowLayoutPanel
{
    public MessageBubble(){DoubleBuffered=true;}
    public int Radius=14;
    public bool Mine;
    public Label? Sender;
    bool highlighted,run,placed;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool Highlighted{get=>highlighted;set{if(highlighted==value)return;highlighted=value;Invalidate();}}
    // Messages sent in a row by one person sit closer together, and only the first shows the name.
    public void SetRun(bool value,int gap,int runGap)
    {
        if(placed&&run==value)return;placed=true;run=value;Margin=new Padding(0,value?runGap:gap,0,0);if(Sender!=null)Sender.Visible=!value;Invalidate();
    }
    protected override void OnPaintBackground(PaintEventArgs e){
        // Paint rounded corners, without applying an HWND region. Window regions
        // on scrolling containers can leave stale clipped child-window pixels.
        e.Graphics.Clear(Parent?.BackColor??BackColor);
        if(Width<4||Height<4)return;
        var g=e.Graphics;var state=g.Save();g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var brush=new SolidBrush(BackColor);var area=new RectangleF(0.5f,0.5f,Width-1,Height-1);
        using(var path=Theme.RoundedPath(area,Radius)){
            g.FillPath(brush,path);
            // The first message of a run has a squarer corner on its sender's side.
            if(!run){float corner=Math.Min(Radius,Height/2f);using var notch=Theme.RoundedPath(new RectangleF(Mine?Width-0.5f-corner*2:0.5f,0.5f,corner*2,corner*2),corner/4);g.SetClip(new RectangleF(Mine?Width-corner:0,0,corner,corner));g.FillPath(brush,notch);g.ResetClip();}
        }
        if(highlighted){using var ring=new Pen(Theme.AccentText,2);using var path=Theme.RoundedPath(new RectangleF(1,1,Width-2,Height-2),Radius);g.DrawPath(ring,path);}
        g.Restore(state);
    }
}
sealed class BufferedPanel:Panel{public BufferedPanel(){DoubleBuffered=true;ResizeRedraw=true;}}
// A label on a rounded background: day separators and call entries.
// One line with an ellipsis; a stock label wraps whenever it has the height for it.
sealed class LineLabel : Label
{
    protected override void OnPaint(PaintEventArgs e)=>TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
}
sealed class PillLabel:Label
{
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor??BackColor);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path=Theme.RoundedPath(new RectangleF(0.5f,0.5f,Width-1,Height-1),Height/2f);using var brush=new SolidBrush(BackColor);e.Graphics.FillPath(brush,path);
    }
}
// The rounded card behind an unsent attachment.
sealed class DraftCard:TableLayoutPanel
{
    public DraftCard(){DoubleBuffered=true;ResizeRedraw=true;}
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor??BackColor);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path=Theme.RoundedPath(new RectangleF(0.5f,0.5f,Width-1,Height-1),Math.Min(12,Height/2f));using var fill=new SolidBrush(BackColor);using var line=new Pen(Theme.Border);
        e.Graphics.FillPath(fill,path);e.Graphics.DrawPath(line,path);
    }
}
// The coloured square with a file-type icon.
sealed class IconTile:Control
{
    public string Glyph="";
    public IconTile(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint,true);SetStyle(ControlStyles.Selectable,false);TabStop=false;}
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor??BackColor);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path=Theme.RoundedPath(new RectangleF(0.5f,0.5f,Width-1,Height-1),Height/4.5f);using var brush=new SolidBrush(Theme.Accent);e.Graphics.FillPath(brush,path);
        TextRenderer.DrawText(e.Graphics,Glyph,Theme.IconFont(15),ClientRectangle,Theme.OnAccent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
    }
}
// A borderless text box inside a rounded field, with an optional leading icon.
sealed class RoundField:Panel
{
    readonly TextBox box;readonly string glyph;
    public RoundField(TextBox box,string glyph="")
    {
        this.box=box;this.glyph=glyph;Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;Cursor=Cursors.IBeam;
        box.BorderStyle=BorderStyle.None;box.Dock=DockStyle.None;box.BackColor=Theme.Field;box.ForeColor=Theme.Ink;Controls.Add(box);
        box.GotFocus+=(_,_)=>Invalidate();box.LostFocus+=(_,_)=>Invalidate();Click+=(_,_)=>box.Focus();
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);int side=Math.Max(8,Font.Height*3/5),left=glyph.Length>0?side+Font.Height+4:side;
        int line=box.Font.Height+2,height=box.Multiline?Math.Max(line,Height-Math.Max(0,(Math.Min(Height,line*2)-line)/2)*2):box.PreferredHeight;
        if(box.Multiline&&Height<line*2)height=line;
        box.SetBounds(left,(Height-height)/2,Math.Max(10,Width-left-side),height);
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor??Theme.Surface);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path=Theme.RoundedPath(new RectangleF(0.75f,0.75f,Width-1.5f,Height-1.5f),Math.Min(Height/2f,20));using var fill=new SolidBrush(box.Enabled?Theme.Field:Theme.Panel);e.Graphics.FillPath(fill,path);
        using var line=new Pen(box.Focused?Theme.Accent:Theme.Border,box.Focused?1.6f:1);e.Graphics.DrawPath(line,path);
        if(glyph.Length>0)TextRenderer.DrawText(e.Graphics,glyph,Theme.IconFont(10.5f),new Rectangle(Math.Max(8,Font.Height*3/5),0,Font.Height,Height),Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
    }
}
// The stock slider has no dark version and jumps by pages; this one is a thin line with a round
// thumb that follows the pointer. The accessible slider behaviour is still the native one.
sealed class SeekBar:TrackBar
{
    bool dragging;
    public SeekBar(){AutoSize=false;TickStyle=TickStyle.None;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;}
    protected override void OnValueChanged(EventArgs e){base.OnValueChanged(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.Clear(Parent?.BackColor??Theme.Surface);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float r=Math.Min(7,Height/2f-1),y=Height/2f,span=Width-2*r-2,x=r+1+span*(Value-Minimum)/Math.Max(1,Maximum-Minimum);
        using var rest=new Pen(Theme.Blend(BackColor,Theme.Ink,0.28),3){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round};g.DrawLine(rest,r+1,y,r+1+span,y);
        using var done=new Pen(Theme.AccentText,3){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round};if(x>r+1.5f)g.DrawLine(done,r+1,y,x,y);
        using var thumb=new SolidBrush(Theme.AccentText);g.FillEllipse(thumb,x-r,y-r,2*r,2*r);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
    void Follow(int x){float r=Math.Min(7,Height/2f-1);Value=Math.Clamp(Minimum+(int)Math.Round((x-r-1)/Math.Max(1,Width-2*r-2)*(Maximum-Minimum)),Minimum,Maximum);}
    protected override void WndProc(ref Message m)
    {
        int x=(short)(m.LParam.ToInt64()&0xFFFF),y=(short)(m.LParam.ToInt64()>>16&0xFFFF);
        switch(m.Msg){
            case 0x0201 or 0x0203: Focus();dragging=true;Capture=true;OnMouseDown(new(MouseButtons.Left,1,x,y,0));Follow(x);return;
            case 0x0200 when dragging: Follow(x);return;
            case 0x0202 when dragging: dragging=false;Capture=false;OnMouseUp(new(MouseButtons.Left,1,x,y,0));return;
            case 0x0215 when dragging: dragging=false;OnMouseUp(new(MouseButtons.Left,1,0,0,0));break;
        }
        base.WndProc(ref m);
    }
}
// Shown while no conversation is open.
sealed class WelcomePanel:Panel
{
    public WelcomePanel(){DoubleBuffered=true;ResizeRedraw=true;}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;float k=DeviceDpi/96f;int width=(int)Math.Min(Width-48*k,440*k);if(width<120)return;
        const string body="Devices running LAN Messenger on this network appear in the list by themselves. Verify a device once, then chat, call and share files with it directly.\n\nNo device yet? Open the app on another device on the same Wi-Fi, or use the menu to add it by IP address.\n\nMessages written while someone is offline are sent when both devices are connected.";
        const TextFormatFlags flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix;
        var title=Theme.Font(17,FontStyle.Bold);var text=Theme.Font(10.5f);int badge=(int)(84*k),titleHeight=title.Height+(int)(10*k),bodyHeight=TextRenderer.MeasureText(g,body,text,new Size(width,0),flags).Height;
        int x=(Width-width)/2,y=Math.Max((int)(16*k),(Height-badge-(int)(22*k)-titleHeight-bodyHeight)/2);
        using(var fill=new SolidBrush(Theme.Accent))g.FillEllipse(fill,(Width-badge)/2f,y,badge,badge);
        TextRenderer.DrawText(g,"\uE8BD",Theme.IconFont(28),new Rectangle((Width-badge)/2,y,badge,badge),Theme.OnAccent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        y+=badge+(int)(22*k);TextRenderer.DrawText(g,"Your conversations, together",title,new Rectangle(x,y,width,titleHeight),Theme.Ink,flags);
        TextRenderer.DrawText(g,body,text,new Rectangle(x,y+titleHeight,width,bodyHeight),Theme.Muted,flags);
    }
}
// Per-conversation pagination and cache state. VisibleCount is the number of newest messages
// rendered (10 on first open, +20 per upward top-arrival); ScrollY/AtBottom preserve the view
// while the user is away. Cards/StatusLabels are the detachable live controls for one chat.
sealed record ChatViewState(string Conversation,int VisibleCount,int ScrollY,int FeedWidth,long LastUse,bool AtBottom=true,Dictionary<string,(Control card,string content,PeerEngine.Message message)>? Cards=null,Dictionary<string,Label>? StatusLabels=null);
// Bounded LRU of decoded attachment thumbnails. Bitmaps are reference counted: eviction only
// disposes images no card is still displaying; images still shown stay alive until the card
// releases them. Keys are owner message/hash/preview dimensions per conversation.
sealed class ThumbnailCache
{
    public const long DefaultLimit=16L*1024*1024;
    sealed class Entry{public required Image Image;public required string Conversation;public long Size;public int Refs;public bool Retired;public LinkedListNode<string> Node=null!;}
    readonly Dictionary<string,Entry> byKey=[];
    readonly Dictionary<string,Entry> retired=[];
    readonly Dictionary<string,HashSet<string>> members=[];
    readonly LinkedList<string> order=[];
    long bytes;
    public long Limit{get;}
    public long Bytes=>bytes;
    public long Entries=>byKey.Count;
    public long Hits,Misses,Evictions,Retirements;
    public ThumbnailCache(long limit=DefaultLimit){Limit=limit;}
    static long Estimate(Image image){try{return (long)image.Width*image.Height*4;}catch{return 262144;}}
    // Returns a cached image when available, otherwise decodes once. The caller owns one
    // reference until Release(key); eviction honors that reference.
    public Image? Acquire(string key,string conversation,Func<Image?> decode)
    {
        if(byKey.TryGetValue(key,out var existing)){Hits++;existing.Refs++;Touch(key);return existing.Image;}
        Misses++;var image=decode();if(image==null)return null;
        var size=Estimate(image);var entry=new Entry{Image=image,Conversation=conversation,Size=size,Refs=1};
        byKey[key]=entry;AddMember(conversation,key);entry.Node=order.AddLast(key);bytes+=size;
        EvictOverBudget();
        return image;
    }
    public void Release(string key)
    {
        if(retired.TryGetValue(key,out var re)){re.Refs=Math.Max(0,re.Refs-1);if(re.Refs==0){retired.Remove(key);bytes-=re.Size;DisposeImage(re);}return;}
        if(byKey.TryGetValue(key,out var entry))entry.Refs=Math.Max(0,entry.Refs-1);
    }
    void Touch(string key){if(order.Count<=1||!byKey.TryGetValue(key,out var e)||e.Retired)return;order.Remove(e.Node);e.Node=order.AddLast(key);}
    void EvictOverBudget()
    {
        while(bytes>Limit&&order.Count>0)
        {
            var victimKey=order.First!.Value;var victim=byKey[victimKey];
            if(victim.Refs>0){victim.Retired=true;Retirements++;retired[victimKey]=victim;byKey.Remove(victimKey);order.RemoveFirst();RemoveMember(victim.Conversation,victimKey);continue;}
            RemoveKey(victimKey,victim);
        }
    }
    void RemoveKey(string key,Entry entry)
    {
        byKey.Remove(key);order.Remove(entry.Node);bytes-=entry.Size;RemoveMember(entry.Conversation,key);Evictions++;
        DisposeImage(entry);
    }
    static void DisposeImage(Entry entry){try{entry.Image.Dispose();}catch{}}
    void AddMember(string conversation,string key){if(!members.TryGetValue(conversation,out var set))members[conversation]=set=[];set.Add(key);}
    void RemoveMember(string conversation,string key){if(members.TryGetValue(conversation,out var set)){set.Remove(key);if(set.Count==0)members.Remove(conversation);}}
    // Clearing a conversation must drop its cached thumbnails; ones still shown by a live card
    // are retired and disposed when that card is released.
    public void RemoveConversation(string conversation)
    {
        if(!members.TryGetValue(conversation,out var set))return;
        foreach(var key in set.ToArray())
            if(byKey.TryGetValue(key,out var entry))
            {
                byKey.Remove(key);order.Remove(entry.Node);RemoveMember(entry.Conversation,key);Evictions++;
                if(entry.Refs==0){bytes-=entry.Size;DisposeImage(entry);}else{entry.Retired=true;retired[key]=entry;}
            }
        members.Remove(conversation);
    }
}
