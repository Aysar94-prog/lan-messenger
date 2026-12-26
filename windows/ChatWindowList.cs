using System.Drawing.Drawing2D;
using System.Globalization;
namespace LanMessenger;

// The conversation list: filtering, last-message preview, pinned and muted conversations.
sealed partial class ChatWindow
{
    record ContactItem(string Id,string Name,string Detail,bool Group=false,int Unread=0,long LastActivity=0,bool Online=false,string Time="",bool Pinned=false,bool Muted=false,bool Attention=false) { public override string ToString()=>Name; }
    UiPreferences preferences=null!;
    readonly TextBox contactFilter=new(){Dock=DockStyle.Fill,PlaceholderText="Search conversations",AccessibleName="Search conversations"};
    string lastAvatars="\0";

    static string ShortTime(long time)
    {
        if(time<=0)return "";var at=DateTimeOffset.FromUnixTimeMilliseconds(time).LocalDateTime;var today=DateTime.Today;
        return at.Date==today?at.ToString("HH:mm",CultureInfo.InvariantCulture):at.Date==today.AddDays(-1)?"Yesterday":
            at.Date>today.AddDays(-7)&&at.Date<today?at.ToString("ddd",CultureInfo.InvariantCulture):at.ToString(at.Year==today.Year?"MMM d":"MMM d, yyyy",CultureInfo.InvariantCulture);
    }
    string PreviewText(PeerEngine.Message m)
    {
        if(CallLogMarker.TryParse(m.FileName) is {} call)return call.Connected?"Call · "+FormatCallDuration(call.DurationMs):call.IsCaller?"Call · no answer":"Missed call";
        var caption=MessageText.SplitQuote(m).Body.Trim();
        var text=PeerEngine.IsImageAttachment(m)?caption.Length>0?"Photo · "+MessageText.Excerpt(m with{FileName=""}):"Photo":MessageText.Excerpt(m);
        return m.From==engine.Id?"You: "+text:m.GroupId.Length>0?engine.DisplayName(m.From)+": "+text:text;
    }
    ContactItem[] BuildContacts(PeerEngine.Peer[] peers,PeerEngine.Group[] groups)
    {
        var summaries=engine.ConversationSummaries();
        ContactItem Item(string id,string name,bool group,bool online,string idle,bool attention)
        {
            var s=summaries.TryGetValue(id,out var value)?value:new();
            return new(id,name,attention||s.Last==null?idle:PreviewText(s.Last),group,s.Unread,s.LastActivity,online,ShortTime(s.LastActivity),preferences.Pinned(id),preferences.Muted(id),attention);
        }
        var entries=groups.Select(g=>{bool leaving=engine.PendingOwnershipHandoff(g.Id);return Item(g.Id,g.Name,true,false,leaving?"Leaving…":g.Members.Length+" members",leaving);})
            .Concat(peers.Select(p=>{bool online=engine.Running&&p.Online;return Item(p.Id,p.Name,false,online,p.KeyChanged?"Security key changed":!p.Trusted?"Verify this device to chat":online?"Online · Verified":"Offline · Verified",!p.Trusted);}));
        var wanted=MessageText.Fold(contactFilter.Text.Trim());
        if(wanted.Length>0)entries=entries.Where(e=>MessageText.Fold(e.Name).Contains(wanted,StringComparison.Ordinal));
        // Pinned first, then most recently active, like a typical chat app.
        return entries.OrderByDescending(e=>e.Pinned).ThenByDescending(e=>e.LastActivity).ThenBy(e=>e.Name).ToArray();
    }
    void RenderContacts(PeerEngine.Peer[] peers,PeerEngine.Group[] groups)
    {
        // Pictures are decrypted and decoded only when one of them changed, not for every message.
        var avatars=string.Join(",",peers.Select(p=>p.Id+":"+p.ReceivedAvatarHash));bool repaint=false;
        if(avatars!=lastAvatars){
            lastAvatars=avatars;repaint=true;
            foreach(var img in avatarCache.Values)img.Dispose();avatarCache.Clear();
            foreach(var p in peers)if(p.ReceivedAvatarHash.Length>0)try{var raw=engine.PeerAvatar(p.Id);if(raw!=null){var img=TryImageThumbnail(raw,96,96);if(img!=null)avatarCache[p.Id]=img;}}catch{}
        }
        // Starts with the count, so an empty list still differs from "draw it again" (an empty signature).
        var entries=BuildContacts(peers,groups);var signature=entries.Length+"|"+string.Join("|",entries.Select(e=>$"{e.Id}:{e.Name}:{e.Detail}:{e.Unread}:{e.Online}:{e.Time}:{e.Pinned}:{e.Muted}:{e.Attention}"));
        if(signature!=lastContacts){
            rendering=true;
            try{
                bool sameOrder=contacts.Items.Count==entries.Length;for(int i=0;sameOrder&&i<entries.Length;i++)sameOrder=((ContactItem)contacts.Items[i]).Id==entries[i].Id;
                if(sameOrder){for(int i=0;i<entries.Length;i++)if(!entries[i].Equals(contacts.Items[i]))contacts.Items[i]=entries[i];contacts.Invalidate();}
                else{int top=contacts.TopIndex;contacts.BeginUpdate();contacts.Items.Clear();contacts.Items.AddRange(entries);if(top>0&&top<entries.Length)contacts.TopIndex=top;contacts.EndUpdate();}
            }finally{rendering=false;}
            lastContacts=signature;
        }else if(repaint)contacts.Invalidate();
        // Conversations are also opened from notifications, search and new groups, not only from here.
        int at=Array.FindIndex(entries,e=>e.Id==selected);
        if(contacts.SelectedIndex!=at){bool was=rendering;rendering=true;try{contacts.SelectedIndex=at;}finally{rendering=was;}}
    }
    void DrawContact(object? sender,DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=contacts.Items.Count)return;
        var item=(ContactItem)contacts.Items[e.Index];bool active=(e.State&DrawItemState.Selected)!=0;
        if(e.Bounds.Width<=0||e.Bounds.Height<=0)return;
        using var buffer=BufferedGraphicsManager.Current.Allocate(e.Graphics,e.Bounds);var g=buffer.Graphics;var r=e.Bounds;
        var back=Theme.Surface;g.Clear(back);g.SmoothingMode=SmoothingMode.AntiAlias;
        if(active){back=Theme.Selected;using var path=Theme.RoundedPath(new RectangleF(r.X+S(6),r.Y+S(3),r.Width-S(12),r.Height-S(6)),S(10));using var bg=new SolidBrush(back);g.FillPath(bg,path);}
        int size=S(42);var avatar=new Rectangle(r.X+S(16),r.Y+(r.Height-size)/2,size,size);DrawAvatar(g,avatar,item.Id,item.Name,item.Group);
        if(!item.Group){var dot=new Rectangle(avatar.Right-S(11),avatar.Bottom-S(11),S(11),S(11));using var ring=new SolidBrush(back);g.FillEllipse(ring,Rectangle.Inflate(dot,S(2),S(2)));using var state=new SolidBrush(item.Online?Theme.Online:Theme.Offline);g.FillEllipse(state,dot);}
        const TextFormatFlags moved=TextFormatFlags.PreserveGraphicsTranslateTransform,line=moved|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
        int left=avatar.Right+S(12),right=r.Right-S(16);var small=Theme.Font(8.5f);
        var time=item.Time;int timeWidth=time.Length>0?TextRenderer.MeasureText(g,time,small,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width+S(4):0;int marks=right-timeWidth;
        foreach(var (shown,glyph) in new[]{(item.Muted,"\uE74F"),(item.Pinned,"\uE718")})if(shown){marks-=S(18);TextRenderer.DrawText(g,glyph,Theme.IconFont(9),new Rectangle(marks,r.Y+S(11),S(18),S(22)),Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|moved);}
        TextRenderer.DrawText(g,time,small,new Rectangle(right-timeWidth,r.Y+S(11),timeWidth,S(22)),item.Unread>0&&!item.Muted?Theme.AccentText:Theme.Muted,line|TextFormatFlags.Right);
        TextRenderer.DrawText(g,item.Name,Theme.Font(11,FontStyle.Bold),new Rectangle(left,r.Y+S(9),marks-left-S(6),S(26)),Theme.Ink,line);
        int detailRight=right;
        if(item.Unread>0){
            var count=item.Unread>99?"99+":item.Unread.ToString();var font=Theme.Font(8,FontStyle.Bold);int h=S(20),w=Math.Max(h,TextRenderer.MeasureText(count,font).Width+S(4));
            var badge=new Rectangle(right-w,r.Y+S(36),w,h);using var path=Theme.RoundedPath(badge,h/2f);using var fill=new SolidBrush(item.Muted?Theme.Offline:Theme.Accent);g.FillPath(fill,path);
            TextRenderer.DrawText(g,count,font,badge,Theme.OnAccent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|moved);detailRight=badge.Left-S(6);
        }
        TextRenderer.DrawText(g,item.Detail,Theme.Font(9.5f),new Rectangle(left,r.Y+S(35),detailRight-left,S(22)),item.Attention?Theme.Warning:Theme.Muted,line|(MessageText.IsRightToLeft(item.Detail)?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
        buffer.Render(e.Graphics);
    }
    // A plain name-and-picture row for the small windows that pick a conversation. The short id of a
    // name that occurs twice has its own line, where a long name cannot push it out of sight.
    void DrawPerson(ListBox list,DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=list.Items.Count||e.Bounds.Width<=0||e.Bounds.Height<=0)return;
        var item=(ContactItem)list.Items[e.Index];var r=e.Bounds;using var buffer=BufferedGraphicsManager.Current.Allocate(e.Graphics,r);var g=buffer.Graphics;g.Clear((e.State&DrawItemState.Selected)!=0?Theme.Selected:list.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
        int size=S(34);var avatar=new Rectangle(r.X+S(10),r.Y+(r.Height-size)/2,size,size);DrawAvatar(g,avatar,item.Id,item.Name,item.Group);
        const TextFormatFlags line=TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
        var suffix=" · "+item.Id[..Math.Min(8,item.Id.Length)];bool twin=item.Name.EndsWith(suffix,StringComparison.Ordinal);var area=new Rectangle(avatar.Right+S(12),r.Y,r.Right-avatar.Right-S(20),r.Height);
        if(twin){TextRenderer.DrawText(g,"Device ID "+suffix[3..],Theme.Font(8.5f),new Rectangle(area.X,r.Y+S(25),area.Width,S(18)),Theme.Muted,line);area=new Rectangle(area.X,r.Y+S(4),area.Width,S(22));}
        TextRenderer.DrawText(g,twin?item.Name[..^suffix.Length]:item.Name,Theme.Font(10.5f),area,Theme.Ink,line);
        buffer.Render(e.Graphics);
    }
    void DrawAvatar(Graphics g,Rectangle area,string id,string name,bool group,Image? own=null)
    {
        if(!group&&(own??avatarCache.GetValueOrDefault(id)) is {} photo){
            var state=g.Save();using var clip=new GraphicsPath();clip.AddEllipse(area);g.SetClip(clip,CombineMode.Intersect);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(photo,area);g.Restore(state);return;
        }
        using(var fill=new SolidBrush(Theme.Avatar(id)))g.FillEllipse(fill,area);
        if(group){
            // Two people rather than a letter, so a group never looks like a contact.
            using var white=new SolidBrush(Color.White);float u=area.Width/42f;
            void Person(float x,float y,float scale){float s=u*scale;g.FillEllipse(white,area.X+x*u-5*s,area.Y+y*u,10*s,10*s);g.FillPie(white,area.X+x*u-9*s,area.Y+y*u+11.5f*s,18*s,18*s,180,180);}
            Person(27.5f,12,0.85f);using(var gap=new Pen(Theme.Avatar(id),2*u))g.DrawEllipse(gap,area.X+11*u,area.Y+10*u,12*u,12*u);Person(17,11,1);return;
        }
        TextRenderer.DrawText(g,Initial(name),Theme.Font(area.Width>=S(36)?13:8,FontStyle.Bold),area,Color.White,TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
    }
    static string Initial(string name){name=name.Trim();return name.Length==0?"?":StringInfo.GetNextTextElement(name).ToUpperInvariant();}

    void BuildContactMenu()
    {
        var pin=new ToolStripMenuItem("Pin");var mute=new ToolStripMenuItem("Mute notifications");var remove=new ToolStripMenuItem("Delete conversation");string? id=null;
        contactMenu.Items.AddRange([pin,mute,new ToolStripSeparator(),remove]);
        pin.Click+=(_,_)=>{if(id!=null){preferences.TogglePin(id);Render();}};mute.Click+=(_,_)=>{if(id!=null){preferences.ToggleMute(id);Render();}};remove.Click+=(_,_)=>DeleteConversationConfirm();
        contactMenu.Opening+=(_,e)=>{
            int at=contacts.IndexFromPoint(contacts.PointToClient(Cursor.Position));if(at<0||at>=contacts.Items.Count){e.Cancel=true;return;}
            contacts.SelectedIndex=at;var item=(ContactItem)contacts.Items[contacts.SelectedIndex];id=item.Id;
            pin.Text=item.Pinned?"Unpin":"Pin";mute.Text=item.Muted?"Unmute notifications":"Mute notifications";remove.Text=item.Group?"Leave group":"Delete conversation";
        };
        contacts.ContextMenuStrip=contactMenu;
    }
}
