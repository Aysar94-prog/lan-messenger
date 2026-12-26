using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
namespace LanMessenger;

// What can be done with one message (reply, copy, forward, save, delete), plus dropping or pasting
// something into the composer and the app menu.
sealed partial class ChatWindow
{
    int S(int value)=>(int)Math.Round(value*DeviceDpi/96.0);

    // ---- Message menu ----
    readonly ContextMenuStrip messageMenu=new();
    void BuildMessageMenu()=>messageMenu.Opening+=(_,e)=>{
        var source=messageMenu.SourceControl;while(source!=null&&source.Parent!=feed)source=source.Parent;
        var message=cards.Values.FirstOrDefault(c=>c.card==source).message;if(message==null){e.Cancel=true;return;}
        FillMessageMenu(message);e.Cancel=false;
    };
    void FillMessageMenu(PeerEngine.Message m)
    {
        foreach(ToolStripItem item in messageMenu.Items.Cast<ToolStripItem>().ToArray())item.Dispose();messageMenu.Items.Clear();
        void Add(string text,Action action)=>messageMenu.Items.Add(new ToolStripMenuItem(text,null,(_,_)=>action()));
        bool call=!PeerEngine.CanForward(m),local=m.FileName.Length>0&&!call&&engine.HasAttachment(m);var body=MessageText.SplitQuote(m).Body;
        if(!call&&composer.Enabled)Add("Reply",()=>StartReply(m));
        if(body.Trim().Length>0)Add("Copy text",()=>CopyText(body));
        if(local&&PeerEngine.IsImageAttachment(m)&&m.FileSize<=ThumbnailPreviewCap)Add("Copy image",()=>CopyImage(m));
        if(!call&&(m.FileName.Length==0||local))Add("Forward…",()=>ForwardMessage(m));
        if(local){
            messageMenu.Items.Add(new ToolStripSeparator());if(!VoiceMarker.TryParse(m.FileName,out _))Add("Open",async()=>await FileAction(m));Add("Save as…",()=>SaveAttachment(m));
            var saved=engine.SavedDestination(m);if(saved.Length>0)Add("Show in folder",()=>ShowInFolder(saved));
        }
        if(messageMenu.Items.Count>0)messageMenu.Items.Add(new ToolStripSeparator());
        if(m.From==engine.Id&&m.Status.StartsWith("Queued",StringComparison.Ordinal)&&m.FileName.Length==0)Add("Take back to edit",()=>{if(engine.Waiting(m.Id) is {} item)TakeBack(item,this);else Render();});
        Add("Delete for me…",()=>DeleteMessageConfirm(m));
    }
    void CopyText(string text){try{Clipboard.SetText(text.Replace("\r\n","\n").Replace("\n","\r\n"));}catch(ExternalException){MessageBox.Show(this,"Another program is using the clipboard. Try again.","Copy");}}
    void CopyImage(PeerEngine.Message m)
    {
        try{using var stream=new MemoryStream(engine.ReadAttachment(m));using var image=Image.FromStream(stream);if((long)image.Width*image.Height>32000000)throw new IOException("This image is too large to copy. Use Save as.");using var copy=new Bitmap(image);Clipboard.SetImage(copy);}
        catch(Exception e){MessageBox.Show(this,e is IOException?e.Message:"This image could not be copied.","Copy image");}
    }
    static void ShowInFolder(string path){var start=new System.Diagnostics.ProcessStartInfo("explorer.exe"){UseShellExecute=false};start.Arguments="/select,\""+path+"\"";System.Diagnostics.Process.Start(start)?.Dispose();}
    void DeleteMessageConfirm(PeerEngine.Message m)
    {
        var waiting=m.From==engine.Id?engine.Waiting(m.Id):null;
        if(MessageBox.Show(this,(waiting!=null?"Delete this message? "+waiting.Consequence:"Delete this message on this device? Other devices keep their copies.")+(m.FileName.Length>0&&PeerEngine.CanForward(m)?"\n\nFiles you saved elsewhere stay where they are.":""),"Delete message",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
        // Taking back a message that is still waiting refuses while it is on its way out.
        if(waiting!=null&&engine.Waiting(m.Id)!=null){if(activePlayerKey=="msg:"+m.From+"/"+m.Id)StopActivePlayer();CancelWaitingNow([m.Id],this);return;}
        DeleteMessageNow(m);
    }
    void DeleteMessageNow(PeerEngine.Message m)
    {
        try{if(activePlayerKey=="msg:"+m.From+"/"+m.Id)StopActivePlayer();engine.DeleteMessage(m.From,m.Id);}
        catch(Exception e){MessageBox.Show(this,e.Message,"Could not delete message");}
        lastFeed="";Render();
    }

    // ---- Reply ----
    string replyQuote="";
    readonly QuoteLabel replyLabel=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
    readonly RoundButton replyCancel=IconButton("\uE711","Cancel reply (Esc)");
    TableLayoutPanel replyBar=null!;RowStyle replyRow=null!;
    void BuildReply()
    {
        replyLabel.Padding=new Padding(S(12),0,S(12),0);
        replyBar=new(){Dock=DockStyle.Fill,ColumnCount=2,Visible=false,Margin=Padding.Empty,Padding=new Padding(S(16),S(8),S(8),0),BackColor=Theme.Surface};replyCancel.Size=new Size(S(34),S(34));replyCancel.GlyphSize=10;replyLabel.Font=Theme.Font(10);replyBar.RowCount=1;replyBar.RowStyles.Add(new(SizeType.Percent,100));replyBar.ColumnStyles.Add(new(SizeType.Percent,100));replyBar.ColumnStyles.Add(new(SizeType.Absolute,S(44)));
        replyBar.Controls.Add(replyLabel,0,0);replyBar.Controls.Add(replyCancel,1,0);replyCancel.Click+=(_,_)=>CancelReply();
    }
    void StartReply(PeerEngine.Message m)
    {
        ShowReply(MessageText.QuoteLine(m.From==engine.Id?engine.Name:engine.DisplayName(m.From),m));
    }
    void ShowReply(string quote)
    {
        // The words after "> Name: " decide the direction, not the name.
        replyQuote=quote;int words=quote.IndexOf(": ",StringComparison.Ordinal);
        replyLabel.Text=replyQuote[2..];replyLabel.BackColor=Theme.Soft;replyLabel.ForeColor=Theme.OnSoft;replyLabel.RightToLeft=MessageText.IsRightToLeft(words<0?quote:quote[(words+2)..])?RightToLeft.Yes:RightToLeft.No;
        replyBar.Visible=true;replyRow.Height=S(48);composer.MaxLength=MessageText.MaxLength-replyQuote.Length-1;composer.Focus();
    }
    void CancelReply(){replyQuote="";replyBar.Visible=false;replyRow.Height=0;composer.MaxLength=MessageText.MaxLength;}

    // ---- Forward ----
    void ForwardMessage(PeerEngine.Message m)
    {
        var targets=engine.Groups.Where(g=>!engine.PendingOwnershipHandoff(g.Id)).Select(g=>new ContactItem(g.Id,engine.DistinctName(g.Id),"",true)).Concat(engine.Peers.Where(p=>p.Trusted).Select(p=>new ContactItem(p.Id,engine.DistinctName(p.Id),""))).OrderBy(t=>t.Name,StringComparer.CurrentCultureIgnoreCase).ToArray();
        if(targets.Length==0){MessageBox.Show(this,"Verify a contact first.","Forward");return;}
        using var dialog=new ThemedForm{Text="Forward to",Size=new Size(S(400),S(480)),StartPosition=FormStartPosition.CenterParent,Font=Font,MinimizeBox=false,MaximizeBox=false};
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(16)),ColumnCount=1,RowCount=3};layout.RowStyles.Add(new(SizeType.Absolute,S(40)));layout.RowStyles.Add(new(SizeType.Percent,100));layout.RowStyles.Add(new(SizeType.Absolute,S(48)));
        var filter=new TextBox{Dock=DockStyle.Fill,PlaceholderText="Search"};var list=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=S(48)};list.DrawItem+=(_,e)=>DrawPerson(list,e);var send=new RoundButton{Text="Forward",Primary=true,Dock=DockStyle.Fill,Enabled=false,Margin=new Padding(0,S(10),0,0)};
        void Fill(){list.Items.Clear();var wanted=MessageText.Fold(filter.Text.Trim());list.Items.AddRange(targets.Where(t=>MessageText.Fold(t.Name).Contains(wanted,StringComparison.Ordinal)).ToArray<object>());if(list.Items.Count==1)list.SelectedIndex=0;send.Enabled=list.SelectedIndex>=0;}
        filter.TextChanged+=(_,_)=>Fill();list.SelectedIndexChanged+=(_,_)=>send.Enabled=list.SelectedIndex>=0;list.DoubleClick+=(_,_)=>send.PerformClick();
        send.Click+=async(_,_)=>{
            if(list.SelectedItem is not ContactItem target)return;send.Enabled=false;send.Text="Forwarding…";
            try{await Task.Run(()=>engine.ForwardAsync(m,target.Id));if(!dialog.IsDisposed)dialog.Close();if(!IsDisposed)Render();}
            catch(Exception e){if(!dialog.IsDisposed){MessageBox.Show(dialog,e.Message,"Could not forward");send.Text="Forward";send.Enabled=true;}}
        };
        layout.Controls.Add(filter,0,0);layout.Controls.Add(list,0,1);layout.Controls.Add(send,0,2);dialog.Controls.Add(layout);dialog.AcceptButton=send;Fill();dialog.ShowDialog(this);
    }

    // ---- Links and direction ----
    static readonly Regex link=new(@"\bhttps?://[^\s<>""']+",RegexOptions.IgnoreCase|RegexOptions.Compiled,TimeSpan.FromMilliseconds(200));
    // Where an address ends: without the punctuation of the sentence around it, and with a closing
    // bracket only when the address itself opened one. Android has the same rule in MessageBody.linkEnd.
    static int LinkEnd(string text,int start,int end)
    {
        for(;end>start;end--){
            var c=text[end-1];if(".,;:!?'\u00BB\u201D\u2019\u2026*\u060C\u061B\u061F".Contains(c))continue;
            if(c is ')' or ']' or '}'){char open=c==')'?'(':c==']'?'[':'{';int depth=0;foreach(var x in text.AsSpan(start,end-start))depth+=x==open?1:x==c?-1:0;if(depth<0)continue;}
            break;
        }
        return end;
    }
    static IEnumerable<(int Start,string Url)> Links(string text)
    {
        MatchCollection found;try{found=link.Matches(text);_=found.Count;}catch(RegexMatchTimeoutException){yield break;}
        foreach(Match m in found){var url=text[m.Index..LinkEnd(text,m.Index,m.Index+m.Length)];if(Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Host.Length>0&&uri.Scheme is "http" or "https")yield return (m.Index,url);}
    }
    // A message can come from anyone on the network, so only web addresses are ever opened, and the
    // real destination is shown first.
    void OpenLink(string url)
    {
        if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme is not("http" or "https"))return;
        if(MessageBox.Show(this,"Open this address in your browser?\n\n"+uri.AbsoluteUri,"Open link",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true})?.Dispose();}catch(Exception e){MessageBox.Show(this,e.Message,"Could not open link");}
    }
    // Switches the edit control's reading order in place. Control.RightToLeft would recreate the
    // window, dropping undo history and any half-typed input-method text.
    static void SetDirection(TextBox box)
    {
        if(!box.IsHandleCreated)return;const int rtl=0x1000|0x2000|0x4000;
        int style=GetWindowLong(box.Handle,-20);bool want=MessageText.IsRightToLeft(box.Text),has=(style&0x2000)!=0;
        if(want==has)return;SetWindowLong(box.Handle,-20,want?style|rtl:style&~rtl);box.Invalidate();
    }
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetWindowLong(IntPtr window,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetWindowLong(IntPtr window,int index,int value);

    // ---- Drop and paste ----
    string pasteRoot="";
    void BuildDropAndPaste(string data)
    {
        pasteRoot=Path.Combine(data,"paste-drafts");
        // Pictures pasted before a crash: they were never sent, and nothing refers to them any more.
        try{if(Directory.Exists(pasteRoot))foreach(var file in Directory.EnumerateFiles(pasteRoot,"Pasted image *.png"))File.Delete(file);}catch(IOException){}catch(UnauthorizedAccessException){}
        AllowDrop=true;
        DragEnter+=(_,e)=>e.Effect=send.Enabled&&e.Data?.GetDataPresent(DataFormats.FileDrop)==true?DragDropEffects.Copy:DragDropEffects.None;
        DragDrop+=(_,e)=>{if(e.Data?.GetData(DataFormats.FileDrop) is string[] paths)BeginInvoke(new Action(async()=>await StageDropped(paths)));};
    }
    async Task StageDropped(string[] paths)
    {
        if(paths.Length==0)return;
        if(paths.Length>1){MessageBox.Show(this,"Attach one file or folder at a time. To send several files, put them in one folder.","Attach");return;}
        await StageAttachment(paths[0],false);
    }
    // Returns true when the clipboard held a file or picture, so the text box does not paste too.
    bool PasteAttachment()
    {
        if(selected==null||!send.Enabled)return false;
        try{
            if(Clipboard.ContainsText())return false;
            if(Clipboard.ContainsFileDropList()){var paths=Clipboard.GetFileDropList().Cast<string>().ToArray();BeginInvoke(new Action(async()=>await StageDropped(paths)));return true;}
            if(!Clipboard.ContainsImage())return false;
            using var image=Clipboard.GetImage();if(image==null)return false;
            StagePastedImage(image);return true;
        }catch(ExternalException){return false;}
    }
    void StagePastedImage(Image image)
    {
        // The one before may still be waiting or on its way out, so its file is never written over.
        Directory.CreateDirectory(pasteRoot);var name=Path.Combine(pasteRoot,$"Pasted image {DateTime.Now:yyyy-MM-dd HH.mm.ss}");var path=name+".png";
        for(int i=2;File.Exists(path);i++)path=$"{name} ({i}).png";
        image.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        ClearPendingAttachment();pendingAttachmentPath=path;pendingAttachmentName=Path.GetFileName(path);pendingAttachmentTarget=selected;RenderPendingAttachment();composer.Focus();
    }
    void DeletePasteDraft(string? path){if(path!=null&&Path.GetDirectoryName(path)==pasteRoot)try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}}

    protected override bool ProcessCmdKey(ref Message msg,Keys keys)
    {
        switch(keys){
            case Keys.Control|Keys.F when selected!=null: OpenSearch();return true;
            case Keys.Control|Keys.K: contactFilter.Focus();contactFilter.SelectAll();return true;
            case Keys.Escape when searchBar.Visible: CloseSearch();return true;
            case Keys.Escape when contactFilter.Focused&&contactFilter.TextLength>0: contactFilter.Clear();return true;
            case Keys.Escape when replyQuote.Length>0: CancelReply();return true;
            case Keys.Control|Keys.V or Keys.Shift|Keys.Insert when composer.Focused&&PasteAttachment(): return true;
        }
        return base.ProcessCmdKey(ref msg,keys);
    }

    // ---- App menu and theme ----
    readonly ContextMenuStrip appMenu=new(),chatMenu=new();
    void BuildMenus()
    {
        void Item(ContextMenuStrip menu,string text,Action action)=>menu.Items.Add(new ToolStripMenuItem(text,null,(_,_)=>action()));
        Item(appMenu,"Change name…",ChangeName);Item(appMenu,"Change picture…",async()=>await ChangeAvatar());appMenu.Items.Add(new ToolStripSeparator());
        scan=new("Look for devices",null,async(_,_)=>{if(!engine.Running)return;await engine.Announce();Render();});add=new("Add device by IP…",null,async(_,_)=>{if(engine.Running)await AddAddress();});
        appMenu.Items.Add(scan);appMenu.Items.Add(add);Item(appMenu,"Call permissions…",ShowPermissionsMenu);appMenu.Items.Add(waitingItem);BuildWaiting();
        var theme=new ToolStripMenuItem("Theme");foreach(var mode in Enum.GetValues<ThemeMode>()){var choice=new ToolStripMenuItem(mode==ThemeMode.System?"Same as Windows":mode.ToString(),null,(_,_)=>SetTheme(mode)){Tag=mode};theme.DropDownItems.Add(choice);}
        theme.DropDownOpening+=(_,_)=>{foreach(ToolStripMenuItem item in theme.DropDownItems)item.Checked=item.Tag is ThemeMode mode&&mode==preferences.Theme;};
        appMenu.Items.Add(theme);appMenu.Items.Add(new ToolStripSeparator());Item(appMenu,"About",ShowAbout);Item(appMenu,"Delete app data…",DeleteAllDataConfirm);
        moreButton.Click+=(_,_)=>appMenu.Show(moreButton,new Point(0,moreButton.Height));

        var verifyItem=new ToolStripMenuItem("Verify device…",null,(_,_)=>VerifyDevice());var membersItem=new ToolStripMenuItem("Members…",null,(_,_)=>ShowMembers());
        var pinItem=new ToolStripMenuItem("Pin",null,(_,_)=>{if(selected!=null){preferences.TogglePin(selected);Render();}});var muteItem=new ToolStripMenuItem("Mute",null,(_,_)=>{if(selected!=null){preferences.ToggleMute(selected);Render();}});
        var clearItem=new ToolStripMenuItem("Clear chat…",null,(_,_)=>ClearChat());var leaveItem=new ToolStripMenuItem("Delete conversation…",null,(_,_)=>DeleteConversationConfirm());
        chatMenu.Items.AddRange([verifyItem,membersItem,pinItem,muteItem,new ToolStripSeparator(),clearItem,leaveItem]);
        chatMenu.Opening+=(_,e)=>{
            if(selected==null){e.Cancel=true;return;}bool group=members.Enabled;verifyItem.Visible=!group;verifyItem.Enabled=verify.Enabled;membersItem.Visible=group;
            pinItem.Text=preferences.Pinned(selected)?"Unpin":"Pin";muteItem.Text=preferences.Muted(selected)?"Unmute notifications":"Mute notifications";leaveItem.Text=group?"Leave group…":"Delete conversation…";leaveItem.Enabled=!group||canLeaveGroup;
        };
        chatMore.Click+=(_,_)=>chatMenu.Show(chatMore,new Point(0,chatMore.Height));
    }
    void ChangeName()
    {
        using var dialog=new ThemedForm{Text="Change name",ClientSize=new Size(S(360),S(130)),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,Font=Font};
        var name=new TextBox{Text=engine.Name,MaxLength=30,Location=new Point(S(20),S(22)),Width=S(320),AccessibleName="Your display name"};var save=new RoundButton{Text="Save",Primary=true,Size=new Size(S(100),S(36)),Location=new Point(S(240),S(72))};
        save.Click+=(_,_)=>{try{engine.Rename(name.Text);dialog.Close();Render();}catch(Exception e){MessageBox.Show(dialog,e.Message,"Could not save name");}};
        dialog.Controls.AddRange([name,save]);dialog.AcceptButton=save;dialog.ShowDialog(this);
    }
    void SetTheme(ThemeMode mode){preferences.SetTheme(mode);ApplyTheme(Theme.Select(mode));}
    void ApplyTheme(Color[]? previous)
    {
        if(previous==null||IsDisposed)return;
        // Message cards mix several colours per sender, so they are rebuilt; everything else is
        // retinted in place, which keeps the draft, the pending attachment and the scroll position.
        StopActivePlayer();
        foreach(var id in chatViews.Keys.ToArray()){foreach(var pair in chatViews[id].Cards??[])pair.Value.card.Dispose();chatViews[id]=chatViews[id] with{Cards=null,StatusLabels=null};}
        if(selected!=null&&feedConversation==selected&&chatViews.TryGetValue(selected,out var view))chatViews[selected]=view with{AtBottom=AtEnd,ScrollY=Math.Max(0,-feed.AutoScrollPosition.Y)};
        ResetFeed();
        Theme.Retint(this,previous);lastFeed="";lastContacts="";lastVoicePanel="";
        welcome.Invalidate();if(pendingAttachmentPath!=null)RenderPendingAttachment();
        if(replyQuote.Length>0){replyLabel.BackColor=Theme.Soft;replyLabel.ForeColor=Theme.OnSoft;}
        contacts.Invalidate();avatarBox.Invalidate();Render();
    }
    void SystemThemeChanged(object? sender,Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if(e.Category!=Microsoft.Win32.UserPreferenceCategory.General||IsDisposed||!IsHandleCreated)return;
        try{BeginInvoke(new Action(()=>{if(!IsDisposed&&preferences.Theme==ThemeMode.System)ApplyTheme(Theme.Select(ThemeMode.System));}));}catch(InvalidOperationException){}
    }
}
