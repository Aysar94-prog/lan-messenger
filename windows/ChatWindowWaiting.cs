using System.Drawing.Drawing2D;
namespace LanMessenger;

// The list of messages that somebody has not received yet, across every conversation, with the
// person each one waits for and the ways to take it back. Opened from "N queued" in the footer and
// from the app menu.
sealed partial class ChatWindow
{
    readonly ToolStripMenuItem waitingItem=new("Queued messages…");
    void BuildWaiting()
    {
        waitingItem.Click+=(_,_)=>ShowWaiting();
        appMenu.Opening+=(_,_)=>{int count=engine.WaitingCount;waitingItem.Text=count>0?$"Queued messages ({count})…":"Queued messages…";};
        status.Click+=(_,_)=>{if(engine.WaitingCount>0)ShowWaiting();};
    }
    void ShowWaiting()
    {
        using var dialog=new ThemedForm{Text="Queued messages",ClientSize=new Size(S(580),S(540)),MinimumSize=new Size(S(500),S(400)),StartPosition=FormStartPosition.CenterParent,Font=Font,MinimizeBox=false,MaximizeBox=false};
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(16)),ColumnCount=1,RowCount=4};layout.ColumnStyles.Add(new(SizeType.Percent,100));
        foreach(var row in new RowStyle[]{new(SizeType.Absolute,S(46)),new(SizeType.Percent,100),new(SizeType.Absolute,S(66)),new(SizeType.Absolute,S(48))})layout.RowStyles.Add(row);
        Label Note(string text)=>new(){Text=text,Dock=DockStyle.Fill,UseMnemonic=false,AutoEllipsis=true,Font=Theme.Font(9.5f),ForeColor=Theme.Muted,Margin=Padding.Empty};
        var intro=Note("Saved on this device and sent when both devices are connected. They wait until you remove them; group messages are dropped after 7 days.");
        var list=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=S(76),AccessibleName="Queued messages",Margin=Padding.Empty};
        var empty=Note("Nothing is waiting. Everything you sent has been received.");empty.TextAlign=ContentAlignment.MiddleCenter;empty.Visible=false;
        var middle=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};middle.Controls.Add(list);middle.Controls.Add(empty);
        var about=Note("");about.Padding=new Padding(0,S(8),0,0);
        RoundButton Action(string text,bool primary=false)=>new(){Text=text,Primary=primary,Dock=DockStyle.Fill,Margin=new Padding(0,S(10),S(8),0)};
        RoundButton edit=Action("Take back to edit",true),remove=Action("Delete"),open=Action("Open chat"),all=Action("Delete all");all.Margin=new Padding(0,S(10),0,0);
        var buttons=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=Padding.Empty};foreach(int width in new[]{34,20,23,23})buttons.ColumnStyles.Add(new(SizeType.Percent,width));buttons.RowStyles.Add(new(SizeType.Percent,100));
        buttons.Controls.Add(edit,0,0);buttons.Controls.Add(remove,1,0);buttons.Controls.Add(open,2,0);buttons.Controls.Add(all,3,0);
        layout.Controls.Add(intro,0,0);layout.Controls.Add(middle,0,1);layout.Controls.Add(about,0,2);layout.Controls.Add(buttons,0,3);dialog.Controls.Add(layout);

        using var tip=new ToolTip();
        WaitingMessage? Chosen()=>(list.SelectedItem as WaitingRow)?.Item;
        void Describe()
        {
            var item=Chosen();Set(about,item==null?"":"If you take it back or delete it: "+item.Consequence);tip.SetToolTip(list,item?.Detail);
            edit.Enabled=item is {CanEdit:true}&&KnownConversation(item.Conversation);remove.Enabled=item!=null;open.Enabled=item!=null&&KnownConversation(item.Conversation);all.Enabled=list.Items.Count>0;
        }
        string shown="\0";
        void Fill()
        {
            var items=engine.WaitingMessages();var signature=string.Join("|",items.Select(w=>w.Message.Id+":"+w.Name+":"+w.Detail+":"+w.Consequence+":"+ShortTime(w.Message.Time)));
            if(signature==shown)return;shown=signature;
            var keep=Chosen()?.Message.Id;int at=list.SelectedIndex,top=list.TopIndex;
            list.BeginUpdate();list.Items.Clear();list.Items.AddRange(items.Select(w=>new WaitingRow(w)).ToArray<object>());
            if(items.Length>0){int same=Array.FindIndex(items,w=>w.Message.Id==keep);list.SelectedIndex=same>=0?same:Math.Clamp(at,0,items.Length-1);if(top>0)list.TopIndex=Math.Min(top,items.Length-1);}
            list.EndUpdate();list.Visible=items.Length>0;empty.Visible=items.Length==0;Describe();
        }
        list.DrawItem+=(_,e)=>DrawWaiting(list,e);list.SelectedIndexChanged+=(_,_)=>Describe();list.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Delete&&remove.Enabled){remove.PerformClick();e.Handled=true;}};
        void Leave(string conversation){dialog.Close();if(selected!=conversation)OpenConversation(conversation);composer.Focus();}
        open.Click+=(_,_)=>{if(Chosen() is {} item)Leave(item.Conversation);};list.DoubleClick+=(_,_)=>{if(open.Enabled)open.PerformClick();};
        edit.Click+=(_,_)=>{if(Chosen() is {} item&&TakeBack(item,dialog))dialog.Close();else Fill();};
        remove.Click+=(_,_)=>{
            if(Chosen() is not {} item)return;
            if(MessageBox.Show(dialog,item.Consequence,"Delete this message?",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)==DialogResult.Yes)CancelWaitingNow([item.Message.Id],dialog);Fill();
        };
        all.Click+=(_,_)=>{
            var items=list.Items.Cast<WaitingRow>().Select(r=>r.Item).ToArray();if(items.Length==0)return;int partly=items.Count(w=>w.Reached>0||w.Unconfirmed||w.Earlier);
            var text=(items.Length==1?"The message will not be sent any more.":$"All {items.Length} messages in this list will not be sent any more.")+(partly>0?$"\n\n{partly} of them may already have reached somebody. Those copies stay, and group members can still pass theirs on.":"");
            if(MessageBox.Show(dialog,text,"Delete all queued messages?",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)==DialogResult.Yes)CancelWaitingNow(items.Select(w=>w.Message.Id).ToArray(),dialog);Fill();
        };
        using var refresh=new System.Windows.Forms.Timer{Interval=1000};refresh.Tick+=(_,_)=>Fill();refresh.Start();
        dialog.CancelButton=null;dialog.KeyPreview=true;dialog.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape)dialog.Close();};
        Fill();dialog.ActiveControl=list;dialog.ShowDialog(this);
    }
    sealed record WaitingRow(WaitingMessage Item){public override string ToString()=>"To "+Item.Name+". "+MessageText.Excerpt(Item.Message)+". "+Item.Detail;}
    bool KnownConversation(string id)=>engine.Peers.Any(p=>p.Id==id)||engine.Groups.Any(g=>g.Id==id);
    void DrawWaiting(ListBox list,DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=list.Items.Count||e.Bounds.Width<=0||e.Bounds.Height<=0)return;
        var item=((WaitingRow)list.Items[e.Index]).Item;var r=e.Bounds;using var buffer=BufferedGraphicsManager.Current.Allocate(e.Graphics,r);var g=buffer.Graphics;
        g.Clear(list.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
        if((e.State&DrawItemState.Selected)!=0){using var path=Theme.RoundedPath(new RectangleF(r.X,r.Y+S(2),r.Width-1,r.Height-S(4)),S(10));using var fill=new SolidBrush(Theme.Selected);g.FillPath(fill,path);}
        int size=S(40);var avatar=new Rectangle(r.X+S(12),r.Y+(r.Height-size)/2,size,size);DrawAvatar(g,avatar,item.Conversation,item.Name,item.Group);
        const TextFormatFlags line=TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
        int left=avatar.Right+S(12),right=r.Right-S(14);var small=Theme.Font(8.5f);var time=ShortTime(item.Message.Time);int timeWidth=TextRenderer.MeasureText(g,time,small,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width+S(4);
        TextRenderer.DrawText(g,time,small,new Rectangle(right-timeWidth,r.Y+S(8),timeWidth,S(20)),Theme.Muted,line|TextFormatFlags.Right);
        TextRenderer.DrawText(g,"To "+item.Name,Theme.Font(10.5f,FontStyle.Bold),new Rectangle(left,r.Y+S(6),right-timeWidth-left-S(6),S(23)),Theme.Ink,line);
        var words=item.Message.FileName.Length>0&&!VoiceMarker.TryParse(item.Message.FileName,out _)?"File · "+MessageText.Excerpt(item.Message):MessageText.Excerpt(item.Message);
        TextRenderer.DrawText(g,words,Theme.Font(10),new Rectangle(left,r.Y+S(28),right-left,S(22)),Theme.Ink,line|(MessageText.IsRightToLeft(words)?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
        TextRenderer.DrawText(g,item.Detail,Theme.Font(9),new Rectangle(left,r.Y+S(50),right-left,S(20)),item.Attention?Theme.Warning:Theme.Muted,line);
        buffer.Render(e.Graphics);
    }

    // Why the message box cannot take this message now. A send that is still being prepared clears the
    // box when it ends, and an unsent file or reply would be lost or end up attached to these words.
    string? TakeBackProblem(WaitingMessage item)
    {
        if(sendBusy)return "Another message is still being prepared. Try again when it is done.";
        if(pendingAttachmentPath!=null||folderPreparation!=null)return "There is an unsent file in the message box. Send or remove it first.";
        if(replyQuote.Length>0)return "There is an unsent reply in the message box. Send or cancel it first.";
        var (quote,body)=MessageText.SplitQuote(item.Message.Text);
        var draft=(selected==item.Conversation?composer.Text:drafts.GetValueOrDefault(item.Conversation,"")).TrimEnd();
        return draft.Length>0&&draft.Length+body.Trim().Length+quote.Length+5>MessageText.MaxLength?"The text you already started in this chat and this message are too long together. Send or clear that text first.":null;
    }
    // Stops the send first: only a message that is really taken back returns to the message box.
    bool TakeBack(WaitingMessage item,IWin32Window owner)
    {
        if(TakeBackProblem(item) is {} problem){MessageBox.Show(owner,problem,"Take back");return false;}
        if((item.Reached>0||item.Unconfirmed||item.Earlier)&&MessageBox.Show(owner,item.Consequence,"Take back this message?",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return false;
        return TakeBackNow(item,owner);
    }
    bool TakeBackNow(WaitingMessage item,IWin32Window owner)
    {
        // Asked again: a question may have been open in between.
        if(TakeBackProblem(item) is {} problem){MessageBox.Show(owner,problem,"Take back");return false;}
        if(!CancelWaitingNow([item.Message.Id],owner))return false;
        var (quote,body)=MessageText.SplitQuote(item.Message.Text);body=body.Trim().Replace("\r\n","\n").Replace("\n","\r\n");
        if(selected!=item.Conversation)OpenConversation(item.Conversation);
        var draft=composer.Text.TrimEnd();composer.Text=draft.Length>0?draft+"\r\n"+body:body;composer.SelectionStart=composer.TextLength;
        if(quote.Length>0)ShowReply("> "+quote);
        composer.Focus();return true;
    }
    // Returns false when something could not be taken back, after saying why.
    bool CancelWaitingNow(string[] ids,IWin32Window owner)
    {
        int left=0;string problem="";string? warning=null;
        foreach(var id in ids)try{warning=engine.CancelWaiting(id)??warning;}catch(Exception e){left++;problem=e.Message;}
        lastFeed="";Render();
        if(left==0){if(warning!=null)MessageBox.Show(owner,warning,"Queued messages");return true;}
        MessageBox.Show(owner,ids.Length==1?problem:$"{left} of {ids.Length} messages were not removed. {problem}","Queued messages");return false;
    }
}
