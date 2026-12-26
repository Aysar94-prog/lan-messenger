namespace LanMessenger;
sealed partial class ChatWindow
{
    string folderDraftRoot = "";
    string lastAttachmentDirectory = ""; // Empty: Windows opens where this app was last.
    FolderArchiveDraft? pendingFolderArchive;
    CancellationTokenSource? folderPreparation;
    string folderPreparationText = "";
    // Stands in for the Windows dialogs in the integration harness: (fast, folder) to a path.
    Func<bool,bool,string?>? attachmentPicker=null;
    readonly ContextMenuStrip attachMenu=new();
    bool attachFast;

    async Task PrepareFolder(string path,string target,bool fast)
    {
        if(selected!=target||!send.Enabled)return;
        ClearPendingAttachment();
        var cancellation=new CancellationTokenSource();folderPreparation=cancellation;
        pendingAttachmentTarget=target;folderPreparationText="Reading the folder…";
        RenderPendingAttachment();Render();
        var progress=new Progress<FolderArchive.Progress>(p=>{
            if(IsDisposed||folderPreparation!=cancellation)return;
            folderPreparationText=$"{p.Entries:N0} entries · {FormatSize(p.Bytes)}";
            // Update just the label: recreating the Cancel button under the pointer loses clicks.
            if(attachmentDraft.Controls.Count==1&&attachmentDraft.Controls[0] is DraftCard card)card.Controls.OfType<TableLayoutPanel>().Single().Controls[1].Text=folderPreparationText;
        });
        FolderArchiveDraft? archive=null;
        try{
            archive=await Task.Run(()=>FolderArchive.Create(path,folderDraftRoot,(fast?PeerEngine.MaxFastFileSize:PeerEngine.MaxFileSize),cancellation.Token,progress));
            if(IsDisposed||folderPreparation!=cancellation||selected!=target||cancellation.IsCancellationRequested)return;
            folderPreparation=null;
            pendingFolderArchive=archive;pendingAttachmentPath=archive.Path;pendingAttachmentName=archive.Name;
            pendingFast=fast;archive=null;
        }
        catch(OperationCanceledException){}
        catch(Exception error){if(!IsDisposed&&folderPreparation==cancellation)MessageBox.Show(this,error.Message,"Could not prepare folder");}
        finally{
            archive?.Dispose();
            if(folderPreparation==cancellation){folderPreparation=null;pendingAttachmentTarget=null;}
            cancellation.Dispose();
            if(!IsDisposed){RenderPendingAttachment();Render();}
        }
    }
    // Windows has one dialog for files and another for folders, so the button asks which first.
    void BuildAttachMenu()
    {
        attachMenu.Items.Add("File…",null,async(_,_)=>await PickAttachment(attachFast,false));attachMenu.Items.Add("Folder…",null,async(_,_)=>await PickAttachment(attachFast,true));
        void Open(Control button,bool fast){attachFast=fast;attachMenu.Show(button,Point.Empty,ToolStripDropDownDirection.AboveRight);}
        attach.Click+=(_,_)=>Open(attach,false);fastTransfer.Click+=(_,_)=>Open(fastTransfer,true);
        attachmentDraft.Resize+=(_,_)=>FitDraftCard();
    }
    string? ChooseAttachment(bool fast,bool folder)
    {
        var how=fast?"fast, unencrypted, up to 1 TB":"encrypted, up to 1 GB";var start=Directory.Exists(lastAttachmentDirectory)?lastAttachmentDirectory:"";
        if(folder){
            using var folders=new FolderBrowserDialog{Description=$"Choose a folder to send as a ZIP ({how})",UseDescriptionForTitle=true,ShowNewFolderButton=false,InitialDirectory=start};
            return folders.ShowDialog(this)==DialogResult.OK?folders.SelectedPath:null;
        }
        using var files=new OpenFileDialog{Title=$"Choose a file to send ({how})",Filter="All files|*.*",InitialDirectory=start,RestoreDirectory=true};
        return files.ShowDialog(this)==DialogResult.OK?files.FileName:null;
    }
    async Task PickAttachment(bool fast,bool folder)
    {
        if(selected==null||!send.Enabled)return;var target=selected;
        var path=attachmentPicker!=null?attachmentPicker(fast,folder):ChooseAttachment(fast,folder);
        if(path==null||selected!=target)return;
        await StageAttachment(path,fast);
    }
    async Task StageAttachment(string path,bool fast)
    {
        if(selected==null||!send.Enabled)return;var target=selected;
        try{
            if(Directory.Exists(path)){
                lastAttachmentDirectory=Path.GetDirectoryName(path)??path;await PrepareFolder(path,target,fast);return;
            }
            var size=await Task.Run(()=>new FileInfo(path).Length);
            if(size>(fast?PeerEngine.MaxFastFileSize:PeerEngine.MaxFileSize))throw new IOException(fast?"Fast transfer limit is 1 TiB.":"Files must be 1 GiB or smaller. Use Fast file for a larger one.");
            if(selected!=target||!send.Enabled)return;
            ClearPendingAttachment();lastAttachmentDirectory=Path.GetDirectoryName(path)??lastAttachmentDirectory;
            pendingFast=fast;pendingAttachmentPath=path;pendingAttachmentName=Path.GetFileName(path);pendingAttachmentTarget=target;RenderPendingAttachment();composer.Focus();
        }catch(Exception e){if(!IsDisposed)MessageBox.Show(this,e.Message,"Could not prepare attachment");}
    }
    // The one card above the message box: what is about to be sent, how, and a way out of it.
    void ShowDraftCard(Control visual,string title,(string Text,Color Color)[] lines,RoundButton button)
    {
        int line=S(20),text=(lines.Length+1)*line;
        var card=new DraftCard{BackColor=Theme.Panel,ColumnCount=3,RowCount=1,Margin=Padding.Empty,Padding=new Padding(S(10),S(8),S(8),S(8)),Height=Math.Max(text,visual.Height)+S(16),AccessibleRole=AccessibleRole.Grouping,AccessibleName=string.Join(", ",lines.Select(l=>l.Text).Prepend(title))};
        card.ColumnStyles.Add(new(SizeType.AutoSize));card.ColumnStyles.Add(new(SizeType.Percent,100));card.ColumnStyles.Add(new(SizeType.AutoSize));card.RowStyles.Add(new(SizeType.Percent,100));
        visual.Anchor=button.Anchor=AnchorStyles.None;visual.Margin=new Padding(0,0,S(12),0);button.Margin=new Padding(S(8),0,0,0);
        var details=new TableLayoutPanel{ColumnCount=1,RowCount=lines.Length+1,Height=text,Anchor=AnchorStyles.Left|AnchorStyles.Right,Margin=Padding.Empty};details.ColumnStyles.Add(new(SizeType.Percent,100));
        foreach(var (words,color,font) in lines.Select(l=>(l.Text,l.Color,Theme.Font(9))).Prepend((title,Theme.Ink,Theme.Font(10,FontStyle.Bold)))){
            details.RowStyles.Add(new(SizeType.Absolute,line));var label=new LineLabel{Text=words,Font=font,ForeColor=color,Dock=DockStyle.Fill,Margin=Padding.Empty,UseMnemonic=false};
            tips.SetToolTip(label,words);details.Controls.Add(label);
        }
        card.Controls.Add(visual,0,0);card.Controls.Add(details,1,0);card.Controls.Add(button,2,0);
        attachmentDraft.Visible=true;pendingAttachmentRow.Height=card.Height+attachmentDraft.Padding.Vertical;attachmentDraft.Controls.Add(card);FitDraftCard();
    }
    void FitDraftCard(){if(attachmentDraft.Controls.Count==1&&attachmentDraft.Controls[0] is DraftCard card)card.Width=Math.Clamp(attachmentDraft.ClientSize.Width-attachmentDraft.Padding.Horizontal,S(240),S(620));}
    IconTile FileTile(string glyph)=>new(){Glyph=glyph,Size=new Size(S(48),S(48))};
    void RenderPendingAttachment()
    {
        foreach(Control control in attachmentDraft.Controls.Cast<Control>().ToArray())control.Dispose();attachmentDraft.Controls.Clear();
        bool empty=pendingAttachmentPath==null&&folderPreparation==null;attachmentDraft.AutoScroll=empty; // The card always fits; only the voice draft may need to scroll.
        composer.PlaceholderText=empty?"Write a message…":"Add a caption…";
        if(folderPreparation!=null){
            var cancel=new RoundButton{Text="Cancel",AutoSize=true};cancel.Click+=(_,_)=>{ClearPendingAttachment();Render();};
            ShowDraftCard(FileTile("\uE8B7"),"Preparing folder ZIP…",[(folderPreparationText,Theme.Muted)],cancel);return;
        }
        if(pendingAttachmentPath==null){attachmentDraft.Visible=false;pendingAttachmentRow.Height=0;lastVoicePanel="";RenderVoicePanel();return;}
        var path=pendingAttachmentPath;var folder=pendingFolderArchive;long size;try{size=new FileInfo(path).Length;}catch{size=0;}
        // Only decode a thumbnail for attachments small enough that reading them fully is cheap;
        // a large file just shows its name/size, matching how most desktop apps handle big attachments.
        Control? visual=null;
        if(size>0&&size<=ThumbnailPreviewCap&&folder==null){Image? thumb=null;try{thumb=TryImageThumbnail(File.ReadAllBytes(path),S(128),S(80));}catch{}
            if(thumb!=null){var name=pendingAttachmentName;visual=new PictureBox{Image=thumb,Size=thumb.Size,SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Hand,AccessibleName="Open the picture"};visual.Click+=(_,_)=>PreviewImagePath(path,name);visual.Disposed+=(_,_)=>thumb.Dispose();tips.SetToolTip(visual,"Open the picture");}}
        var kind=Path.GetExtension(pendingAttachmentName).TrimStart('.').ToUpperInvariant();
        var lines=new List<(string,Color)>{
            ((folder!=null?"Folder ZIP · receiver saves and extracts":kind.Length is >0 and <=8?kind:"File")+"  ·  "+FormatSize(size),Theme.Muted),
            pendingFast?("Fast transfer · unencrypted · "+(folder==null?"keep original until downloaded":"ZIP kept for downloads"),Theme.Warning):("Encrypted · add a caption or press Send",Theme.Muted)};
        if(folder?.SkippedLinks>0)lines.Add(($"{folder.SkippedLinks} links/junctions omitted",Theme.Warning));
        var remove=new RoundButton{Glyph="\uE711",GlyphSize=10,Plain=true,Round=true,Size=new Size(S(34),S(34)),AccessibleName="Remove"};tips.SetToolTip(remove,"Remove");remove.Click+=(_,_)=>{ClearPendingAttachment();composer.Focus();};
        ShowDraftCard(visual??FileTile(folder!=null?"\uE8B7":FileGlyph(pendingAttachmentName)),pendingAttachmentName,[..lines],remove);
    }
    void ClearPendingAttachment(){DeletePasteDraft(pendingAttachmentPath);folderPreparation?.Cancel();folderPreparation=null;pendingFolderArchive?.Dispose();pendingFolderArchive=null;pendingAttachmentPath=null;pendingAttachmentName="";pendingAttachmentTarget=null;pendingFast=false;if(!IsDisposed)RenderPendingAttachment();}
    Func<PeerEngine.Message,string?>? downloadDestinationPicker=null;
    Action<string>? openDownloadedFile=null;
    string? ChooseDownloadDestination(PeerEngine.Message message){
        if(downloadDestinationPicker!=null)return downloadDestinationPicker(message);
        using var dialog=new SaveFileDialog{FileName=message.FileName,Title="Download to",Filter="All files|*.*"};
        return dialog.ShowDialog(this)==DialogResult.OK?dialog.FileName:null;
    }
    async Task FileAction(PeerEngine.Message message)
    {
        try{
            if(engine.Downloading(message)){engine.CancelDownload(message);return;}
            var saved=engine.SavedDestination(message);
            if(saved.Length>0){if(openDownloadedFile!=null)openDownloadedFile(saved);else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(saved){UseShellExecute=true});return;}
            if(engine.HasAttachment(message)&&PeerEngine.IsImageAttachment(message)){PreviewImage(message);return;}
            if(!engine.Running){MessageBox.Show(this,"Go online to download this file.","Download");return;}
            var destination=engine.PendingDestination(message);
            if(destination.Length==0){destination=ChooseDownloadDestination(message);if(string.IsNullOrEmpty(destination))return;}
            var download=Task.Run(()=>engine.DownloadToAsync(message,destination));await Task.Delay(50);Render();await download;
        }catch(OperationCanceledException){}catch(Exception ex){if(!IsDisposed)MessageBox.Show(this,ex.Message,"Download");}
        finally{if(!IsDisposed)Render();}
    }
    void SaveAttachment(PeerEngine.Message message){using var dialog=new SaveFileDialog{FileName=message.FileName,Title="Save attachment",Filter="All files|*.*"};if(dialog.ShowDialog(this)!=DialogResult.OK)return;_=ExportAttachment(message,dialog.FileName);}
    // Streams straight to the destination file, decrypting on the fly — an export never needs
    // the whole attachment in memory either, same reasoning as the send/receive path.
    async Task ExportAttachment(PeerEngine.Message message,string destination){try{await Task.Run(()=>engine.ExportAttachmentAsync(message,destination));}catch(Exception e){if(!IsDisposed)MessageBox.Show(this,e.Message,"Could not save attachment");}}
    void PreviewImage(PeerEngine.Message message){try{PreviewImageCore(engine.ReadAttachment(message),message.FileName);}catch{MessageBox.Show(this,"This attachment cannot be opened as an image. Use Save to export it.","Image preview");}}
    void PreviewImagePath(string path,string name){try{PreviewImageCore(File.ReadAllBytes(path),name);}catch{MessageBox.Show(this,"This file is not a supported image.","Image preview");}}
    void PreviewImageCore(byte[] data,string name){using var bytes=new MemoryStream(data);using var decoded=Image.FromStream(bytes);if((long)decoded.Width*decoded.Height>32000000)throw new IOException();using var picture=new Bitmap(decoded);using var window=new ThemedForm{Text=name,Size=new Size(S(900),S(700)),StartPosition=FormStartPosition.CenterParent,BackColor=Color.FromArgb(20,24,31),KeyPreview=true};window.Controls.Add(new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,Image=picture,BackColor=window.BackColor});window.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape)window.Close();};window.ShowDialog(this);}
}
