namespace LanMessenger;
// Voice Messages (Phase 2 / Windows), W07: Candidate/Fetching/Playable/Invalid marked
// content/Unavailable cards, per tests/voice_messages/contract.md's Receiver states table,
// reused for the SENDER's own sent voice message too (see ChatWindowMessages.cs MessageCard's
// gate, which routes any message whose filename classifies as a voice Candidate through here
// regardless of `mine`). A sender's own message always already has the attachment locally
// right after sending, so ClassifyVoiceMessage resolves straight to Playable/Invalid without
// ever touching the Candidate/Fetching/Unavailable retrieval states, which only apply to a
// peer's recording.
sealed partial class ChatWindow
{
    enum VoiceCardState { Candidate,Fetching,Playable,Invalid,Unavailable }

    // Classification stays separate from content validation (contract.md): MessageCard's
    // caller-side gate (VoiceMarker.Classify) already guarantees the marker parses and its id
    // matches before this is ever reached, so a genuine Candidate always starts here; only a
    // fully retrieved, WAV-validated file becomes Playable, and only a Candidate whose
    // retrieved bytes fail that validation becomes Invalid marked content — a mismatched or
    // unparsed marker is never routed here at all (it renders as an ordinary attachment from
    // MessageCard directly).
    (VoiceCardState state,VoiceWavValidation? validation) ClassifyVoiceMessage(PeerEngine.Message message)
    {
        if(engine.HasAttachment(message)){
            try{
                var validation=VoiceWav.Validate(engine.ReadAttachment(message));
                return (validation.Pass?VoiceCardState.Playable:VoiceCardState.Invalid,validation);
            }catch{return (VoiceCardState.Invalid,null);}
        }
        if(engine.Downloading(message))return (VoiceCardState.Fetching,null);
        // Not yet retrieved and not currently fetching. Unavailable is reserved for a message
        // whose conversation is definitively gone from the current list (contact forgotten or
        // group left) — everything else, including "no peer online right now", stays a
        // Candidate awaiting the next automatic or manual retrieval attempt.
        var stillReachable=message.GroupId.Length>0?engine.Groups.Any(g=>g.Id==message.GroupId):engine.Peers.Any(p=>p.Id==message.From);
        return (stillReachable?VoiceCardState.Candidate:VoiceCardState.Unavailable,null);
    }

    // Returns true once it has added the card's voice-specific content (the caller still adds
    // the caption text afterward, same as any other attachment message).
    bool AddVoiceCard(Control card,PeerEngine.Message message,int width)
    {
        var (state,validation)=ClassifyVoiceMessage(message);
        var row=new FlowLayoutPanel{FlowDirection=FlowDirection.LeftToRight,WrapContents=false,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=new Padding(0,4,0,4)};
        switch(state){
            case VoiceCardState.Candidate:
                var candidateLabel=MessageLabel("Voice message",11,Theme.Ink,width-S(140),true);candidateLabel.AccessibleRole=AccessibleRole.StatusBar;row.Controls.Add(candidateLabel);
                var retryBtn=new RoundButton{Text="Retrieve",AutoSize=true,Primary=true,Margin=new Padding(S(10),0,0,0),AccessibleName="Retrieve this voice message"};retryBtn.Click+=(_,_)=>_=engine.DownloadAttachmentAsync(message);row.Controls.Add(retryBtn);
                break;
            case VoiceCardState.Fetching:
                var pct=transferProgress.TryGetValue(message.Id,out var p)&&p.total>0?$" {p.done*100/p.total}%":"";
                var fetchingLabel=MessageLabel("Voice message · Retrieving…"+pct,11,Theme.Ink,width-24);fetchingLabel.AccessibleRole=AccessibleRole.StatusBar;row.Controls.Add(fetchingLabel);
                break;
            case VoiceCardState.Playable:
                var duration=validation?.Info!.DurationMs??0;
                var playKey="msg:"+message.From+"/"+message.Id;
                var track=new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=new Padding(S(8),0,0,0)};
                var durationLabel=MessageLabel(VoicePlaybackText(playKey,duration,""),9,Theme.Muted,width-S(90));
                durationLabel.AccessibleRole=AccessibleRole.StatusBar;durationLabel.AccessibleName=durationLabel.Text;
                // After a clip finishes, activePlayer.Playing reads false (VoicePlayer clears it
                // the moment the last buffer completes), so this always re-settles on the Play
                // icon rather than staying stuck on Pause — both here and in Refresh() below.
                var playBtn=new RoundButton{Round=true,Primary=true,GlyphSize=12,Size=new Size(S(40),S(40)),Margin=Padding.Empty,AccessibleName="Play or pause this voice message"};
                var seekBar=BuildSeekBar(playKey);
                void Refresh(){
                    if(durationLabel.IsDisposed||playBtn.IsDisposed)return;
                    durationLabel.Text=VoicePlaybackText(playKey,duration,"");durationLabel.AccessibleName=durationLabel.Text;
                    ShowPlaying(playBtn,playKey);
                    UpdateSeekBar(playKey,seekBar,duration);
                }
                playBtn.Click+=(_,_)=>TogglePlayback(playKey,()=>LoadVoiceContent(engine.ReadAttachment(message)),Refresh);row.Controls.Add(playBtn);
                track.Controls.Add(seekBar);track.Controls.Add(durationLabel);row.Controls.Add(track);
                Refresh();
                break;
            case VoiceCardState.Invalid:
                // Falls back to the ordinary attachment treatment, backed by whatever copy is
                // already retrieved — never a second fetch attempt for this reason alone.
                var fileLabel=MessageLabel($"{message.FileName}  ·  {FormatSize(message.FileSize)}",10,Theme.Ink,width-24);fileLabel.Cursor=Cursors.Hand;fileLabel.Click+=async(_,_)=>await FileAction(message);row.Controls.Add(fileLabel);
                row.Controls.Add(FileButton(message));
                break;
            case VoiceCardState.Unavailable:
                var unavailableLabel=MessageLabel("Voice message · No longer available",11,Theme.Muted,width-24);unavailableLabel.AccessibleRole=AccessibleRole.StatusBar;row.Controls.Add(unavailableLabel);
                break;
        }
        card.Controls.Add(row);
        return true;
    }
}
