using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
namespace LanMessenger;
sealed partial class ChatWindow
{
    void ClearChat(){if(selected==null)return;if(MessageBox.Show(this,"Clear this conversation on this device? Local messages and attachments will be removed and pending sends cancelled. Other devices keep their copies.","Clear conversation",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;try{engine.ClearConversation(selected);ForgetView(selected);Render();}catch(Exception e){MessageBox.Show(this,e.Message,"Could not clear conversation");}}
    void DeleteConversationConfirm()
    {
        if(selected==null)return;
        var owned=engine.Groups.FirstOrDefault(x=>x.Id==selected);var item=new ContactItem(selected,owned?.Name??engine.DisplayName(selected),"",owned!=null);
        if(item.Group){
            if(owned!=null&&owned.Owner==engine.Id){
                var others=owned.Members.Where(m=>m!=engine.Id).ToArray();
                if(others.Length>0){ShowTransferOwnershipPicker(owned,others);return;}
            }
        }
        var title=item.Group?"Leave group":"Delete conversation";
        var message=item.Group
            ?$"Leave \"{item.Name}\"? You'll need a new invitation to rejoin. Other members keep the group and their own copies."
            :$"Delete \"{item.Name}\" entirely? This removes the conversation and its attachments, and revokes verification. Seeing this device again on the network starts from an unverified state. Other devices keep their own copies.";
        if(MessageBox.Show(this,message,title,MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
        try{
            engine.DeleteConversation(item.Id);
            ForgetView(item.Id);preferences.Forget(item.Id);if(selected==item.Id)selected=null;Render();
        }catch(Exception e){MessageBox.Show(this,e.Message,item.Group?"Could not leave group":"Could not delete conversation");}
    }
    // Shown instead of the normal leave confirmation when the local user is this group's owner and
    // other members remain — leaving requires handing off first. Confirming starts the handoff; the
    // actual departure completes automatically, in the background, once every other member has caught
    // up (see PLAN-GROUP-OWNERSHIP-TRANSFER.md), not immediately when this dialog closes.
    void ShowTransferOwnershipPicker(PeerEngine.Group g,string[] others)
    {
        using var dialog=new ThemedForm{Text="Choose a new admin",Size=new Size(440,Math.Min(560,220+others.Length*40)),StartPosition=FormStartPosition.CenterParent,Font=Font};
        var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(18)),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};
        layout.Controls.Add(MessageLabel($"You're the admin of \"{g.Name}\". Choose who takes over before you leave. You'll leave automatically, in the background, once they and everyone else have caught up.",10,Theme.Muted,S(390)));
        foreach(var id in others){
            var row=new FlowLayoutPanel{FlowDirection=FlowDirection.LeftToRight,WrapContents=false,AutoSize=true,Margin=new Padding(0,4,0,4)};
            row.Controls.Add(MessageLabel(engine.DisplayName(id),11,Theme.Ink,S(240)));
            var pick=new RoundButton{Text="Make admin",AutoSize=true};
            pick.Click+=async(_,_)=>{
                pick.Enabled=false;
                try{await engine.TransferOwnership(g.Id,id);dialog.Close();lastContacts="";lastFeed="";Render();}
                catch(Exception e){MessageBox.Show(dialog,e.Message,"Could not transfer ownership");}
                finally{if(!pick.IsDisposed)pick.Enabled=true;}
            };
            row.Controls.Add(pick);
            layout.Controls.Add(row);
        }
        var cancel=new RoundButton{Text="Cancel",AutoSize=true};cancel.Click+=(_,_)=>dialog.Close();layout.Controls.Add(cancel);
        dialog.Controls.Add(layout);dialog.ShowDialog(this);
    }
    void DeleteAllDataConfirm()
    {
        if(MessageBox.Show(this,"Delete ALL app data? This permanently removes every conversation, contact, group and downloaded file on this device. Your profile name and picture are kept. This cannot be undone.","Delete app data",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
        try{
            engine.DeleteAllData();
            foreach(var conversation in chatViews.Keys.ToList())ForgetView(conversation);
            drafts.Clear();selected=null;preferences.ForgetAll();ResetFeed();composer.Clear();ClearPendingAttachment();Render();
        }catch(Exception e){MessageBox.Show(this,e.Message,"Could not delete app data");}
    }
    void ShowMembers()
    {
        var g=engine.Groups.FirstOrDefault(g=>g.Id==selected);if(g==null)return;
        var known=engine.AllKnownMembers(g.Id);bool isOwner=g.Owner==engine.Id;
        using var dialog=new ThemedForm{Text=g.Name+" · Members",Size=new Size(460,Math.Min(640,140+known.Length*44)),StartPosition=FormStartPosition.CenterParent,Font=Font};
        var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(18)),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};
        layout.Controls.Add(MessageLabel("Every pair must verify each other to exchange group messages.",10,Theme.Muted,S(400)));
        foreach(var (id,active) in known){
            var row=new FlowLayoutPanel{FlowDirection=FlowDirection.LeftToRight,WrapContents=false,AutoSize=true,Margin=new Padding(0,4,0,4)};
            var status=id==engine.Id?" (you)":id==g.Owner?" · Admin":engine.Peers.Any(p=>p.Id==id&&p.Trusted)?" · Verified":" · Verify in People";
            // Owner-only, and only meaningful for a currently-active member other than yourself — never
            // implies the group as a whole is consistent, just whether this one member has caught up.
            var sync=isOwner&&active&&id!=engine.Id?(engine.MemberAckedVersion(g.Id,id)>=g.MembersVersion?" · Synced":" · Catching up"):"";
            row.Controls.Add(MessageLabel(engine.DisplayName(id)+status+sync+(active?"":" · Left"),11,Theme.Ink,!active&&isOwner?190:280));
            if(isOwner&&!active){
                var reinvite=new RoundButton{Text="Re-invite",AutoSize=true};
                reinvite.Click+=async(_,_)=>{reinvite.Enabled=false;try{await engine.ReinviteMember(g.Id,id);dialog.Close();}catch(Exception e){MessageBox.Show(dialog,e.Message,"Could not re-invite");}finally{if(!reinvite.IsDisposed)reinvite.Enabled=true;}};
                row.Controls.Add(reinvite);
            }
            layout.Controls.Add(row);
        }
        var close=new RoundButton{Text="Close",AutoSize=true};close.Click+=(_,_)=>dialog.Close();layout.Controls.Add(close);
        dialog.Controls.Add(layout);dialog.ShowDialog(this);
    }
    void CreateGroup()
    {
        var peers=engine.Peers.Where(p=>p.Trusted).ToArray();if(peers.Length<2){MessageBox.Show(this,"Verify at least two contacts before creating a group.","New group");return;}
        using var dialog=new ThemedForm{Text="New group",Size=new Size(S(440),S(470)),StartPosition=FormStartPosition.CenterParent,Font=Font};
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(18)),RowCount=4,ColumnCount=1};layout.RowStyles.Add(new(SizeType.Absolute,40));layout.RowStyles.Add(new(SizeType.Absolute,45));layout.RowStyles.Add(new(SizeType.Percent,100));layout.RowStyles.Add(new(SizeType.Absolute,45));
        var name=new TextBox{PlaceholderText="Group name",MaxLength=50,Dock=DockStyle.Fill};var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true};foreach(var p in peers)list.Items.Add(p.Name+"\u200E · "+p.Id[..6]);var create=new RoundButton{Text="Create group",Primary=true,Dock=DockStyle.Fill};layout.Controls.Add(name,0,0);layout.Controls.Add(new Label{Text="Choose 2–15 verified contacts",AutoSize=true},0,1);layout.Controls.Add(list,0,2);layout.Controls.Add(create,0,3);dialog.Controls.Add(layout);
        create.Click+=(_,_)=>{try{var id=engine.CreateGroup(name.Text,list.CheckedIndices.Cast<int>().Select(i=>peers[i].Id));dialog.Close();OpenConversation(id);}catch(Exception e){MessageBox.Show(dialog,e.Message,"Could not create group");}};dialog.ShowDialog(this);
    }

    void ShowNotification(string? peer,string title,string text)
    {
        if(IsDisposed||exiting)return;
        notificationPeer=peer;
        tray.BalloonTipTitle=title.Length>60?title[..60]:title;
        tray.BalloonTipText=text;
        tray.BalloonTipIcon=ToolTipIcon.Info;
        tray.ShowBalloonTip(5000);NotificationCount++;
        try{System.Media.SystemSounds.Asterisk.Play();}catch{ /* Sound availability must not interrupt reception. */ }
    }
    void RestoreWindow(string? peer=null)
    {
        Show();WindowState=FormWindowState.Normal;Activate();if(peer!=null&&contactFilter.TextLength>0)contactFilter.Clear();Render();
        if(peer!=null){for(int i=0;i<contacts.Items.Count;i++)if(((ContactItem)contacts.Items[i]).Id==peer){contacts.SelectedIndex=i;break;}}Render();
    }
    void VerifyDevice()
    {
        if(selected==null)return;var peer=engine.Peers.First(p=>p.Id==selected);
        try{
            string code=engine.PairingCode(peer.Id);string formatted=string.Join(" ",Enumerable.Range(0,8).Select(i=>code.Substring(i*8,8)));
            using var dialog=new ThemedForm{Text="Verify device",Size=new Size(S(660),S(325)),StartPosition=FormStartPosition.CenterParent,Font=Font};
            var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(18)),FlowDirection=FlowDirection.TopDown,WrapContents=false};
            layout.Controls.Add(new Label{Text=peer.KeyChanged?"KEY CHANGED — do not send until you have checked with this person.":"Compare this entire safety code on BOTH devices in person or through a trusted channel.",AutoSize=true,MaximumSize=new Size(S(590),0)});
            layout.Controls.Add(new TextBox{Text=formatted,ReadOnly=true,Multiline=true,TextAlign=HorizontalAlignment.Center,BorderStyle=BorderStyle.FixedSingle,Width=S(590),Height=S(72),Margin=new Padding(0,S(12),0,S(12)),Font=new Font("Consolas",15)});
            layout.Controls.Add(new Label{Text="On the other device, select your contact and open Verify device. Confirm on each device only if all groups match.",AutoSize=true,MaximumSize=new Size(S(590),0)});
            var confirm=new RoundButton{Text="Codes match — verify",AutoSize=true,Primary=true,Enabled=!peer.KeyChanged};var revoke=new RoundButton{Text="Revoke verification",AutoSize=true,Enabled=peer.Verified.Length>0};var trusted=new RoundButton{Text="Trusted call access…",AutoSize=true,Enabled=peer.Trusted};var row=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=new Padding(0,S(14),0,0)};row.Controls.AddRange([confirm,revoke,trusted]);layout.Controls.Add(row);dialog.Controls.Add(layout);
            confirm.Click+=(_,_)=>{try{engine.Verify(peer.Id,code);dialog.Close();Render();}catch(Exception error){MessageBox.Show(error.Message,"Verification failed");}};
            revoke.Click+=(_,_)=>{if(MessageBox.Show("Stop trusting this device? Messages will stay queued until you compare and verify its code again.","Revoke verification",MessageBoxButtons.YesNo)==DialogResult.Yes){engine.Revoke(peer.Id);dialog.Close();Render();}};
            trusted.Click+=(_,_)=>ShowTrustedCallAccess(peer,dialog);
            dialog.ShowDialog(this);
        }catch(Exception e){MessageBox.Show(e.Message,"Verify device");}
    }

    void ShowTrustedCallAccess(PeerEngine.Peer peer,Form owner,bool closeOwnerOnSave=true)
    {
        var mask=engine.TrustedCallMask(peer.Id);
        using var dialog=new ThemedForm{Text="Trusted call access",Size=new Size(S(540),S(400)),StartPosition=FormStartPosition.CenterParent,Font=Font};
        var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(S(18)),AutoScroll=true};
        panel.Controls.Add(new Label{Text="What a verified device may do without asking you each time. Grants are per device and are dropped the moment that device is no longer verified.",AutoSize=true,MaximumSize=new Size(S(480),0)});
        var voice=new CheckBox{Text="Automatically answer voice calls",AutoSize=true,Checked=(mask&PeerEngine.TrustedAutoAnswerVoice)!=0};
        // The video grants stay editable even where this computer cannot run the video adapter:
        // hiding them would silently discard grants that were made earlier.
        var video=new CheckBox{Text="Automatically answer video calls",AutoSize=true,Checked=(mask&PeerEngine.TrustedAutoAnswerVideo)!=0};
        var camera=new CheckBox{Text="Allow this device to turn my camera on or off",AutoSize=true,Checked=(mask&PeerEngine.TrustedRemoteCamera)!=0};
        var speaker=new CheckBox{Text="Allow this device to switch my audio between earpiece and speaker",AutoSize=true,Checked=(mask&PeerEngine.TrustedRemoteSpeaker)!=0};
        if(callController?.VideoEnabled!=true)panel.Controls.Add(new Label{Text="Video is not available on this computer, so a video call connects as audio only.",AutoSize=true,MaximumSize=new Size(S(480),0),ForeColor=Theme.Muted});
        var save=new RoundButton{Text="Save",AutoSize=true,Primary=true,Margin=new Padding(0,S(14),0,0)};panel.Controls.AddRange([voice,video,camera,speaker,save]);dialog.Controls.Add(panel);
        save.Click+=(_,_)=>
        {
            var next=0;
            if(voice.Checked)next|=PeerEngine.TrustedAutoAnswerVoice;
            if(video.Checked)next|=PeerEngine.TrustedAutoAnswerVideo;
            if(camera.Checked)next|=PeerEngine.TrustedRemoteCamera;
            if(speaker.Checked)next|=PeerEngine.TrustedRemoteSpeaker;
            // Each grant that acts on this machine gets its own consent prompt, shown only when the
            // grant is newly taken. Remote camera control is the one that moves a physical device
            // and exposes a picture, so it must never ride along silently with auto-answer.
            if((next&PeerEngine.TrustedRemoteCamera)!=0&&(mask&PeerEngine.TrustedRemoteCamera)==0
                &&MessageBox.Show(owner,"This device will be able to turn your camera on and off during a call, and see the picture.","Enable remote camera control",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning)!=DialogResult.OK)return;
            if((next&PeerEngine.TrustedAutoAnswerVoice)!=0&&(mask&PeerEngine.TrustedAutoAnswerVoice)==0
                &&MessageBox.Show(owner,"Calls from this device will connect immediately and may activate your microphone. You can mute or hang up at any time.","Enable trusted call access",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning)!=DialogResult.OK)return;
            engine.SetTrustedCallMask(peer.Id,next);dialog.Close();if(closeOwnerOnSave)owner.Close();Render();
        };
        dialog.ShowDialog(owner);
    }

    static string PermissionScopeLabel(int mask)
    {
        var scopes=new List<string>();
        if((mask&PeerEngine.TrustedAutoAnswerVoice)!=0)scopes.Add("Voice auto-answer");
        if((mask&PeerEngine.TrustedAutoAnswerVideo)!=0)scopes.Add("Video auto-answer");
        if((mask&PeerEngine.TrustedRemoteCamera)!=0)scopes.Add("Remote camera");
        if((mask&PeerEngine.TrustedRemoteSpeaker)!=0)scopes.Add("Remote speaker");
        return scopes.Count==0?"No permissions":string.Join(" · ",scopes);
    }

    void ShowPermissionsMenu()
    {
        using var dialog=new ThemedForm{Text="Call permissions",Size=new Size(S(440),S(225)),StartPosition=FormStartPosition.CenterParent,Font=Font,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
        var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(22)),FlowDirection=FlowDirection.TopDown,WrapContents=false};
        panel.Controls.Add(MessageLabel("Review permissions by direction. Masters are devices you granted access to; Slave devices granted access to you.",10,Theme.Muted,S(380)));
        var masters=new RoundButton{Text="Masters — permissions I granted",Size=new Size(S(380),S(38))};
        var slave=new RoundButton{Text="Slave — permissions granted to me",Size=new Size(S(380),S(38))};
        masters.Click+=(_,_)=>{dialog.Hide();ShowPermissionDevices(true);dialog.Show();};
        slave.Click+=(_,_)=>{dialog.Hide();ShowPermissionDevices(false);dialog.Show();};
        panel.Controls.Add(masters);panel.Controls.Add(slave);dialog.Controls.Add(panel);dialog.ShowDialog(this);
    }

    void ShowPermissionDevices(bool masters)
    {
        using var dialog=new ThemedForm{Text=masters?"Masters":"Slave",Size=new Size(S(680),S(560)),StartPosition=FormStartPosition.CenterParent,Font=Font};
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(16)),ColumnCount=1,RowCount=3};
        root.RowStyles.Add(new(SizeType.Absolute,58));root.RowStyles.Add(new(SizeType.Percent,100));root.RowStyles.Add(new(SizeType.Absolute,46));
        var explanation=masters
            ?"Devices you granted permissions to. Select a device to edit or revoke its permissions."
            :"Devices that granted permissions to you. Only that device can change its grant; results are verified and session-only.";
        root.Controls.Add(MessageLabel(explanation,10,Theme.Muted,S(620)),0,0);
        var list=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=Theme.Field,Padding=new Padding(S(8))};root.Controls.Add(list,0,1);
        var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
        var refresh=new RoundButton{Text="Refresh",AutoSize=true,Visible=!masters};var close=new RoundButton{Text="Close",AutoSize=true};close.Click+=(_,_)=>dialog.Close();footer.Controls.Add(refresh);footer.Controls.Add(close);root.Controls.Add(footer,0,2);dialog.Controls.Add(root);
        bool refreshing=false;
        void RenderRows()
        {
            list.SuspendLayout();list.Controls.Clear();int shown=0,unknown=0;
            foreach(var peer in engine.Peers.Where(p=>p.Trusted).OrderBy(p=>p.Name,StringComparer.CurrentCultureIgnoreCase))
            {
                int mask;string state;
                if(masters){mask=engine.TrustedCallMask(peer.Id);if(mask==0)continue;state=peer.Online?"Online":"Offline";}
                else{
                    var remote=engine.RemoteCallGrantStatus(peer.Id);
                    if(remote==null){unknown++;continue;}
                    mask=remote.Mask;if(mask==0)continue;
                    var checkedText=DateTimeOffset.FromUnixTimeMilliseconds(remote.CheckedAt).LocalDateTime.ToString("g");
                    state=remote.Fresh?"Confirmed now":$"Last checked {checkedText}";
                    if(!peer.Online)state+=" · Offline";
                }
                shown++;
                var row=new Panel{Width=S(610),Height=S(76),Margin=new Padding(2,3,2,3),BackColor=Theme.Panel};
                row.Controls.Add(new Label{Text=peer.Name,Font=new Font(Font,FontStyle.Bold),Location=new Point(S(12),S(8)),AutoSize=true,MaximumSize=new Size(S(430),S(24))});
                row.Controls.Add(new Label{Text=PermissionScopeLabel(mask)+"\n"+state,Location=new Point(S(12),S(32)),AutoSize=true,MaximumSize=new Size(S(470),S(40)),ForeColor=Theme.Muted});
                var open=new RoundButton{Text=masters?"Edit":"Details",AutoSize=true,Location=new Point(S(510),S(20))};
                if(masters)open.Click+=(_,_)=>{ShowTrustedCallAccess(peer,dialog,false);RenderRows();};
                else open.Click+=(_,_)=>MessageBox.Show(dialog,$"Permissions {peer.Name} granted this device:\n\n{PermissionScopeLabel(mask)}\n\n{state}\n\nThe remote device remains authoritative.",peer.Name,MessageBoxButtons.OK,MessageBoxIcon.Information);
                row.Controls.Add(open);list.Controls.Add(row);
            }
            if(shown==0)list.Controls.Add(MessageLabel(masters?"No verified devices currently have permissions from you.":"No devices have confirmed permissions for you.",11,Theme.Ink,S(580)));
            if(!masters&&unknown>0)list.Controls.Add(MessageLabel($"{unknown} verified device(s): permission status unknown. Offline or older devices may not support this query.",9,Theme.Muted,S(580)));
            list.ResumeLayout();
        }
        async Task RefreshSlave()
        {
            if(masters||refreshing||dialog.IsDisposed)return;refreshing=true;refresh.Enabled=false;refresh.Text="Refreshing…";
            try{await Task.Run(()=>{foreach(var peer in engine.Peers)if(peer.Trusted&&peer.Online)engine.RefreshRemoteCallGrant(peer.Id);});}
            finally{if(!dialog.IsDisposed){refreshing=false;refresh.Enabled=true;refresh.Text="Refresh";RenderRows();}}
        }
        refresh.Click+=async(_,_)=>await RefreshSlave();
        var timer=new System.Windows.Forms.Timer{Interval=5000};timer.Tick+=async(_,_)=>await RefreshSlave();
        dialog.Shown+=async(_,_)=>{RenderRows();if(!masters){timer.Start();await RefreshSlave();}};
        dialog.FormClosed+=(_,_)=>timer.Dispose();
        dialog.ShowDialog(this);
    }
    async Task AddAddress()
    {
        using var dialog=new ThemedForm{Text="Add a device",Size=new Size(S(490),S(230)),StartPosition=FormStartPosition.CenterParent,Font=Font};
        var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(15)),FlowDirection=FlowDirection.TopDown};
        var ips=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up).SelectMany(n=>n.GetIPProperties().UnicastAddresses).Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork&&!IPAddress.IsLoopback(a.Address)).Select(a=>a.Address.ToString());
        layout.Controls.Add(new Label{Text="Your IP: "+string.Join(", ",ips),AutoSize=true,MaximumSize=new Size(S(440),0)});
        var address=new TextBox{Width=S(420),Margin=new Padding(0,S(14),0,S(10)),PlaceholderText="Other device IP, e.g. 192.168.1.20"};var connect=new RoundButton{Text="Find device",AutoSize=true,Primary=true};layout.Controls.Add(address);layout.Controls.Add(connect);dialog.Controls.Add(layout);
        connect.Click+=async(_,_)=>{connect.Enabled=false;try{await engine.AddAddress(address.Text);dialog.Close();Render();}catch(Exception){MessageBox.Show("Device not reachable. Check its IP, LAN Messenger, Wi-Fi and firewall.","Could not find device");}finally{if(!connect.IsDisposed)connect.Enabled=true;}};
        dialog.ShowDialog(this);await Task.CompletedTask;
    }
    async Task ChangeAvatar()
    {
        using var dialog=new OpenFileDialog{Title="Choose a profile picture",Filter="Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        try{
            var data=await Task.Run(()=>File.ReadAllBytes(dialog.FileName));
            var thumb=TryImageThumbnail(data,256,256)??throw new IOException("This file is not a supported image.");
            using var bytes=new MemoryStream();thumb.Save(bytes,System.Drawing.Imaging.ImageFormat.Png);
            engine.SetAvatar(bytes.ToArray());
            avatarImage?.Dispose();avatarImage=thumb;avatarBox.Invalidate();
        }catch(Exception e){MessageBox.Show(this,e.Message,"Could not set profile picture");}
    }
    void ShowAbout()
    {
        using var dialog=new ThemedForm{Text="About LAN Messenger",Size=new Size(S(430),S(265)),StartPosition=FormStartPosition.CenterParent,Font=Font,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
        var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(S(20)),FlowDirection=FlowDirection.TopDown,WrapContents=false};
        layout.Controls.Add(new Label{Text="LAN Messenger",Font=new Font("Segoe UI",16,FontStyle.Bold),ForeColor=Theme.Ink,AutoSize=true});
        layout.Controls.Add(MessageLabel($"Version {AppVersion}",11,Theme.Muted,S(360)));
        layout.Controls.Add(MessageLabel("Private messaging between Windows, Linux and Android devices on a local network. No central server, host laptop, account or Internet relay.",10,Theme.Ink,S(360)));
        layout.Controls.Add(MessageLabel($"Your device ID: {engine.Id}",9,Theme.Muted,S(360)));
        var close=new RoundButton{Text="Close",AutoSize=true};close.Click+=(_,_)=>dialog.Close();layout.Controls.Add(close);
        dialog.Controls.Add(layout);dialog.ShowDialog(this);
    }
}
