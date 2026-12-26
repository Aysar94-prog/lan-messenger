namespace LanMessenger;

// Search inside the open conversation, jumping to a message, and the jump-to-latest button.
sealed partial class ChatWindow
{
    // A jump loads every message from the hit to the end as live controls, so it is bounded; an
    // older hit opens on its own instead of building thousands of them.
    const int MaxJumpMessages=300;
    readonly TextBox searchBox=new(){Dock=DockStyle.Fill,PlaceholderText="Search in this conversation",AccessibleName="Search in this conversation"};
    readonly Label searchCount=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
    readonly RoundButton searchOlder=IconButton("\uE70E","Older match"),searchNewer=IconButton("\uE70D","Newer match"),searchClose=IconButton("\uE711","Close search (Esc)");
    readonly System.Windows.Forms.Timer searchDelay=new(){Interval=250};
    readonly RoundButton jumpLatest=new(){Text="Latest  ↓",Visible=false,Round=true,Primary=true,AccessibleName="Jump to the latest message"};
    readonly Panel feedHost=new(){Dock=DockStyle.Fill,Margin=Padding.Empty};
    TableLayoutPanel searchBar=null!;RowStyle searchRow=null!;
    PeerEngine.SearchHit[] searchHits=[];int searchIndex=-1,searchVersion;
    MessageBubble? highlighted;

    void BuildSearch()
    {
        searchBar=new(){Dock=DockStyle.Fill,ColumnCount=5,Visible=false,Margin=Padding.Empty,Padding=new Padding(S(12),0,S(10),0),BackColor=Theme.Surface};searchCount.Font=Theme.Font(9);searchCount.ForeColor=Theme.Muted;
        foreach(var b in new[]{searchOlder,searchNewer,searchClose}){b.Size=new Size(S(34),S(34));b.GlyphSize=10;tips.SetToolTip(b,b.AccessibleName);}
        searchBar.RowCount=1;searchBar.RowStyles.Add(new(SizeType.Percent,100));searchBar.ColumnStyles.Add(new(SizeType.Percent,100));foreach(int width in new[]{110,40,40,40})searchBar.ColumnStyles.Add(new(SizeType.Absolute,S(width)));
        searchBar.Controls.Add(new RoundField(searchBox,"\uE721"){Margin=new Padding(0,S(4),0,S(8))},0,0);searchBar.Controls.Add(searchCount,1,0);searchBar.Controls.Add(searchOlder,2,0);searchBar.Controls.Add(searchNewer,3,0);searchBar.Controls.Add(searchClose,4,0);
        searchButton.Click+=(_,_)=>{if(searchBar.Visible)CloseSearch();else OpenSearch();};searchClose.Click+=(_,_)=>CloseSearch();
        searchOlder.Click+=(_,_)=>MoveSearch(1);searchNewer.Click+=(_,_)=>MoveSearch(-1);
        searchBox.TextChanged+=(_,_)=>{SetDirection(searchBox);searchDelay.Stop();searchDelay.Start();};
        searchDelay.Tick+=async(_,_)=>{searchDelay.Stop();await RunSearch();};
        searchBox.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;MoveSearch(e.Shift?-1:1);}else if(e.KeyCode is Keys.Up or Keys.Down){e.SuppressKeyPress=true;MoveSearch(e.KeyCode==Keys.Up?1:-1);}};
        feedHost.Controls.Add(feed);feedHost.Controls.Add(jumpLatest);jumpLatest.Size=new Size(S(104),S(34));jumpLatest.BringToFront();
        feedHost.Resize+=(_,_)=>PlaceJump();feed.Scrolled+=UpdateJump;jumpLatest.Click+=(_,_)=>{ScrollToEnd();composer.Focus();};
    }
    void OpenSearch(){if(selected==null)return;searchBar.Visible=true;searchRow.Height=S(48);searchBox.Focus();searchBox.SelectAll();}
    void CloseSearch()
    {
        searchDelay.Stop();searchVersion++;searchHits=[];searchIndex=-1;searchBar.Visible=false;searchRow.Height=0;searchCount.Text="";searchBox.Clear();searchDelay.Stop();Highlight(null);
        if(composer.CanFocus)composer.Focus();
    }
    async Task RunSearch()
    {
        var conversation=selected;var query=searchBox.Text;int version=++searchVersion;if(conversation==null||!searchBar.Visible)return;
        var hits=await Task.Run(()=>engine.Search(conversation,query));
        if(IsDisposed||version!=searchVersion||selected!=conversation)return; // A newer query or another chat won.
        searchHits=hits;searchIndex=-1;Highlight(null);
        if(hits.Length>0)MoveSearch(1);else searchCount.Text=query.Trim().Length==0?"":"No matches";
    }
    void MoveSearch(int step)
    {
        if(searchHits.Length==0)return;searchIndex=(searchIndex+step+searchHits.Length)%searchHits.Length;
        searchCount.Text=$"{searchIndex+1} of {searchHits.Length}"+(searchHits.Length>=200?"+":"");ShowMessage(searchHits[searchIndex]);
    }
    void ShowMessage(PeerEngine.SearchHit hit)
    {
        if(selected==null)return;var key=hit.Message.From+"/"+hit.Message.Id;
        if(!cards.ContainsKey(key)){
            // Looked up again: any number of messages may have arrived or gone since the search ran.
            int fromEnd=engine.FromEnd(selected,hit.Message.From,hit.Message.Id);if(fromEnd==0){searchCount.Text="Deleted";return;}
            if(fromEnd>MaxJumpMessages){ShowOldMessage(hit.Message);return;}
            if(!chatViews.TryGetValue(selected,out var view))return;
            chatViews[selected]=view with{VisibleCount=Math.Max(view.VisibleCount,fromEnd+5)};lastFeed="";Render();
        }
        if(!cards.TryGetValue(key,out var entry)){searchCount.Text="Deleted";return;}
        feed.AutoScrollPosition=new Point(0,Math.Max(0,entry.card.Top-feed.AutoScrollPosition.Y-feed.ClientSize.Height/3));feed.Invalidate(true);
        Highlight(entry.card as MessageBubble);UpdateJump();
    }
    void Highlight(MessageBubble? card){if(highlighted is {IsDisposed:false})highlighted.Highlighted=false;highlighted=card;if(card!=null)card.Highlighted=true;}
    void ShowOldMessage(PeerEngine.Message m)
    {
        using var dialog=new ThemedForm{Text=(m.From==engine.Id?"You":engine.DisplayName(m.From))+" · "+DateTimeOffset.FromUnixTimeMilliseconds(m.Time).LocalDateTime.ToString("MMM d, yyyy HH:mm"),Size=new Size(S(520),S(320)),StartPosition=FormStartPosition.CenterParent,Font=Font};
        var text=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,Text=((m.FileName.Length>0?MessageText.Excerpt(m)+"\n\n":"")+m.Text).Replace("\n","\r\n")};
        var body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(S(16)),BackColor=Theme.Field};body.Controls.Add(text);dialog.Controls.Add(body);
        dialog.Shown+=(_,_)=>{SetDirection(text);text.Select(0,0);};dialog.KeyPreview=true;dialog.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape)dialog.Close();};dialog.ShowDialog(this);
    }

    bool AtEnd=>!feed.VerticalScroll.Visible||-feed.AutoScrollPosition.Y+feed.ClientSize.Height>=feed.DisplayRectangle.Height-S(60);
    void PlaceJump()=>jumpLatest.Location=new Point(Math.Max(0,feedHost.Width-jumpLatest.Width-S(28)),Math.Max(0,feedHost.Height-jumpLatest.Height-S(12)));
    bool heldAtEnd=true; // Where the reader was before the feed was resized by a reply bar, a draft or the window.
    void UpdateJump(){heldAtEnd=AtEnd;bool show=selected!=null&&feedConversation==selected&&!AtEnd;if(!show)newBelow=false;Set(jumpLatest,newBelow?"New  ↓":"Latest  ↓");if(jumpLatest.Visible!=show){PlaceJump();jumpLatest.Visible=show;}}
    void ScrollToEnd(){feed.AutoScrollPosition=new Point(0,feed.VerticalScroll.Maximum);feed.Invalidate(true);UpdateJump();}
}
