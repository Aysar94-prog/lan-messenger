using System.Reflection;
using LanMessenger;

// The 3.2 window: layout at two sizes and both themes, plus replies, search, links, direction,
// pin/mute, paste, delete and theme switching on a real window with three real engines on loopback.
// Writes screenshots for a person to look at; every behaviour below is also asserted.
static class Gallery
{
 const BindingFlags Any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
 public static void Run(string output)
 {
  var root=Path.Combine(Path.GetFullPath(output),"gallery-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
  File.WriteAllText(Path.Combine(root,"network-preference.txt"),"Offline");File.WriteAllText(Path.Combine(root,"ui-preferences.txt"),"theme\tLight");
  var type=Assembly.Load("LanMessenger").GetType("LanMessenger.ChatWindow")!;
  using var form=(Form)Activator.CreateInstance(type,new object?[]{root,new TestProtector(root)})!;
  T Get<T>(string name)=>(T)type.GetField(name,Any)!.GetValue(form)!;
  void Set(string name,object? value)=>type.GetField(name,Any)!.SetValue(form,value);
 object? Call(string name,params object?[] values)=>type.GetMethod(name,Any)!.Invoke(form,values);
  Console.WriteLine("Screenshots: "+root);var clock=System.Diagnostics.Stopwatch.StartNew();
  double last=0;void Slow(string label){var now=clock.Elapsed.TotalSeconds;if(now-last>1)Console.WriteLine($"{now-last,6:F1}s until: {label}");last=now;}
  int checks=0;void Check(bool value,string label){Slow(label);if(!value)throw new Exception("FAIL: "+label);checks++;}
  IEnumerable<Control> All(Control c){yield return c;foreach(Control child in c.Controls)foreach(var d in All(child))yield return d;}
  // After a Windows dialog PrintWindow can return an older picture of the window, so these are drawn by the controls.
  void Draw(string name){using var b=new Bitmap(form.Width,form.Height);form.DrawToBitmap(b,new(Point.Empty,form.Size));b.Save(Path.Combine(root,name+".png"));}
  void PrintHandle(IntPtr window,Size size,string name){using var b=new Bitmap(size.Width,size.Height);using(var g=Graphics.FromImage(b)){var dc=g.GetHdc();PrintWindow(window,dc,2);g.ReleaseHdc(dc);}b.Save(Path.Combine(root,name+".png"));}
  void Print(Form f,string name){f.Refresh();PrintHandle(f.Handle,f.Size,name);}
  // Opens a modal window through its own path, moves it off screen, takes its picture and closes it.
  void Dialog(string name,Action open,Action<Form>? look=null)
  {
   int ticks=0;bool seen=false;using var timer=new System.Windows.Forms.Timer{Interval=15};
   timer.Tick+=(_,_)=>{var f=Application.OpenForms.Cast<Form>().LastOrDefault(x=>x!=form&&x.Visible);if(f==null)return;f.Location=new(-4000,-4000);if(++ticks<12)return;timer.Stop();seen=true;Print(f,name);try{look?.Invoke(f);}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
    foreach(var c in All(f).Where(c=>c.Visible&&c is Button or Label or CheckBox or TextBox or ListBox))if(c.Parent is {} p&&p is not ScrollableControl{AutoScroll:true}&&(c.Right>p.ClientSize.Width+2||c.Bottom>p.ClientSize.Height+2))Console.WriteLine($"CUT in {name}: {c.GetType().Name} {c.Text} {c.Bounds} in {p.ClientSize}");
    f.Close();};
   timer.Start();open();Check(seen,name+" opens");
  }
  void Shot(string name){Print(form,name);Console.WriteLine($"{clock.Elapsed.TotalSeconds,6:F1}s {name}  seen "+string.Join(" ",Get<PeerEngine>("engine").Peers.Select(p=>PeerEngine.Now-p.Seen)));}
  async Task Until(Func<bool> condition,string label){var end=DateTime.UtcNow.AddSeconds(20);while(!condition()){if(DateTime.UtcNow>end)throw new TimeoutException("FAIL: "+label);await Task.Delay(50);}Slow(label);checks++;}
  form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Location=new(-4000,-4000);form.Show(); // Off screen, but composed for real, unlike DrawToBitmap.
  EventHandler? run=null;run=async(_,_)=>{
   Application.Idle-=run;
   var others=new List<PeerEngine>();
   try{
    Shot("welcome-light");
    var engine=Get<PeerEngine>("engine");engine.Start("127.0.0.41",45992,45991);
    foreach(var (name,i) in new[]{("Sara",42),("أحمد خليل",43),("Meeting room PC",44)}){var dir=Path.Combine(root,"peer"+i);var other=new PeerEngine(dir,name,new TestProtector(dir));others.Add(other);Slow("identity of "+name);other.Start("127.0.0."+i,45992,45991);await engine.AddAddress("127.0.0."+i+":45992");await other.AddAddress("127.0.0.41:45992");Slow("pairing "+name);}
    foreach(var other in others.Take(2)){engine.Verify(other.Id,engine.PairingCode(other.Id));other.Verify(engine.Id,other.PairingCode(engine.Id));}
    var (sara,ahmad,room)=(others[0],others[1],others[2]);
    byte[] photo;using(var bitmap=new Bitmap(900,560)){using(var g=Graphics.FromImage(bitmap)){using var sky=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,900,560),Color.SkyBlue,Color.Orange,90);g.FillRectangle(sky,0,0,900,560);g.FillEllipse(Brushes.Gold,620,90,130,130);g.FillPolygon(Brushes.SeaGreen,new Point[]{new(0,560),new(260,240),new(520,560)});g.FillPolygon(Brushes.DarkGreen,new Point[]{new(320,560),new(620,300),new(900,560)});}using var png=new MemoryStream();bitmap.Save(png,System.Drawing.Imaging.ImageFormat.Png);photo=png.ToArray();}
    // Yesterday's history, then live messages today.
    var gate=typeof(PeerEngine).GetField("gate",Any)!.GetValue(engine)!;var store=(List<PeerEngine.Message>)typeof(PeerEngine).GetField("messages",Any)!.GetValue(engine)!;
    long old=new DateTimeOffset(DateTime.Today.AddDays(-1).AddHours(17)).ToUnixTimeMilliseconds();
    PeerEngine.Message Old(string from,string to,string text,int minute,string file="")=>new(Guid.NewGuid().ToString(),from,to,text,old+minute*60000L,"Seen","",file);
    var oldest=Old(sara.Id,engine.Id,"Can you send me the floor plan for the new office?",0);
    lock(gate)store.AddRange([oldest,Old(engine.Id,sara.Id,"Sure. I will share it tomorrow morning.",2),Old(sara.Id,engine.Id,"",9,"call-0-1-194000.lanlog"),Old(sara.Id,engine.Id,"",40,"call-0-0-0.lanlog")]);
    engine.Rename("Alex & Co");
    sara.Queue(engine.Id,"Good morning & welcome back!");await Until(()=>engine.Messages(sara.Id).Any(m=>m.Text.StartsWith("Good morning")),"first message");
    sara.Queue(engine.Id,"Here is the view from the site. The notes are at https://intranet.example/plans?id=7&v=2.");await Until(()=>engine.Messages(sara.Id).Any(m=>m.Text.Contains("https")),"second message");
    sara.QueueFile(engine.Id,"","site.png",photo);await Until(()=>engine.Messages(sara.Id).Any(m=>m.FileName=="site.png"&&engine.HasAttachment(m)),"image");
    sara.QueueFile(engine.Id,"","Floor plan - final version.pdf",photo);await Until(()=>engine.Messages(sara.Id).Any(m=>m.FileName.EndsWith(".pdf")),"document");
    ahmad.Queue(engine.Id,"صباح الخير، الاجتماع الساعة 10");await Until(()=>engine.Messages(ahmad.Id).Length==1,"Arabic message");
    Call("Render");Slow("render");Call("RestoreWindow",sara.Id);Slow("open");
    var feed=Get<FlowLayoutPanel>("feed");var composer=Get<TextBox>("composer");var contacts=Get<ListBox>("contacts");
    Check(Get<ListBox>("contacts").Items.Count==3,"three conversations");
    // Reply travels as text and is drawn as a quote.
    var notes=engine.Messages(sara.Id).First(m=>m.Text.Contains("https"));Call("StartReply",notes);composer.Text="Looks great, thank you";await (Task)Call("Send")!;
    await Until(()=>sara.Messages(engine.Id).Any(m=>m.Text.StartsWith("> Sara: Here is the view")&&m.Text.EndsWith("\nLooks great, thank you")),"reply format");
    composer.Text="وصلتني الصورة، شكراً";await (Task)Call("Send")!;
    var draft=sara.CreateVoiceDraft(engine.Id,false);using(var writer=sara.OpenVoiceDraftWriter(draft)){for(int i=0;i<200;i++)await writer.WriteFrame(new byte[640]);await writer.CloseAsync();}sara.FinalizeVoiceDraft(draft);await sara.SendVoiceDraft(draft);
    await Until(()=>engine.Messages(sara.Id).Any(m=>m.FileName.EndsWith(".lanvoice.wav")&&engine.HasAttachment(m)),"voice message");
    await Until(()=>engine.Messages(sara.Id).Where(m=>m.From==engine.Id&&m.Text.Length>0).All(m=>m.Status is "Delivered" or "Seen"),"replies delivered");
    Call("Render");
    var bubbles=feed.Controls.Cast<Control>().Where(c=>c.GetType().Name=="MessageBubble").ToArray();var mineCard=bubbles.First(c=>All(c).Any(x=>x.Text=="Looks great, thank you"));var theirs=bubbles.First(c=>All(c).Any(x=>x.Text.StartsWith("Good morning &")));
    Check(All(mineCard).Any(c=>c.GetType().Name=="QuoteLabel"&&c.Text.StartsWith("Sara: Here is")),"quote block shown");
    Check(mineCard.Right>feed.ClientSize.Width-60&&theirs.Left<40,"own messages sit right, others left");var voiceCard=bubbles[^1];Check(theirs.Width<320,"bubbles fit their content");
    Check(!feed.HorizontalScroll.Visible,"no sideways scrolling");
    var link=All(feed).OfType<LinkLabel>().Single();Check(link.Links.Count==1&&(string)link.Links[0].LinkData! =="https://intranet.example/plans?id=7&v=2","link excludes the final full stop and keeps &");
    Check(All(feed).First(c=>c.Text.StartsWith("وصلتني")).RightToLeft==RightToLeft.Yes,"Arabic text reads right to left");
    Check(feed.Controls.Cast<Control>().Count(c=>c.Text is "Today" or "Yesterday")==2,"one separator per day");
    feed.AutoScrollPosition=new(0,0);Shot("chat-light-top");Call("ScrollToEnd");Shot("chat-light");Check(voiceCard.Bottom<=feed.ClientSize.Height,$"last message fully visible: bottom {voiceCard.Bottom} of {feed.ClientSize.Height}, scroll {feed.AutoScrollPosition.Y}, content {feed.DisplayRectangle.Height}");
    // List: pin, mute, filter, preview.
    var item=contacts.Items[0]!;string Prop(object o,string p)=>o.GetType().GetProperty(p)!.GetValue(o)!.ToString()!;
    Check(contacts.Items.Cast<object>().Any(o=>Prop(o,"Detail")=="Voice message"),"list previews the last message, saw "+string.Join(" | ",contacts.Items.Cast<object>().Select(o=>Prop(o,"Detail"))));
    var prefs=type.GetField("preferences",Any)!.GetValue(form)!;prefs.GetType().GetMethod("TogglePin")!.Invoke(prefs,[room.Id]);prefs.GetType().GetMethod("ToggleMute")!.Invoke(prefs,[ahmad.Id]);Call("Render");
    Check(Prop(contacts.Items[0]!,"Id")==room.Id,"pinned conversation comes first");
    int notices=(int)type.GetProperty("NotificationCount")!.GetValue(form)!;ahmad.Queue(engine.Id,"muted text");await Until(()=>engine.Messages(ahmad.Id).Length==2,"muted arrival");await Task.Delay(200);
    Check((int)type.GetProperty("NotificationCount")!.GetValue(form)! ==notices&&engine.ConversationSummaries()[ahmad.Id].Unread==2,"muted conversation counts but does not notify");
    Get<TextBox>("contactFilter").Text="احمد";Check(contacts.Items.Count==1&&Prop(contacts.Items[0]!,"Id")==ahmad.Id,"filter ignores hamza");Get<TextBox>("contactFilter").Clear();Check(contacts.Items.Count==3,"filter clears");
    // Search and jump past the loaded page.
    long older=old-86400000L*3;lock(gate)store.InsertRange(0,Enumerable.Range(0,120).Select(i=>new PeerEngine.Message(Guid.NewGuid().ToString(),i%3==0?engine.Id:sara.Id,i%3==0?sara.Id:engine.Id,i==20?"The needle is here":"Earlier note "+i+(i%10==7?" with enough words to need more lines in a narrow window than in a wide one, so that its height changes":""),older+i*60000L,"Seen")));
    typeof(PeerEngine).GetMethod("InvalidateMessagePages",Any)!.Invoke(engine,null);
    Call("OpenSearch");Get<TextBox>("searchBox").Text="NEEDLE";await Until(()=>Get<Label>("searchCount").Text=="1 of 1","search finds the old message");
    var hit=All(feed).First(c=>c.Text=="The needle is here").Parent!;Check(hit.Top>=0&&hit.Bottom<=feed.ClientSize.Height,"search scrolls to the message");Check(Get<Control>("jumpLatest").Visible,"jump-to-latest is offered");Shot("search-light");
    Call("CloseSearch");Get<Button>("jumpLatest").PerformClick();Check((bool)type.GetProperty("AtEnd",Any)!.GetValue(form)!&&!Get<Control>("jumpLatest").Visible,"jump returns to the end");
    // A result found before many messages arrived: its stored position is out of date.
    var early=engine.Search(sara.Id,"Earlier note 5").Last();Check(early.Message.Text=="Earlier note 5"&&!All(feed).Any(c=>c.Text==early.Message.Text),"an older message is not loaded yet");
    Call("ShowMessage",early with{FromEnd=1});Check(All(feed).Any(c=>c.Text==early.Message.Text)&&Get<Label>("searchCount").Text!="Deleted","a result is found where it is now");Call("ScrollToEnd");
    var linkEnd=type.GetMethod("LinkEnd",BindingFlags.NonPublic|BindingFlags.Static)!;string Url(string text)=>text[..(int)linkEnd.Invoke(null,[text,0,text.Length])!];
    foreach(var (text,url) in new[]{("https://x.y/a_(b)","https://x.y/a_(b)"),("https://x.y/a).","https://x.y/a"),("https://x.y/a_b_","https://x.y/a_b_"),("https://x.y/a؟","https://x.y/a"),("https://x.y/a[1]]!","https://x.y/a[1]")})Check(Url(text)==url,"link ends right: "+text+", saw "+Url(text));
    // Dark theme: applies without a restart and keeps the draft and the position.
    composer.Text="unsent draft";var modes=type.Assembly.GetType("LanMessenger.ThemeMode")!;Slow("before theme");var themed=System.Diagnostics.Stopwatch.StartNew();Call("SetTheme",Enum.Parse(modes,"Dark"));Console.WriteLine($"theme switch with {feed.Controls.Count} rows: {themed.ElapsedMilliseconds} ms");Check(themed.ElapsedMilliseconds<4000,"theme switch stays quick");
    Check(composer.Text=="unsent draft"&&(bool)type.GetProperty("AtEnd",Any)!.GetValue(form)!,"theme switch keeps draft and position");
    var stale=All(form).Where(c=>c.Visible&&c is Label or TextBox or ListBox&&Contrast(c.ForeColor,c.BackColor)<4).ToArray();Check(stale.Length==0,"readable colours in the dark theme: "+string.Join(", ",stale.Select(c=>c.GetType().Name+" '"+c.Text+"'")));
    Shot("chat-dark");Check(File.ReadAllText(Path.Combine(root,"ui-preferences.txt")).Contains("theme\tDark"),"theme choice is saved");
    // Changing the width rebuilds the rows. The end stays the end, and a reader further up keeps the same message in view.
    var wide=form.Size;bool End()=>(bool)type.GetProperty("AtEnd",Any)!.GetValue(form)!;
    (string Text,int Top) First(){var row=feed.Controls.Cast<Control>().First(c=>c.GetType().Name=="MessageBubble"&&c.Bottom>0);return (All(row).OfType<Label>().First(l=>l.Text.StartsWith("Earlier note")||l.Text.StartsWith("The needle")).Text,row.Top);}
    foreach(var size in new[]{form.MinimumSize,wide,new Size(900,700),wide}){form.Size=size;await Task.Delay(150);Check(End()&&!Get<Control>("jumpLatest").Visible,$"at {size.Width} wide the end of the chat stays in view");}
    feed.AutoScrollPosition=new(0,feed.DisplayRectangle.Height/3);Call("UpdateJump");var reading=First();Check(!End()&&reading.Top<=0,"reading further up, at "+reading);
    foreach(var size in new[]{form.MinimumSize,wide,new Size(900,700),wide}){form.Size=size;await Task.Delay(150);Check(First()==reading&&!End(),$"at {size.Width} wide the same message stays on top, saw {First()} for {reading}");}
    for(int width=wide.Width;width>=form.MinimumSize.Width;width-=40)form.Width=width;form.Size=wide;await Task.Delay(150);Check(First()==reading,"nor does dragging the edge move it, saw "+First());
    lock(gate)store.Add(new(Guid.NewGuid().ToString(),sara.Id,engine.Id,"Arrives while reading",PeerEngine.Now,"Seen"));typeof(PeerEngine).GetMethod("InvalidateMessagePages",Any)!.Invoke(engine,null);Call("Render");Check(First()==reading,"a new message does not move a reader further up, saw "+First());
    Call("ScrollToEnd");Check(End(),"and the end can be reached again");
    // Paste an image, then discard it: the temporary file goes too.
    using(var picture=new Bitmap(300,200)){using(var g=Graphics.FromImage(picture))g.Clear(Color.Teal);Call("StagePastedImage",picture);}
    var pasted=Get<string>("pendingAttachmentPath");Check(File.Exists(pasted),"pasted image staged");Call("StartReply",notes);composer.Text="line one\r\nline two\r\nline three";Shot("composer-dark");
    Call("ClearPendingAttachment");Check(!File.Exists(pasted),"discarded paste is removed");Call("CancelReply");composer.Clear();
    // Two pictures pasted within one second: the second neither replaces nor removes the first while it is being sent.
    using(var picture=new Bitmap(30,20)){Call("StagePastedImage",picture);var earlier=Get<string>("pendingAttachmentPath");Set("pendingAttachmentPath",null);Call("StagePastedImage",picture);var next=Get<string>("pendingAttachmentPath");Check(next!=earlier&&File.Exists(earlier)&&File.Exists(next),"pictures pasted together keep their own files");
     Call("StagePastedImage",picture);Check(File.Exists(Get<string>("pendingAttachmentPath"))&&!File.Exists(next),"a replaced picture is removed, the new one stays");Call("ClearPendingAttachment");File.Delete(earlier);}
    // The attach buttons ask for a file or a folder, open the real Windows dialog, and show a card before Send.
    var toSend=Path.Combine(root,"to send");var plans=Path.Combine(toSend,"Plans");Directory.CreateDirectory(plans);var report=Path.Combine(toSend,"Quarterly report.pdf");var view=Path.Combine(toSend,"صورة الموقع.png");
    File.WriteAllBytes(report,new byte[2_400_000]);File.WriteAllBytes(view,photo);File.WriteAllText(Path.Combine(plans,"notes.txt"),"notes");
    var attachMenu=Get<ContextMenuStrip>("attachMenu");var draftBox=Get<Control>("attachmentDraft");
    void Choose(string button,int item,string path,string title)
    {
     Get<Button>(button).PerformClick();Check(attachMenu.Visible&&attachMenu.Items[0].Text=="File…"&&attachMenu.Items[1].Text=="Folder…",button+" offers a file or a folder");using(var shown=new Bitmap(attachMenu.Width,attachMenu.Height)){attachMenu.DrawToBitmap(shown,new(Point.Empty,attachMenu.Size));shown.Save(Path.Combine(root,"attach-menu.png"));}
     string seen="";using var timer=new System.Windows.Forms.Timer{Interval=100};int ticks=0;
     timer.Tick+=(_,_)=>{
      var dialog=NativeDialog();if(dialog==0)return;if(++ticks==1){SetWindowPos(dialog,0,-4000,-4000,0,0,0x15);return;}if(ticks<12)return;
      if(seen==""){var words=new System.Text.StringBuilder(300);GetWindowText(dialog,words,300);seen=words.ToString();GetWindowRect(dialog,out var r);PrintHandle(dialog,new Size(r.Right-r.Left,r.Bottom-r.Top),"windows-dialog-"+(item==0?"file":"folder"));}
      if(ticks>60){SendMessage(dialog,0x0010,0,0);return;}if(ticks%10!=2)return;
      var box=GetDlgItem(dialog,1148);if(box==0)box=GetDlgItem(dialog,1152);while(FindWindowEx(box,0,null,null) is var inner&&inner!=0)box=inner;
      SendMessage(box,0x000C,0,path);PostMessage(GetDlgItem(dialog,1),0x00F5,0,0);};
     timer.Start();attachMenu.Items[item].PerformClick();timer.Stop();Check(seen==title,"the Windows dialog says what it is for, saw "+seen);
    }
    string CardText()=>string.Join("\n",All(draftBox).OfType<Label>().Select(l=>l.Text));
    void CardFits(string label){var card=draftBox.Controls.Cast<Control>().Single();Check(!((ScrollableControl)draftBox).HorizontalScroll.Visible&&!((ScrollableControl)draftBox).VerticalScroll.Visible&&card.Bottom<=draftBox.ClientSize.Height&&All(card).All(c=>c==card||c.Right<=c.Parent!.ClientSize.Width&&c.Bottom<=c.Parent.ClientSize.Height),label+" fits its row: "+card.Bounds+" in "+draftBox.ClientSize);
     var dim=All(card).OfType<Label>().Where(l=>Contrast(l.ForeColor,l.BackColor)<4).ToArray();Check(dim.Length==0,label+" is readable: "+string.Join(", ",dim.Select(l=>l.Text)));}
    Choose("attach",0,report,"Choose a file to send (encrypted, up to 1 GB)");await Until(()=>Get<string>("pendingAttachmentPath")==report,"a file chosen in the Windows dialog is staged");
    Check(CardText()=="Quarterly report.pdf\nPDF  ·  2.3 MB\nEncrypted · add a caption or press Send"&&!Get<bool>("pendingFast"),"the card names the file, its kind, size and encryption, saw "+CardText());Check(composer.PlaceholderText=="Add a caption…","the message box asks for a caption");CardFits("file card");Draw("attach-file-dark");
    Choose("fastTransfer",0,view,"Choose a file to send (fast, unencrypted, up to 1 TB)");await Until(()=>Get<string>("pendingAttachmentPath")==view,"another choice replaces the file");
    Check(Get<bool>("pendingFast")&&CardText().Contains("unencrypted")&&All(draftBox).OfType<PictureBox>().Count()==1,"a fast picture shows itself and the warning");CardFits("picture card");Draw("attach-picture-dark");
    Choose("attach",1,plans,"Choose a folder to send as a ZIP (encrypted, up to 1 GB)");await Until(()=>Get<object>("pendingFolderArchive")!=null,"a folder chosen in the Windows dialog is prepared");
    Check(CardText().StartsWith("Plans.zip\nFolder ZIP")&&!Get<bool>("pendingFast"),"the card says a folder goes as a ZIP, saw "+CardText());CardFits("folder card");Call("SetTheme",Enum.Parse(modes,"Light"));CardFits("light folder card");Draw("attach-folder-light");
    var full=form.Size;form.Size=form.MinimumSize;await Task.Delay(100);CardFits("card in the smallest window");form.Size=full;
    await (Task)Call("StageAttachment",view,false)!;CardFits("light picture card");Draw("attach-picture-light");Call("SetTheme",Enum.Parse(modes,"Dark"));
    All(draftBox).OfType<Button>().Single(b=>b.AccessibleName=="Remove").PerformClick();Check(!draftBox.Visible&&Get<string?>("pendingAttachmentPath")==null&&composer.PlaceholderText=="Write a message…"&&File.Exists(view),"Remove clears the card and leaves the file alone");
    // A voice message or a file can answer a quote, with or without words.
    async Task<string> Record(){var id=engine.CreateVoiceDraft(sara.Id,false);using(var writer=engine.OpenVoiceDraftWriter(id)){for(int i=0;i<40;i++)await writer.WriteFrame(new byte[640]);await writer.CloseAsync();}engine.FinalizeVoiceDraft(id);return id;}
    var spoken=await Record();Call("StartReply",notes);composer.Text="listen";Call("SendVoiceDraftClicked",spoken);await Until(()=>sara.Messages(engine.Id).Any(m=>m.FileName.EndsWith(".lanvoice.wav")&&m.Text.StartsWith("> Sara: Here is the view")&&m.Text.EndsWith("\nlisten")),"a voice reply takes its quote");
    await Until(()=>Get<string>("replyQuote")==""&&composer.Text=="","and clears the quote and the words");
    spoken=await Record();Call("StartReply",notes);Call("SendVoiceDraftClicked",spoken);await Until(()=>sara.Messages(engine.Id).Any(m=>m.FileName.EndsWith(".lanvoice.wav")&&m.Text.StartsWith("> Sara: Here is the view")&&!m.Text.Contains('\n')),"also without words");await Until(()=>Get<string>("replyQuote")=="","and clears that quote");
    using(var picture=new Bitmap(60,40))Call("StagePastedImage",picture);Call("StartReply",notes);await (Task)Call("Send")!;await Until(()=>sara.Messages(engine.Id).Any(m=>m.FileName.EndsWith(".png")&&m.From==engine.Id&&m.Text.StartsWith("> Sara: Here is the view")),"a picture without words keeps its quote");
    Call("Render");Check(Get<string>("replyQuote")==""&&!All(feed).Any(c=>c.Text.StartsWith("> Sara")),"quotes of files are drawn as quotes");Shot("file-replies-dark");
    // Delete for me, through the window's own path.
    int count=engine.Messages(sara.Id).Length;Call("DeleteMessageNow",engine.Messages(sara.Id).First(m=>m.Text.StartsWith("Good morning")));
    Check(engine.Messages(sara.Id).Length==count-1&&!All(feed).Any(c=>c.Text.StartsWith("Good morning")),"deleted message leaves the window");
    // Group: names, member line and per-run grouping. Built from local rows; no second handshake needed.
    var groupId=engine.CreateGroup("Site team",[sara.Id,ahmad.Id]);long now=PeerEngine.Now;
    lock(gate)store.AddRange([new(Guid.NewGuid().ToString(),sara.Id,engine.Id,"The delivery arrives at noon.",now,"Seen",groupId),new(Guid.NewGuid().ToString(),sara.Id,engine.Id,"I will be at the gate.",now+1000,"Seen",groupId),new(Guid.NewGuid().ToString(),ahmad.Id,engine.Id,"تمام، بكون هناك",now+2000,"Seen",groupId),new(Guid.NewGuid().ToString(),engine.Id,sara.Id,"Thanks both",now+3000,"Queued",groupId)]);
    typeof(PeerEngine).GetMethod("InvalidateMessagePages",Any)!.Invoke(engine,null);Call("OpenConversation",groupId);
    Check(All(feed).Count(c=>c.Text=="Sara"&&c.Visible)==1,"a run shows the sender once");Shot("group-dark");
    form.Size=form.MinimumSize;Call("Render");await Task.Delay(100);Check(!feed.HorizontalScroll.Visible,"minimum size fits: client "+feed.ClientSize+" display "+feed.DisplayRectangle+" "+string.Join(" ",feed.Controls.Cast<Control>().Select(c=>c.GetType().Name+c.Bounds)));Shot("group-dark-compact");
    Call("SetTheme",Enum.Parse(modes,"Light"));Call("OpenConversation",room.Id);Check(Prop(contacts.SelectedItem!,"Id")==room.Id,"list highlights the open conversation");Shot("unverified-light-compact");
    Check(!Get<Button>("send").Enabled&&Get<Button>("verify").Visible&&composer.Enabled,"unverified contact offers verification and blocks sending");
    // Queued messages: listed with who they wait for, and taken back into the message box.
    engine.Queue(room.Id,"> Meeting room PC: Is the projector on?\nPlease switch it off after the meeting");engine.QueueFile(room.Id,"","Agenda.pdf",[1,2,3]);var toTeam=Guid.NewGuid().ToString();
    lock(gate)store.AddRange([new(toTeam,engine.Id,sara.Id,"الاجتماع تأجل إلى الغد",now+4000,"Delivered",groupId),new(toTeam,engine.Id,room.Id,"الاجتماع تأجل إلى الغد",now+4000,"Queued",groupId)]);typeof(PeerEngine).GetMethod("InvalidateMessagePages",Any)!.Invoke(engine,null);Call("Render");
    Check(Get<Label>("status").Text.EndsWith($"{engine.WaitingCount} queued")&&Get<Label>("status").Cursor==Cursors.Hand&&engine.WaitingCount>=3,"the footer counts queued messages and can be clicked, saw "+Get<Label>("status").Text);
    foreach(var theme in new[]{"Light","Dark"}){
     Call("SetTheme",Enum.Parse(modes,theme));Call("OpenConversation",groupId);var end="-"+theme.ToLowerInvariant();
     Dialog("dialog-members"+end,()=>Call("ShowMembers"));Dialog("dialog-new-group"+end,()=>Call("CreateGroup"));Dialog("dialog-about"+end,()=>Call("ShowAbout"));Dialog("dialog-permissions"+end,()=>Call("ShowPermissionsMenu"));Dialog("dialog-masters"+end,()=>Call("ShowPermissionDevices",true));
     Dialog("dialog-add"+end,()=>Call("AddAddress"));Dialog("dialog-name"+end,()=>Call("ChangeName"));Dialog("dialog-clear"+end,()=>Call("ClearChat"));Dialog("dialog-queued"+end,()=>Call("ShowWaiting"));Dialog("dialog-forward"+end,()=>Call("ForwardMessage",engine.Messages(sara.Id).First(m=>m.Text.Contains("https"))));
     Call("OpenConversation",room.Id);Dialog("dialog-verify"+end,()=>Call("VerifyDevice"));
    }
    Call("OpenConversation",sara.Id);var projector=engine.WaitingMessages().First(w=>w.Message.Text.Contains("switch it off"));
    Check(projector.Conversation==room.Id&&projector.Detail=="Meeting room PC: not verified","a queued message names its recipient, saw "+projector.Detail);
    Check((bool)Call("TakeBackNow",projector,form)!&&Prop(contacts.SelectedItem!,"Id")==room.Id&&composer.Text=="Please switch it off after the meeting"&&Get<string>("replyQuote")=="> Meeting room PC: Is the projector on?"&&engine.Waiting(projector.Message.Id)==null&&!All(feed).Any(c=>c.Text.StartsWith("Please switch")),"taking back returns the words and the quote to that chat");
    engine.Queue(room.Id,"second line");var second=engine.WaitingMessages().First(w=>w.Message.Text=="second line");string? Blocked()=>(string?)Call("TakeBackProblem",second);
  Check(Blocked()?.Contains("unsent reply")==true,"an unsent reply is not mixed with a message taken back");Call("CancelReply");Set("sendBusy",true);Check(Blocked()?.Contains("still being prepared")==true,"nothing is taken back while a send is being prepared");Set("sendBusy",false);
  Set("pendingAttachmentPath","x");Check(Blocked()?.Contains("unsent file")==true,"an unsent file does not get these words as its caption");Set("pendingAttachmentPath",null);Check(Blocked()==null,"and an empty message box is free");
  composer.Text="started";Call("TakeBackNow",engine.WaitingMessages().First(w=>w.Message.Text=="second line"),form);Check(composer.Text=="started\r\nsecond line","text already started is kept");composer.Clear();
    Check((bool)Call("CancelWaitingNow",engine.WaitingMessages().Select(w=>w.Message.Id).ToArray(),form)!&&engine.WaitingCount==0&&!Get<Label>("status").Text.Contains("queued"),"deleting all empties the queue");Dialog("dialog-queued-empty",()=>Call("ShowWaiting"));
    // Two contacts with one name are told apart when forwarding.
    var known=(Dictionary<string,PeerEngine.Peer>)typeof(PeerEngine).GetField("peers",Any)!.GetValue(engine)!;var twin=Guid.NewGuid().ToString();lock(gate)known[twin]=known[sara.Id] with{Id=twin};
    Dialog("dialog-forward-same-name",()=>Call("ForwardMessage",notes),f=>{var names=All(f).OfType<ListBox>().Single().Items.Cast<object>().Select(o=>Prop(o,"Name")).ToArray();Check(names.Contains("Sara · "+sara.Id[..8])&&names.Contains("Sara · "+twin[..8]),"same names carry their ID, saw "+string.Join(" | ",names));});lock(gate)known.Remove(twin);
    // Deleting the only conversation on show leaves an empty list, not the deleted row.
    ahmad.GoOffline();Get<TextBox>("contactFilter").Text="احمد";Check(contacts.Items.Count==1,"one conversation on show");engine.DeleteConversation(ahmad.Id);Call("ForgetView",ahmad.Id);Call("Render");Check(contacts.Items.Count==0,"a deleted conversation leaves the list, saw "+contacts.Items.Count);Get<TextBox>("contactFilter").Clear();
    form.Size=new(1120,780);Call("OpenConversation",(object?)null);Shot("welcome-light-again");
    Console.WriteLine($"PASS: window gallery, {checks} checks");
   }catch(Exception e){Console.Error.WriteLine(e is TargetInvocationException t?t.InnerException:e);try{Shot("failure");}catch{}Environment.ExitCode=1;}
   finally{foreach(var o in others)o.Dispose();type.GetField("exiting",Any)!.SetValue(form,true);form.Close();Application.ExitThread();}
  };
  Application.Idle+=run;Application.Run();
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr window,IntPtr dc,uint flags);
 // The Windows file and folder dialogs are not forms, so they are found and answered by window handle.
 static IntPtr NativeDialog(){IntPtr found=0;EnumThreadWindows(GetCurrentThreadId(),(w,_)=>{var name=new System.Text.StringBuilder(32);GetClassName(w,name,32);if(!IsWindowVisible(w)||name.ToString()!="#32770")return true;found=w;return false;},0);return found;}
 delegate bool WindowSeen(IntPtr window,nint data);
 struct Edges{public int Left,Top,Right,Bottom;}
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread,WindowSeen seen,nint data);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out Edges edges);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr window,int id);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string? type,string? title);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int GetClassName(IntPtr window,System.Text.StringBuilder name,int size);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int GetWindowText(IntPtr window,System.Text.StringBuilder text,int size);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr window,int message,nint first,string second);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr window,int message,nint first,nint second);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr window,int message,nint first,nint second);
 static double Contrast(Color a,Color b)
 {
  static double L(Color c){static double F(int v){double s=v/255.0;return s<=0.03928?s/12.92:Math.Pow((s+0.055)/1.055,2.4);}return 0.2126*F(c.R)+0.7152*F(c.G)+0.0722*F(c.B);}
  double x=L(a),y=L(b);return (Math.Max(x,y)+0.05)/(Math.Min(x,y)+0.05);
 }
}
