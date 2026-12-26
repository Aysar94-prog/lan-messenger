namespace LanMessenger;
sealed partial class ChatWindow
{
    // Day separators by first message of the day, and the invisible row that gives the feed its
    // full width so that messages can align to either side.
    readonly Dictionary<string,Control> separators=[];
    Control? rowSpacer;
    bool newBelow;
    // A change of width rebuilds the rows before Windows Forms has placed them, so the reader's place is
    // kept here until SettleFeed can return to it.
    bool rebuilt;(string? Key,int Offset) heldAnchor;

    void Render()
    {
        if(updatingView){renderPending=true;return;}
        updatingView=true;
        try{RenderCore();}
        finally{updatingView=false;if(renderPending&&IsHandleCreated&&!IsDisposed){renderPending=false;BeginInvoke(new Action(Render));}}
    }
    static void Set(Control control,string text){if(control.Text!=text)control.Text=text;}
    void RenderCore()
    {
        if(selected!=null&&Visible&&WindowState!=FormWindowState.Minimized)try{engine.MarkRead(selected);}catch{}
        var peers=engine.Peers;var groups=engine.Groups;int nearby=engine.Running?peers.Count(p=>p.Online):0,queued=engine.WaitingCount;
        Set(status,sendBusy&&pendingAttachmentPath!=null?"Preparing file…":engine.NetworkState+(connectionProblem.Length>0?" · "+connectionProblem+" · Retry online":engine.Running?$" · {nearby} nearby":"")+(queued>0?$" · {queued} queued":""));
        var statusColor=connectionProblem.Length>0?Theme.Danger:Theme.Muted;if(status.ForeColor!=statusColor)status.ForeColor=statusColor;var tip=queued>0?status.Text+"\nClick to see who the queued messages are for":status.Text;if(tips.GetToolTip(status)!=tip)tips.SetToolTip(status,tip);
        var hand=queued>0?Cursors.Hand:Cursors.Default;if(status.Cursor!=hand)status.Cursor=hand;
        var action=!requestedOnline?"Go online":!engine.Running?"Retry online":callSettings!=null&&!callSettings.AllowIncomingCalls?"Messages only":"Go offline";
        Set(connection,action);trayConnection.Text=action;connection.Primary=!engine.Running;
        Set(ownName,engine.Name);scan.Enabled=add.Enabled=engine.Running;
        RenderContacts(peers,groups);
        int unread=engine.ConversationSummaries().Where(s=>!preferences.Muted(s.Key)).Sum(s=>s.Value.Unread);
        Set(this,unread>0?$"({unread}) LAN Messenger":"LAN Messenger");

        var peer=peers.FirstOrDefault(p=>p.Id==selected);var group=groups.FirstOrDefault(g=>g.Id==selected);
        var leavingPending=group!=null&&engine.PendingOwnershipHandoff(group.Id);
        verify.Enabled=peer!=null&&engine.Running;verify.Visible=peer!=null&&!peer.Trusted;
        members.Enabled=members.Visible=group!=null;canLeaveGroup=group!=null&&!leavingPending;callButton.Visible=callButton.Enabled=peer is {Trusted:true};
        send.Enabled=!sendBusy&&folderPreparation==null&&!leavingPending&&(group!=null||peer?.Trusted==true);fastTransfer.Enabled=attach.Enabled=send.Enabled;
        bool writable=selected!=null&&!sendBusy&&!leavingPending;if(composer.Enabled!=writable){composer.Enabled=writable;composer.Parent?.Invalidate();}
        groupNotice.Visible=group!=null;var noticeHeight=group!=null?S(26):0;if((int)groupNoticeRow.Height!=noticeHeight)groupNoticeRow.Height=noticeHeight;
        var recordingHere=recordingConversation!=null&&recordingConversation==selected;
        stopRecording.Visible=recordingHere;recordVoice.Visible=!recordingHere&&selected!=null;recordVoice.Enabled=send.Enabled&&recordingDraftId==null;
        bool open=peer!=null||group!=null;if(open!=chatPanel.Visible||open==welcome.Visible){chatPanel.Visible=open;welcome.Visible=!open;}
        RenderVoicePanel();
        if(!open)return;
        var title=group?.Name??peer!.Name;var about=group!=null?(leavingPending?"Leaving — waiting for members to catch up":string.Join(", ",group.Members.Select(m=>m==engine.Id?"You":engine.DisplayName(m)))):
            peer!.KeyChanged?"Security key changed — verify again before you write":!peer.Trusted?"Not verified yet — compare the safety code to start":engine.Running&&peer.Online?"Online · Verified":"Offline · Messages are sent when both devices are connected";
        if(heading.Text!=title||heading.Tag as string!=selected){heading.Text=title;heading.Tag=selected;headerAvatar.Invalidate();}
        Set(subheading,about);var aboutColor=peer is {Trusted:false}?Theme.Warning:peer!=null&&engine.Running&&peer.Online?Theme.Online:Theme.Muted;if(subheading.ForeColor!=aboutColor)subheading.ForeColor=aboutColor;
        RenderFeed();
    }
    void RenderFeed()
    {
        // Per-conversation view state: newest N rendered, scroll position, cached cards.
        if(!chatViews.TryGetValue(selected!,out var current)){current=new ChatViewState(selected!,InitialVisibleMessages,0,feed.Width,TimestampMs(),true);chatViews[selected!]=current;}
        var page=engine.RecentMessages(selected!,Math.Max(InitialVisibleMessages,current.VisibleCount));
        var items=page.Items;
        // A chat first opened with fewer than ten messages must grow up to ten
        // as new messages arrive; keep any older pages the user has loaded.
        var visibleCount=Math.Min(page.TotalCount,Math.Max(InitialVisibleMessages,current.VisibleCount));
        if(current.VisibleCount<visibleCount){current=current with{VisibleCount=visibleCount};chatViews[selected!]=current;}
        int start=page.TotalCount-visibleCount;
        bool moreOlder=start>0;var today=DateTime.Today;
        var signatureFeed=selected+":"+(items.Length==0&&verify.Visible)+":"+feed.Width+":"+start+":"+today.Ticks+":"+string.Join("|",items.Select(m=>m.From+":"+m.Id+":"+m.Status+":"+(m.FileName.Length>0?engine.HasAttachment(m)+":"+engine.Downloading(m):"")));
        if(lastFeed==signatureFeed)return;
        lastFeed=signatureFeed;
        bool sameChat=feedConversation==selected,reset=!sameChat||feedWidth!=feed.Width;
        if(!sameChat)rebuilt=false;
        // After a change of width the feed already has its new size, so what counts is where it was before.
        bool bottom=!sameChat||(reset?heldAtEnd:AtEnd);var anchor=rebuilt?heldAnchor:FindTopAnchor();
        feed.SuspendLayout();
        // Empty-chat hints are not message cards, so remove the previous one
        // before a rebuild or chat switch instead of accumulating labels.
        emptyHint?.Dispose();emptyHint=null;
        if(reset){
            if(!sameChat&&feedConversation.Length>0){
                StashFeed(feedConversation);newBelow=false;Highlight(null);
                foreach(var separator in separators.Values)separator.Dispose();separators.Clear();rowSpacer?.Dispose();
                feed.AutoScrollPosition=Point.Empty;feed.Controls.Clear();cards.Clear();statusLabels.Clear();
            }else{feed.AutoScrollPosition=Point.Empty;ResetFeed();}
            feedConversation=selected!;feedWidth=feed.Width;
            var cached=current.Cards;var cachedLabels=current.StatusLabels;
            bool cachedAlive=cached is {Count:>0}&&current.FeedWidth==feed.Width&&cachedLabels!=null&&cached.Values.All(v=>!v.card.IsDisposed);
            if(cachedAlive&&cached!=null&&cachedLabels!=null){
                foreach(var pair in cached)cards[pair.Key]=pair.Value;
                foreach(var pair in cachedLabels)statusLabels[pair.Key]=pair.Value;
            }else foreach(var pair in cached??[])if(!pair.Value.card.IsDisposed)pair.Value.card.Dispose();
            chatViews[selected!]=current with{VisibleCount=Math.Max(current.VisibleCount,visibleCount),FeedWidth=feed.Width,Cards=cachedAlive?current.Cards:null,StatusLabels=cachedAlive?current.StatusLabels:null};
        }
        var keys=items.Select(m=>m.From+"/"+m.Id).ToHashSet();
        foreach(var key in cards.Keys.Where(k=>!keys.Contains(k)).ToArray()){cards[key].card.Dispose();cards.Remove(key);statusLabels.Remove(key);}
        if(items.Length>0&&!bottom&&items[^1].From!=engine.Id&&!cards.ContainsKey(items[^1].From+"/"+items[^1].Id))newBelow=true;
        // Top to bottom: older-history hint, then each day's separator and its messages.
        var ordered=new List<Control>();
        if(olderHint is {IsDisposed:true})olderHint=null;
        if(moreOlder){if(olderHint==null){olderHint=MessageLabel("Older messages — scroll up to load",9,Theme.Muted,RowWidth);olderHint.Anchor=AnchorStyles.Top;}ordered.Add(olderHint);}
        else if(olderHint?.Parent==feed)feed.Controls.Remove(olderHint);
        PeerEngine.Message? previous=null;DateTime previousDay=default;var days=new HashSet<string>();
        foreach(var m in items){
            var key=m.From+"/"+m.Id;var content=m.FileName.Length>0?engine.HasAttachment(m)+":"+engine.Downloading(m):"";
            var day=DateTimeOffset.FromUnixTimeMilliseconds(m.Time).LocalDateTime.Date;bool newDay=previous==null||day!=previousDay;
            if(newDay){
                var dayKey=day.Ticks+"|"+key;var label=MessageText.DayLabel(day,today);days.Add(dayKey);
                if(!separators.TryGetValue(dayKey,out var separator))separators[dayKey]=separator=DaySeparator(label);else Set(separator,label);
                ordered.Add(separator);
            }
            Control card;
            if(cards.TryGetValue(key,out var old)&&old.content==content)card=old.card;else{old.card?.Dispose();card=MessageCard(m);}
            cards[key]=(card,content,m);
            if(card is MessageBubble bubble)bubble.SetRun(!newDay&&previous!=null&&previous.From==m.From&&CallLogMarker.TryParse(previous.FileName)==null&&Math.Abs(m.Time-previous.Time)<5*60_000,S(10),S(2));
            ordered.Add(card);previous=m;previousDay=day;
        }
        foreach(var key in separators.Keys.Where(k=>!days.Contains(k)).ToArray()){separators[key].Dispose();separators.Remove(key);}
        if(items.Length==0){emptyHint=MessageLabel(send.Enabled||sendBusy?"A fresh start. Send a message or share a file.":"Verify this device to start chatting.",11,Theme.Muted,RowWidth);emptyHint.Anchor=AnchorStyles.Top;emptyHint.Margin=new Padding(0,S(48),0,0);ordered.Add(emptyHint);}
        if(rowSpacer is null or {IsDisposed:true})rowSpacer=new Panel{Margin=Padding.Empty,Size=new Size(RowWidth,S(14)),TabStop=false};
        ordered.Add(rowSpacer);
        foreach(var control in ordered)if(control.Parent!=feed)feed.Controls.Add(control);
        for(int i=ordered.Count-1;i>=0;i--)if(feed.Controls.GetChildIndex(ordered[i])!=i)feed.Controls.SetChildIndex(ordered[i],i);
        feed.ResumeLayout(true);UpdateTransferLabels();
        if(!sameChat&&!current.AtBottom)feed.AutoScrollPosition=new Point(0,Math.Min(current.ScrollY,feed.VerticalScroll.Maximum));
        else if(bottom)feed.AutoScrollPosition=new Point(0,feed.VerticalScroll.Maximum);
        else RestoreAnchor(anchor);
        feed.Invalidate(true);UpdateJump();
        if(sameChat&&reset&&IsHandleCreated){rebuilt=true;heldAtEnd=bottom;heldAnchor=anchor;BeginInvoke(new Action(SettleFeed));}
        var chosen=(files.SelectedItem as FileItem)?.Message.Id;files.Items.Clear();foreach(var m in items.Where(m=>m.FileName.Length>0))files.Items.Add(new FileItem(m));
        if(files.Items.Count>0)files.SelectedIndex=Math.Max(0,Enumerable.Range(0,files.Items.Count).FirstOrDefault(i=>((FileItem)files.Items[i]!).Message.Id==chosen));
        saveFile.Enabled=files.Items.Count>0;
    }
    // A narrower window measures the feed while the old, wider rows are still in it. Measure once more
    // when that layout is over, or a sideways scroll bar stays behind.
    void SettleFeed()
    {
        if(IsDisposed||!rebuilt&&!feed.HorizontalScroll.Visible)return;
        bool end=heldAtEnd,back=rebuilt;rebuilt=false;feed.PerformLayout();
        if(end)ScrollToEnd();else if(back){RestoreAnchor(heldAnchor);feed.Invalidate(true);UpdateJump();}
    }
    // Drops every control of the open feed; the next render builds it again.
    void ResetFeed()
    {
        // Without suspending, every removed row lays out all the remaining ones again.
        Highlight(null);feed.SuspendLayout();foreach(Control control in feed.Controls.Cast<Control>().ToArray())control.Dispose();
        feed.Controls.Clear();feed.ResumeLayout(false);cards.Clear();statusLabels.Clear();separators.Clear();olderHint?.Dispose();olderHint=emptyHint=rowSpacer=null;feedConversation="";newBelow=false;
    }
    // Forgets everything the window remembers about a conversation that was cleared or deleted.
    void ForgetView(string conversation)
    {
        if(chatViews.Remove(conversation,out var view))foreach(var pair in view.Cards??[])pair.Value.card.Dispose();
        thumbnails.RemoveConversation(conversation);drafts.Remove(conversation);lastFeed="";lastContacts="";
        if(selected==conversation){StopActivePlayer();ResetFeed();CancelReply();if(searchBar.Visible)CloseSearch();composer.Clear();ClearPendingAttachment();}
    }
    // Detach the currently attached conversation's live cards into its view state, then bound
    // the retained chat set so switching stays cheap without unbounded control memory.
    void StashFeed(string conversation)
    {
        if(!chatViews.TryGetValue(conversation,out var view))return;
        var state=view with{
            Cards=new(cards),StatusLabels=new(statusLabels),
            ScrollY=Math.Max(0,-feed.AutoScrollPosition.Y),FeedWidth=feedWidth,LastUse=TimestampMs(),
            AtBottom=AtEnd};
        chatViews[conversation]=state;
        EvictChatCache();
    }
    void EvictChatCache()
    {
        var cached=chatViews.Where(kv=>kv.Value.Cards is {Count:>0}).ToList();
        while((cached.Count>MaxCachedChats||cached.Sum(kv=>kv.Value.Cards!.Count)>MaxCachedCards)&&cached.Count>0){
            var lru=cached.OrderBy(kv=>kv.Value.LastUse).First();
            foreach(var pair in lru.Value.Cards!)pair.Value.card.Dispose();
            chatViews[lru.Key]=lru.Value with{Cards=null,StatusLabels=null};
            cached=chatViews.Where(kv=>kv.Value.Cards is {Count:>0}).ToList();
        }
    }
    // The wheel reaches the top: page in the next 20 older messages while keeping the current
    // first visible message pinned so the view cannot jump. One arrival loads exactly one page.
    void LoadOlderPage()
    {
        if(selected==null||loadingOlder)return;
        if(!chatViews.TryGetValue(selected,out var view))return;
        if(-feed.AutoScrollPosition.Y>24)return;
        int total=engine.RecentMessages(selected,view.VisibleCount+OlderPageSize).TotalCount;
        if(view.VisibleCount>=total)return;
        loadingOlder=true;
        try{
            chatViews[selected]=view with{VisibleCount=Math.Min(total,view.VisibleCount+OlderPageSize)};
            lastFeed="";Render();
        }finally{loadingOlder=false;}
    }
    // The first message in view and its distance from the top edge. Positions of rows move with the scrolling.
    (string? Key,int Offset) FindTopAnchor()
    {
        foreach(Control c in feed.Controls){
            if(c.Bottom<=0)continue;
            string? key=c is FlowLayoutPanel?cards.FirstOrDefault(kv=>kv.Value.card==c).Key:null;
            if(key!=null)return(key,c.Top);
        }
        return(null,0);
    }
    void RestoreAnchor((string? Key,int Offset) anchor)
    {
        if(anchor.Key==null)return;
        if(!cards.TryGetValue(anchor.Key,out var entry)||entry.card.Parent==null)return;
        feed.AutoScrollPosition=new Point(0,Math.Max(0,entry.card.Top-feed.AutoScrollPosition.Y-anchor.Offset));
    }
    static long TimestampMs()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public long ThumbnailCacheBytes=>thumbnails.Bytes;
    public long ThumbnailCacheMisses=>thumbnails.Misses;
    public long ThumbnailCacheHits=>thumbnails.Hits;
    public long ThumbnailCacheEvictions=>thumbnails.Evictions;
    public int CachedChatCount=>chatViews.Count(kv=>kv.Value.Cards is {Count:>0});
    public int CachedCardCount=>chatViews.Sum(kv=>kv.Value.Cards?.Count??0);
}
