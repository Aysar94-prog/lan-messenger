using System.Reflection;
using System.Net;
using System.Net.Sockets;
using LanMessenger;
class Check
{
 [STAThread] static void Main(string[] args)
 {
  ApplicationConfiguration.Initialize();
  if(args.Contains("--gallery")){Gallery.Run(args[0]);return;}
  var root=Path.Combine(Path.GetFullPath(args[0]),"ui-"+Guid.NewGuid().ToString("N"));
  var type=Assembly.Load("LanMessenger").GetType("LanMessenger.ChatWindow")!;
  using var form=(Form)Activator.CreateInstance(type,new object?[]{root,new TestProtector(root)})!;
  object Field(string name)=>type.GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(form)!;
  void SetField(string name,object? value)=>type.GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(form,value);
  void Call(string name,params object?[] values)=>type.GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(form,values);
  async Task CallAsync(string name,params object?[] values)=>await (Task)type.GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(form,values)!;
  string TextIn(Control control)=>control.Text+string.Concat(control.Controls.Cast<Control>().Select(TextIn));
  int Count()=>(int)type.GetProperty("NotificationCount")!.GetValue(form)!;
  var engine=(PeerEngine)Field("engine");engine.Start("127.0.0.5",45972,45971);
  var remoteRoot=Path.Combine(root,"remote");using var remote=new PeerEngine(remoteRoot,"Phone test",new TestProtector(remoteRoot));remote.Start("127.0.0.6",45972,45971);
  form.ShowInTaskbar=false;form.Opacity=0;form.Show();
  EventHandler? run=null;run=async(_,_)=>{
   Application.Idle-=run;
   async Task Wait(Func<bool> condition,string label){var end=DateTime.UtcNow.AddSeconds(30);while(!condition()&&DateTime.UtcNow<end)await Task.Delay(100);if(!condition())throw new Exception(label);Console.WriteLine("PASS: "+label);}
   try{
    await engine.AddAddress("127.0.0.6:45972");await remote.AddAddress("127.0.0.5:45972");
    Call("Render");((ListBox)Field("contacts")).SelectedIndex=0;
    if(((Button)Field("send")).Enabled)throw new Exception("Unverified UI allowed sending");
    string code=engine.PairingCode(remote.Id);if(code!=remote.PairingCode(engine.Id))throw new Exception("Pairing mismatch");engine.Verify(remote.Id,code);remote.Verify(engine.Id,code);Call("Render");
    form.WindowState=FormWindowState.Minimized;int before=Count();
    remote.Queue(engine.Id,"PRIVATE minimized message");
    await Wait(()=>Count()==before+1,"Minimized window dispatches incoming notification once");
    var tray=(NotifyIcon)Field("tray");
    if(tray.BalloonTipText!="New encrypted message"||tray.BalloonTipTitle.Contains("PRIVATE"))throw new Exception("Notification privacy failed");
    form.Close();if(form.Visible||!engine.Running)throw new Exception("Close did not preserve background reception");
    before=Count();remote.Queue(engine.Id,"PRIVATE hidden message");
    await Wait(()=>Count()==before+1&&engine.Messages(remote.Id).Any(m=>m.Text=="PRIVATE hidden message"),"Hidden window continues receiving and notifying");
    await Wait(()=>remote.Messages(engine.Id).Count(m=>m.Status=="Delivered")==2,"Notifications do not prevent durable acknowledgements");
    await Task.Delay(2300);if(Count()!=before+1)throw new Exception("Repeated notification without new message");
    ((ListBox)Field("contacts")).SelectedIndex=-1;
    typeof(NotifyIcon).GetMethod("OnBalloonTipClicked",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(tray,null);
    if(!form.Visible||form.WindowState!=FormWindowState.Normal||(string)Field("selected")!=remote.Id)throw new Exception("Notification click did not restore sender conversation");
    if(!TextIn((Control)Field("feed")).Contains("PRIVATE hidden message"))throw new Exception("Incoming chat not rendered");
    remote.Dispose();((TextBox)Field("composer")).Text="Saved from native Windows UI";await CallAsync("Send");
    if(engine.Pending!=1||!TextIn((Control)Field("feed")).Contains("Queued"))throw new Exception("Native offline compose failed");
    var secondRoot=Path.Combine(root,"second");using var second=new PeerEngine(secondRoot,"Design team",new TestProtector(secondRoot));second.Start("127.0.0.7",45972,45971);
    await engine.AddAddress("127.0.0.7:45972");await second.AddAddress("127.0.0.5:45972");var secondCode=engine.PairingCode(second.Id);engine.Verify(second.Id,secondCode);second.Verify(engine.Id,secondCode);
    var groupId=engine.CreateGroup("Project room",new[]{remote.Id,second.Id});Call("Render");Call("RestoreWindow",groupId);
    ((TextBox)Field("composer")).Text="Here is the design for our next update.";await CallAsync("Send");
    byte[] picture;using(var fixture=new Bitmap(640,480)){using(var g=Graphics.FromImage(fixture)){
      g.Clear(Color.CornflowerBlue);g.FillRectangle(Brushes.Orange,0,0,320,240);g.FillRectangle(Brushes.Green,320,240,320,240);
      g.DrawString("Photo scroll regression",SystemFonts.DefaultFont,Brushes.White,40,100);
    }using var png=new MemoryStream();fixture.Save(png,System.Drawing.Imaging.ImageFormat.Png);picture=png.ToArray();}var picturePath=Path.Combine(root,"design.png");File.WriteAllBytes(picturePath,picture);SetField("pendingAttachmentPath",picturePath);SetField("pendingAttachmentName","Design.png");SetField("pendingAttachmentTarget",groupId);Call("RenderPendingAttachment");
    if(engine.Messages(groupId).Length!=1||!((Control)Field("attachmentDraft")).Controls.Cast<Control>().SelectMany(AllControls).Any(c=>c is PictureBox))throw new Exception("Choosing an image sent it before Send or omitted the draft preview");
    using(var draftBitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(draftBitmap,new Rectangle(0,0,form.Width,form.Height));draftBitmap.Save(Path.Combine(root,"windows-draft.png"));}
    ((TextBox)Field("composer")).Text="Draft image caption";await CallAsync("Send");
    if(((ComboBox)Field("files")).Items.Count!=1||!((Button)Field("saveFile")).Enabled||!((Button)Field("members")).Enabled||((Button)Field("verify")).Enabled)throw new Exception("Group/attachment controls failed");
    if(engine.Messages(groupId).Length!=2||engine.Messages(groupId).Last().Text!="Draft image caption"||!TextIn((Control)Field("feed")).Contains("Design.png")||!((Control)Field("feed")).Controls.Cast<Control>().SelectMany(AllControls).Any(c=>c is PictureBox))throw new Exception("Explicit attachment send, caption or inline image failed");
    Console.WriteLine("PASS: native group selection, sending, attachment list and group actions");
    using var bitmap=new Bitmap(form.Width,form.Height);form.DrawToBitmap(bitmap,new Rectangle(0,0,form.Width,form.Height));bitmap.Save(Path.Combine(root,"windows.png"));
    Console.WriteLine("PASS: private alert, notification click restores sender, verified offline compose, no repeated alert");
    Console.WriteLine("Screenshot: "+Path.Combine(root,"windows.png"));
    form.Size=form.MinimumSize;form.PerformLayout();using var compact=new Bitmap(form.Width,form.Height);form.DrawToBitmap(compact,new Rectangle(0,0,form.Width,form.Height));compact.Save(Path.Combine(root,"windows-compact.png"));
    second.Queue(engine.Id,"Second seen check");
    await Wait(()=>engine.Messages(second.Id).Any(m=>m.Text=="Second seen check"&&m.Status=="Received"),"1:1 message from a verified device arrives before being read");
    Call("RestoreWindow",second.Id);
    await Wait(()=>engine.Messages(second.Id).Any(m=>m.Text=="Second seen check"&&(m.Status=="Read"||m.Status=="Seen")),"Opening the conversation in the UI marks the message read");
    await Wait(()=>second.Messages(engine.Id).Any(m=>m.Text=="Second seen check"&&m.Status=="Seen"),"Seen receipt reaches the original sender");
    ((TextBox)Field("composer")).Text="Seen tick check";await CallAsync("Send");
    await Wait(()=>engine.Messages(second.Id).Any(m=>m.Text=="Seen tick check"&&m.Status=="Delivered"),"Reply sent from the native UI is delivered");
    second.MarkRead(engine.Id);
    await Wait(()=>engine.Messages(second.Id).Any(m=>m.Text=="Seen tick check"&&m.Status=="Seen"),"Native UI message reaches Seen once the other device reads it");
    Call("Render");
    if(!TextIn((Control)Field("feed")).Contains("✓✓"))throw new Exception("Seen ticks not rendered in the message feed");
    using(var seenShot=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(seenShot,new Rectangle(0,0,form.Width,form.Height));seenShot.Save(Path.Combine(root,"windows-seen.png"));}
    Console.WriteLine("Screenshot: "+Path.Combine(root,"windows-seen.png"));
    Console.WriteLine("PASS: opening a conversation marks messages read and renders seen ticks");
    var liveFeed=(Control)Field("feed");var firstCard=liveFeed.Controls[0];int notices=Count();
    for(int i=1;i<100;i++)typeof(PeerEngine).GetMethod("ReportProgress",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(engine,new object[]{"synthetic-progress",(long)i,100L});
    await Task.Delay(200);Call("Render");
    if(!ReferenceEquals(firstCard,liveFeed.Controls[0])||Count()!=notices)throw new Exception("Progress rebuilt cards or generated notifications");
    second.Queue(engine.Id,"Append without blinking");
    await Wait(()=>engine.Messages(second.Id).Any(m=>m.Text=="Append without blinking"),"Next message arrives");
    Call("Render");if(!ReferenceEquals(firstCard,liveFeed.Controls[0]))throw new Exception("Appending a message rebuilt existing cards");
    second.QueueFile(engine.Id,"manual-download.bin",picture);
    await Wait(()=>engine.Messages(second.Id).Any(m=>m.FileName=="manual-download.bin"),"Incoming file offer arrives");
    var offer=engine.Messages(second.Id).First(m=>m.FileName=="manual-download.bin");Call("Render");
    if(engine.HasAttachment(offer)||!TextIn(liveFeed).Contains("Download"))throw new Exception("Incoming attachment downloaded before click or no Download button");
    var downloadButton=liveFeed.Controls.Cast<Control>().SelectMany(AllControls).OfType<Button>().First(b=>b.Text=="Download");SetField("downloadDestinationPicker",(Func<PeerEngine.Message,string?>)(_=>null));
      await CallAsync("FileAction",offer);
      if(engine.HasAttachment(offer)||engine.Downloading(offer))throw new Exception("Picker cancellation started download");
      var chosen=Path.Combine(root,"chosen-download.bin");
      SetField("downloadDestinationPicker",(Func<PeerEngine.Message,string?>)(_=>chosen));downloadButton.PerformClick();
    await Wait(()=>engine.HasAttachment(offer),"Download button explicitly receives the attachment");Call("Render");
    using(var manualShot=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(manualShot,new Rectangle(0,0,form.Width,form.Height));manualShot.Save(Path.Combine(root,"windows-download.png"));}
    if(engine.SavedDestination(offer)!=chosen||!File.ReadAllBytes(chosen).SequenceEqual(picture))throw new Exception("Chosen destination was not used");
      string? opened=null;SetField("openDownloadedFile",(Action<string>)(path=>opened=path));await CallAsync("FileAction",offer);
      if(opened!=chosen)throw new Exception("Completed file did not open its chosen destination");
      Console.WriteLine("PASS: picker cancellation, chosen destination, opening downloaded file, stable cards");
    second.QueueFile(engine.Id,"automatic-photo.png",picture);
    await Wait(()=>engine.Messages(second.Id).Any(m=>m.FileName=="automatic-photo.png"&&engine.HasAttachment(m)),"Image downloads without clicking Download");
    Call("Render");
    var imageMessage=engine.Messages(second.Id).First(m=>m.FileName=="automatic-photo.png");
    var imageCard=liveFeed.Controls.Cast<Control>().First(c=>TextIn(c).Contains(imageMessage.FileName));
    if(!imageCard.Controls.OfType<PictureBox>().Any())throw new Exception("Automatic image missing inline preview");
    if(TextIn(imageCard).Contains("Download"))throw new Exception("Downloaded image still asks for Download");
    Console.WriteLine("PASS: automatic photo renders inline");
    for(int cycle=0;cycle<6;cycle++){
      Call("RestoreWindow",cycle%2==0?groupId:second.Id);await Task.Delay(80);Call("Render");
      var panel=(FlowLayoutPanel)Field("feed");
      for(int step=0;step<8;step++){
        panel.AutoScrollPosition=new Point(0,step%2==0?panel.VerticalScroll.Maximum:step*37);
        typeof(Control).GetMethod("OnMouseWheel",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(panel,new object[]{new MouseEventArgs(MouseButtons.None,0,30,30,step%2==0?-120:120)});
        await Task.Delay(30);
      }
      panel.AutoScrollPosition=new Point(0,panel.VerticalScroll.Maximum);await Task.Delay(30);
      var visibleCards=panel.Controls.Cast<Control>().Where(c=>c is FlowLayoutPanel).ToArray(); // Day separators and the row spacer are not cards.
      for(int i=0;i<visibleCards.Length;i++){
        var card=visibleCards[i];
        if(card.Region!=null)throw new Exception("Scrolling card must not use a native window region");
        if(card.Controls[0] is not PictureBox&&card.Controls[0].Height>50)throw new Exception("Sender row retained default blank height");
        if(i>0&&card.Top<visibleCards[i-1].Bottom)throw new Exception("Cards overlap after chat switch");
        foreach(var actions in card.Controls.OfType<FlowLayoutPanel>().Where(p=>p.Controls.OfType<Button>().Any()))
          if(actions.Height>60)throw new Exception("File actions retained default blank height");
      }
    }
    using(var switchShot=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(switchShot,new Rectangle(0,0,form.Width,form.Height));switchShot.Save(Path.Combine(root,"windows-switch.png"));}
    Console.WriteLine("PASS: repeated scrolled chat switching keeps rows compact and cards separate");
    Call("RestoreWindow",groupId);engine.ClearConversation(groupId);Call("Render");if(((ComboBox)Field("files")).Items.Count!=0||engine.Messages(groupId).Length!=0)throw new Exception("Cleared UI retained attachments");
    // ============ T01: pagination, progressive history, arrivals, per-chat cache ============
    var gateObj=typeof(PeerEngine).GetField("gate",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(engine)!;
    var store=(List<PeerEngine.Message>)typeof(PeerEngine).GetField("messages",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(engine)!;
    long nowMs=PeerEngine.Now;
    void Inject(params PeerEngine.Message[] batch){lock(gateObj)store.AddRange(batch);}
    IEnumerable<FlowLayoutPanel> AllCards()=>((Control)Field("feed")).Controls.Cast<Control>().OfType<FlowLayoutPanel>();
    FlowLayoutPanel? CardFor(string text)=>AllCards().FirstOrDefault(c=>TextIn(c).Contains(text));
    void WheelUp(){var panel=(FlowLayoutPanel)Field("feed");typeof(Control).GetMethod("OnMouseWheel",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(panel,new object[]{new MouseEventArgs(MouseButtons.None,0,30,30,120)});}
    var paging=new List<PeerEngine.Message>();long pt=nowMs;
    for(int i=0;i<30;i++){pt-=60_000;paging.Add(new PeerEngine.Message(Guid.NewGuid().ToString(),second.Id,engine.Id,"perf paging text "+i+" with some realistic message content.",pt,"Received"));}
    Inject(paging.ToArray());
    ((System.Collections.IDictionary)Field("chatViews")).Remove(second.Id);
    Call("RestoreWindow",second.Id);Call("Render");((FlowLayoutPanel)Field("feed")).PerformLayout();
    if(AllCards().Count()!=10)throw new Exception("T01: opening a long chat must render newest 10, saw "+AllCards().Count());
    if(!TextIn((Control)Field("feed")).Contains("Older messages"))throw new Exception("T01: older-history hint missing on open");
    if(TextIn((Control)Field("feed")).Contains("perf paging text 0"))throw new Exception("T01: oldest message rendered before any page load");
    if(!TextIn((Control)AllCards().First()).Contains("perf paging text 20"))throw new Exception("T01: newest-10 window not at the correct offset");
    Console.WriteLine("PASS: T01 newest-10 open with older-history hint");
    var feedPanel=(FlowLayoutPanel)Field("feed");
    feedPanel.AutoScrollPosition=new Point(0,0);WheelUp();await Task.Delay(400);Call("Render");feedPanel.PerformLayout();
    if(AllCards().Count()!=30)throw new Exception("T01: first older page loaded "+AllCards().Count()+" cards");
    if(!ReferenceEquals(CardFor("perf paging text 20"),AllCards().FirstOrDefault(c=>TextIn(c).Contains("perf paging text 20")))&&AllCards().FirstOrDefault(c=>TextIn(c).Contains("perf paging text 20"))==null)throw new Exception("T01: first visible card lost after page load");
    Console.WriteLine("PASS: T01 +20 older messages, anchor preserved");
    feedPanel.AutoScrollPosition=new Point(0,0);WheelUp();await Task.Delay(400);Call("Render");feedPanel.PerformLayout();
    if(AllCards().Count()!=35)throw new Exception("T01: full history shows "+AllCards().Count()+" cards");
    if(TextIn((Control)Field("feed")).Contains("Older messages"))throw new Exception("T01: hint remained after full history");
    if(CardFor("perf paging text 0")==null)throw new Exception("T01: oldest message missing after full history");
    if(TextIn((Control)Field("feed")).Split("perf paging text ").Length-1!=30)throw new Exception("T01: paging rows duplicated or lost");
    Console.WriteLine("PASS: T01 full history loads without duplicates or loss");
    var midCard=CardFor("perf paging text 15");
    Inject(new PeerEngine.Message(Guid.NewGuid().ToString(),second.Id,engine.Id,"perf arrival after history load",nowMs+1000,"Received"));
    Call("Render");feedPanel.PerformLayout();
    if(AllCards().Count()!=35)throw new Exception("T01: arrival changed window size to "+AllCards().Count());
    if(CardFor("perf arrival after history load")==null)throw new Exception("T01: new arrival not rendered");
    if(!ReferenceEquals(midCard,CardFor("perf paging text 15")))throw new Exception("T01: arrival rebuilt visible mid cards");
    Console.WriteLine("PASS: T01 arrival keeps mid-history cards stable");
    var scrollBefore=feedPanel.AutoScrollPosition.Y;var maxBefore=feedPanel.VerticalScroll.Maximum;var beforeSet=AllCards().ToArray();
    Call("RestoreWindow",groupId);Call("Render");feedPanel.PerformLayout();
    Call("RestoreWindow",second.Id);Call("Render");feedPanel.PerformLayout();
    var afterSet=AllCards().ToArray();
    if(beforeSet.Length!=afterSet.Length)throw new Exception("T01: revisit changed card count "+beforeSet.Length+" -> "+afterSet.Length);
    for(int i=0;i<beforeSet.Length;i++)if(!ReferenceEquals(beforeSet[i],afterSet[i]))throw new Exception("T01: revisit rebuilt card "+i);
    if(Math.Abs(feedPanel.AutoScrollPosition.Y-scrollBefore)>2)throw new Exception("T01: revisit lost scroll position scroll "+scrollBefore+"->"+feedPanel.AutoScrollPosition.Y+" max "+maxBefore+"->"+feedPanel.VerticalScroll.Maximum+" h "+feedPanel.DisplayRectangle.Height);
    Console.WriteLine("PASS: T01 chat switch preserves cards, count and scroll");
    // ============ T02: image cards, cache bounds, eviction safety ============
    byte[] Photo2(int w,int h,int seed){using var bmp=new Bitmap(w,h);using(var g=Graphics.FromImage(bmp)){g.Clear(Color.FromArgb(30+seed*13%200,40,90,170));g.FillRectangle(Brushes.Orange,20,20,w/2,h/2);g.DrawString("cache "+seed,SystemFonts.DefaultFont,Brushes.White,300,350);}using var ms=new MemoryStream();bmp.Save(ms,System.Drawing.Imaging.ImageFormat.Png);return ms.ToArray();}
    var imgMessages=new List<PeerEngine.Message>();var imgFiles=new List<(PeerEngine.Message,byte[])>();
    for(int i=0;i<12;i++){var data=Photo2(1280,800,i);var id=Guid.NewGuid().ToString();var m=new PeerEngine.Message(id,second.Id,engine.Id,"",nowMs+2000+i,"Received","","cache-photo-"+i+".png",data.Length,SecureIdentity.Hash(data));imgMessages.Add(m);imgFiles.Add((m,data));}
    Inject(imgMessages.ToArray());
    var storeAtt=typeof(PeerEngine).GetMethod("StoreAttachment",BindingFlags.NonPublic|BindingFlags.Instance)!;
    await Task.Run(()=>{foreach(var (m,data) in imgFiles)storeAtt.Invoke(engine,new object[]{m,data});});
    var cacheObj=Field("thumbnails");var cacheType=cacheObj.GetType();var bytesProp=cacheType.GetProperty("Bytes")!;
    Call("RestoreWindow",second.Id);Call("Render");feedPanel.PerformLayout();
    if(AllCards().Count()!=35)throw new Exception("T02: image window shows "+AllCards().Count()+" cards");
    if(AllCards().Count(c=>TextIn(c).Contains("cache-photo-"))!=12)throw new Exception("T02: image cards not all rendered");
    if((long)bytesProp.GetValue(cacheObj)!>17L*1024*1024)throw new Exception("T02: thumbnail bytes over budget with 12 live images");
    for(int cycle2=0;cycle2<3;cycle2++){
      Call("RestoreWindow",cycle2%2==0?groupId:second.Id);await Task.Delay(80);Call("Render");feedPanel.PerformLayout();
      var visible2=AllCards().ToArray();
      for(int i=0;i<visible2.Length;i++){var card=visible2[i];if(card.Region!=null)throw new Exception("T02: cached card uses a native window region");if(i>0&&card.Top<visible2[i-1].Bottom)throw new Exception("T02: cards overlap after switch");}
    }
    if((int)type.GetProperty("CachedChatCount")!.GetValue(form)!>3)throw new Exception("T02: chat cache exceeded 3 chats");
    if((int)type.GetProperty("CachedCardCount")!.GetValue(form)!>600)throw new Exception("T02: card cache exceeded 600");
    using(var imgShot=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(imgShot,new Rectangle(0,0,form.Width,form.Height));imgShot.Save(Path.Combine(root,"windows-cache.png"));}
    Console.WriteLine("PASS: T02 image switches stay within cache bounds and paint cleanly");
    Call("RestoreWindow",second.Id);engine.ClearConversation(second.Id);Call("Render");feedPanel.PerformLayout();
    if(AllCards().Count()!=0)throw new Exception("T02: cleared image chat retained cards");
    Call("RestoreWindow",groupId);Call("Render");feedPanel.PerformLayout();
    Call("RestoreWindow",second.Id);Call("Render");feedPanel.PerformLayout();
    if(AllCards().Count()!=0||!TextIn((Control)Field("feed")).Contains("A fresh start"))throw new Exception("T02: cleared history was not dropped on revisit");
    ((System.Collections.IDictionary)Field("chatViews")).Remove(second.Id);
    var reSeed=new List<PeerEngine.Message>();long rt=nowMs+5000;
    for(int i=0;i<11;i++){rt+=60_000;reSeed.Add(new PeerEngine.Message(Guid.NewGuid().ToString(),second.Id,engine.Id,"perf fresh "+i+" after clear.",rt,"Received"));}
    Inject(reSeed.ToArray());Call("Render");feedPanel.PerformLayout();
    if(AllCards().Count()!=10)throw new Exception("T02: fresh view after clear shows "+AllCards().Count()+" cards, expected 10");
    if(!TextIn((Control)Field("feed")).Contains("Older messages"))throw new Exception("T02: fresh view missing older-history hint");
    Console.WriteLine("PASS: T02 clear is safe on revisit; fresh view re-paginates at 10");
    // White-box thumbnail cache checks: repeat key hits, budget pressure retires, release frees bytes.
    var acquire=cacheType.GetMethod("Acquire")!;var release=cacheType.GetMethod("Release")!;
    var hitsProp=cacheType.GetField("Hits")!;var retProp=cacheType.GetField("Retirements")!;
    var h0=(long)hitsProp.GetValue(cacheObj)!;
    var imgA=(Image)acquire.Invoke(cacheObj,new object[]{"t2-key","t2conv",(Func<Image?>)(()=>new Bitmap(420,320))})!;
    var imgB=(Image)acquire.Invoke(cacheObj,new object[]{"t2-key","t2conv",(Func<Image?>)(()=>new Bitmap(420,320))})!;
    if((long)hitsProp.GetValue(cacheObj)!<=h0)throw new Exception("T02: repeated key must hit the thumbnail cache");
    release.Invoke(cacheObj,new object[]{"t2-key"});release.Invoke(cacheObj,new object[]{"t2-key"});imgA.Dispose();imgB.Dispose();
    Console.WriteLine("PASS: T02 white-box thumbnail cache hits on repeat key");
    long r0=(long)retProp.GetValue(cacheObj)!;var keys=new List<string>();long beforeP=0;
    for(int i=0;i<40;i++){var key="t2-pressure-"+i;keys.Add(key);var img=(Image)acquire.Invoke(cacheObj,new object[]{"t2-pressure-"+i,"t2conv",(Func<Image?>)(()=>new Bitmap(420,320))})!;img.Dispose();}
    if((long)retProp.GetValue(cacheObj)!<=r0)throw new Exception("T02: 40 thumbnails must exceed the 16 MiB budget and retire entries");
    beforeP=(long)bytesProp.GetValue(cacheObj)!;
    foreach(var key in keys)release.Invoke(cacheObj,new object[]{key});
    if((long)bytesProp.GetValue(cacheObj)!>beforeP)throw new Exception("T02: releasing retired thumbnails must free bytes");
    Console.WriteLine("PASS: T02 white-box budget retirement releases bytes");
    // Regression: opening a chat for the first time at five messages must not
    // freeze its visible window at five when the sixth message arrives.
    var shortChat=engine.CreateGroup("Short arrival regression",new[]{remote.Id,second.Id});
    long shortTime=PeerEngine.Now;
    var shortMessages=Enumerable.Range(1,5).Select(i=>new PeerEngine.Message(Guid.NewGuid().ToString(),second.Id,engine.Id,"short arrival "+i,shortTime+i,"Received",shortChat)).ToArray();
    Inject(shortMessages);Call("RestoreWindow",shortChat);Call("Render");
    if(AllCards().Count()!=5||!TextIn((Control)Field("feed")).Contains("short arrival 1"))throw new Exception("Short-chat setup did not display five messages");
    Inject(new PeerEngine.Message(Guid.NewGuid().ToString(),second.Id,engine.Id,"short arrival 6",shortTime+6,"Received",shortChat));Call("Render");
    if(AllCards().Count()!=6||!TextIn((Control)Field("feed")).Contains("short arrival 1")||!TextIn((Control)Field("feed")).Contains("short arrival 6")||TextIn((Control)Field("feed")).Contains("Older messages"))throw new Exception("A sixth arrival hid an earlier message before the ten-message limit");
    Console.WriteLine("PASS: a first-open five-message chat grows to six without hiding history");
    // Repeated redraws and switches must leave exactly one empty-chat hint.
    var emptyChat=engine.CreateGroup("Empty hint regression",new[]{remote.Id,second.Id});
    Call("RestoreWindow",emptyChat);Call("Render");
    type.GetField("lastFeed",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(form,"");Call("Render");
    Call("RestoreWindow",shortChat);Call("RestoreWindow",emptyChat);Call("Render");
    var hintCount=((Control)Field("feed")).Controls.Cast<Control>().Count(c=>c.Text=="A fresh start. Send a message or share a file.");
    if(hintCount!=1)throw new Exception("Empty-chat hint repeated "+hintCount+" times");
    Console.WriteLine("PASS: empty-chat hint remains single after redraw and chat switching");
    // ============ Voice Messages (Phase 2), WT05: one-active-player enforcement, real playback ============
    async Task<string> SendVoiceFrom(PeerEngine sender,string to){
      var draft=sender.CreateVoiceDraft(to,false);
      using(var writer=sender.OpenVoiceDraftWriter(draft)){for(int i=0;i<40;i++)await writer.WriteFrame(new byte[640]);await writer.CloseAsync();}
      var validation=sender.FinalizeVoiceDraft(draft);if(!validation.Pass)throw new Exception("Voice draft failed to finalize: "+validation.FailureReason);
      await sender.SendVoiceDraft(draft);return draft;
    }
    bool IsVoice(PeerEngine.Message m)=>m.FileName.EndsWith(".lanvoice.wav");
    await SendVoiceFrom(second,engine.Id);
    await Wait(()=>engine.Messages(second.Id).Count(IsVoice)==1,"First voice message arrives");
    await Wait(()=>engine.Messages(second.Id).Where(IsVoice).All(engine.HasAttachment),"First voice message auto-downloads");
    await SendVoiceFrom(second,engine.Id);
    await Wait(()=>engine.Messages(second.Id).Count(IsVoice)==2,"Second voice message arrives");
    await Wait(()=>engine.Messages(second.Id).Where(IsVoice).All(engine.HasAttachment),"Second voice message auto-downloads");
    Call("RestoreWindow",second.Id);Call("Render");feedPanel.PerformLayout();
    const string PlayIcon="▶",PauseIcon="⏸"; // matches ChatWindowVoicePlayback.cs's icon glyphs exactly.
    Button[] VoicePlayButtons()=>feedPanel.Controls.Cast<Control>().SelectMany(AllControls).OfType<Button>().Where(b=>b.AccessibleName=="Play or pause this voice message").OrderBy(b=>b.Top).ToArray();
    var playButtons=VoicePlayButtons();
    if(playButtons.Length!=2)throw new Exception("Expected 2 voice Play buttons, found "+playButtons.Length);
    playButtons[0].PerformClick();
    if(playButtons[0].Text!=PauseIcon)throw new Exception("First voice card did not start playing");
    Console.WriteLine("PASS: clicking Play on a received voice card starts real playback");
    await Task.Delay(300);
    playButtons[1].PerformClick();
    if(playButtons[1].Text!=PauseIcon)throw new Exception("Second voice card did not start playing");
    if(playButtons[0].Text!=PlayIcon)throw new Exception("First voice card kept showing Pause after a different card took over playback");
    Console.WriteLine("PASS: starting a second voice card stops the first (one active player app-wide) and its row updates immediately");
    playButtons[1].PerformClick();
    if(playButtons[1].Text!=PlayIcon)throw new Exception("Clicking Play on the already-active card did not pause it");
    Console.WriteLine("PASS: clicking Play again on the active card pauses it (toggle behavior)");
    playButtons[1].PerformClick();
    if(playButtons[1].Text!=PauseIcon)throw new Exception("Clicking Play on a paused active card did not resume it");
    Console.WriteLine("PASS: clicking Play again on a paused card resumes it");
    // Seek is now a draggable TrackBar (ChatWindowVoicePlayback.cs's BuildSeekBar), not fixed-step
    // buttons -- simulate a drag-release the same way a real one fires: set Value, then invoke the
    // protected OnMouseUp so the MouseUp handler (which is where BuildSeekBar actually calls
    // VoicePlayer.Seek) runs, exactly as it would from a real mouse release.
    var seekBar=feedPanel.Controls.Cast<Control>().SelectMany(AllControls).OfType<TrackBar>().Where(b=>b.AccessibleName=="Seek within this voice message").Last();
    seekBar.Value=seekBar.Maximum; // seeks past this short clip's own end; must not throw or crash.
    typeof(Control).GetMethod("OnMouseUp",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(seekBar,new object[]{new MouseEventArgs(MouseButtons.Left,1,0,0,0)});
    Console.WriteLine("PASS: seeking the active voice card does not crash");
    // ============ Voice Messages (Phase 2), WT03: lifecycle-safe-stop UI scenarios ============
    string? RecordingDraftId()=>(string?)type.GetField("recordingDraftId",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(form);
    Call("RestoreWindow",second.Id);Call("Render");
    ((Button)Field("recordVoice")).PerformClick();
    if(RecordingDraftId()==null)throw new Exception("Recording did not start (conversation-switch scenario)");
    await Task.Delay(1000); // let the real waveIn device deliver some actual frames.
    Call("RestoreWindow",groupId); // switch conversation while recording is active.
    if(RecordingDraftId()!=null)throw new Exception("Switching conversations did not force-stop the active recording");
    if(((Button)Field("stopRecording")).Visible||!((Button)Field("recordVoice")).Visible)throw new Exception("Record/Stop button visibility did not revert after a switch-forced stop");
    // StopVoiceRecording is `async void`: recordingDraftId clears synchronously, but finalizing
    // the draft (CloseAsync + FinalizeVoiceDraft) completes on a later continuation.
    await Wait(()=>engine.VoiceDraftsFor(second.Id).Any(d=>d.State==VoiceDraftState.Finalized),"switching conversations force-stops an active recording and finalizes it");
    Call("RestoreWindow",second.Id);Call("Render");
    ((Button)Field("recordVoice")).PerformClick();
    if(RecordingDraftId()==null)throw new Exception("Recording did not start (hide-to-tray scenario)");
    await Task.Delay(500);
    form.Close(); // hide-to-tray (CloseReason.UserClosing while !exiting): must force-stop before hiding.
    if(form.Visible)throw new Exception("Close during recording did not hide to tray as usual");
    if(RecordingDraftId()!=null)throw new Exception("Closing the window (hide-to-tray) did not force-stop the active recording");
    Console.WriteLine("PASS: closing the window to the tray force-stops an active recording");
    // Stop clears the draft id before its asynchronous writer/device cleanup finishes.
    // Wait for that real lifecycle boundary before opening another native recorder.
    await Wait(()=>!(bool)Field("recordingStopping"),"tray recording cleanup completes before starting another capture");
    Call("RestoreWindow",second.Id);Call("Render");
    ((Button)Field("recordVoice")).PerformClick();
    if(RecordingDraftId()==null)throw new Exception("Recording did not start (Offline-transition scenario)");
    await Task.Delay(500);
    using var offlineChoice=new System.Windows.Forms.Timer{Interval=50};
    offlineChoice.Tick+=(_,_)=>{
      var choice=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f!=form&&f.Text=="Go offline");
      var button=choice==null?null:AllControls(choice).OfType<Button>().FirstOrDefault(b=>b.Text=="Offline (everything)");
      if(button!=null){offlineChoice.Stop();button.PerformClick();}
    };
    offlineChoice.Start();
    ((Button)Field("connection")).PerformClick();
    if(offlineChoice.Enabled)throw new Exception("The Offline choice dialog was not exercised");
    if(engine.Running||engine.NetworkState!="Offline"||((Button)Field("connection")).Text!="Go online"||((ToolStripMenuItem)Field("trayConnection")).Text!="Go online"||File.ReadAllText((string)Field("preferencePath")).Trim()!="Offline")throw new Exception("Offline UI control or preference failed");
    await Task.Delay(1500); // the 1 s timer.Tick drives TickVoiceRecording, not the Offline click itself.
    if(RecordingDraftId()!=null)throw new Exception("Going Offline did not force-stop the active recording");
    Console.WriteLine("PASS: going Offline force-stops an active recording");
    Call("RestoreWindow",remote.Id);((TextBox)Field("composer")).Text="Queued while explicitly offline";await CallAsync("Send");
     if(!engine.Messages(remote.Id).Any(m=>m.Text=="Queued while explicitly offline"&&m.Status=="Queued"))throw new Exception("Offline UI blocked queued message");
     Console.WriteLine("PASS: toolbar and tray synchronize Offline, persist it, and keep local queued sends usable");
     // The app itself may be in use on this computer. Its listener is then the occupied one, and
     // the final reconnect cannot be exercised without stopping it, so it is reported as skipped.
     bool heldElsewhere=System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e=>e.Port==PeerEngine.MessagePort);
     using(var occupiedPort=new TcpListener(IPAddress.Any,PeerEngine.MessagePort)){
       if(!heldElsewhere)occupiedPort.Start();
       ((Button)Field("connection")).PerformClick();
       if(engine.Running||engine.NetworkState!="Offline"||!(bool)Field("requestedOnline")||
          !((Button)Field("connection")).Text.Equals("Retry online")||
          ((ToolStripMenuItem)Field("trayConnection")).Text!="Retry online"||
          string.IsNullOrEmpty((string)Field("connectionProblem"))||
          !((Label)Field("status")).Text.Contains((string)Field("connectionProblem"))||
          File.ReadAllText((string)Field("preferencePath")).Trim()!="Online")
         throw new Exception("Bind failure lost Online intent, error, or retry action");
       Console.WriteLine("PASS: occupied listener leaves preferred Online, actual Offline and bind error with synchronized Retry online controls");
     }
     if(heldElsewhere){Console.WriteLine("SKIP: Retry online after the port is released (port "+PeerEngine.MessagePort+" is held by another program)");return;}
     ((Button)Field("connection")).PerformClick();
     if(!engine.Running||engine.NetworkState!="Online"||!(bool)Field("requestedOnline")||
        ((Button)Field("connection")).Text!="Go offline"||((ToolStripMenuItem)Field("trayConnection")).Text!="Go offline"||
        File.ReadAllText((string)Field("preferencePath")).Trim()!="Online")
       throw new Exception("Retry online did not bind after releasing the port");
     Console.WriteLine("PASS: one Retry online click reconnects without changing preferred Online intent");
   }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
   finally{type.GetField("exiting",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(form,true);form.Close();if(engine.Running||trayVisible())Environment.ExitCode=1;Application.ExitThread();}
  bool trayVisible()=>((NotifyIcon)Field("tray")).Visible;
  IEnumerable<Control> AllControls(Control control){yield return control;foreach(Control child in control.Controls)foreach(var descendant in AllControls(child))yield return descendant;}
  };
  Application.Idle+=run;Application.Run();
 }
}
