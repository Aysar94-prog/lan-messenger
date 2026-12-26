using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;
namespace LanMessenger;

enum ThemeMode { System, Light, Dark }

// Every colour the app paints comes from here. Within one palette all values are distinct, so a
// live switch can translate the colours already assigned to existing controls (see Retint).
static class Theme
{
    enum Token { Panel, Surface, ChatBg, Ink, Muted, Accent, OnAccent, AccentText, Soft, OnSoft, Mine, Other, Seen, Selected, Border, Danger, Warning, Online, Field, Pill, Offline }
    static readonly Color[] light=[
        C(240,242,246),C(255,255,255),C(237,240,245),C(26,27,31),C(88,99,115),C(47,111,237),C(255,255,254),C(33,92,205),C(224,233,250),C(26,43,74),
        C(214,231,255),C(254,254,254),C(20,95,200),C(227,234,250),C(209,217,230),C(190,32,32),C(158,72,6),C(30,150,82),C(255,254,255),C(226,230,237),C(150,158,170)];
    static readonly Color[] dark=[
        C(24,26,31),C(31,34,41),C(18,20,24),C(232,234,238),C(160,168,181),C(52,110,228),C(255,255,254),C(140,182,255),C(45,54,73),C(208,221,246),
        C(33,60,108),C(43,47,56),C(130,184,255),C(42,51,69),C(60,66,78),C(246,130,124),C(242,184,98),C(63,190,115),C(38,41,49),C(50,54,64),C(110,117,130)];
    static readonly Color[] lightNames=[C(194,24,91),C(142,36,170),C(57,73,171),C(173,84,0),C(0,115,103),C(109,76,65),C(191,54,12)];
    static readonly Color[] darkNames=[C(244,143,177),C(206,147,216),C(159,168,218),C(255,183,77),C(77,208,191),C(203,174,164),C(255,153,117)];
    static Color C(int r,int g,int b)=>Color.FromArgb(r,g,b);
    static Color[] active=light;
    static Color Get(Token t)=>active[(int)t];

    public static ThemeMode Mode{get;private set;}
    public static bool IsDark=>ReferenceEquals(active,dark);
    public static Color Panel=>Get(Token.Panel);
    public static Color Surface=>Get(Token.Surface);
    public static Color ChatBg=>Get(Token.ChatBg);
    public static Color Ink=>Get(Token.Ink);
    public static Color Muted=>Get(Token.Muted);
    public static Color Accent=>Get(Token.Accent);
    public static Color OnAccent=>Get(Token.OnAccent);
    public static Color AccentText=>Get(Token.AccentText);
    public static Color Soft=>Get(Token.Soft);
    public static Color OnSoft=>Get(Token.OnSoft);
    public static Color Mine=>Get(Token.Mine);
    public static Color Other=>Get(Token.Other);
    public static Color Seen=>Get(Token.Seen);
    public static Color Selected=>Get(Token.Selected);
    public static Color Border=>Get(Token.Border);
    public static Color Danger=>Get(Token.Danger);
    public static Color Warning=>Get(Token.Warning);
    public static Color Online=>Get(Token.Online);
    public static Color Offline=>Get(Token.Offline);
    public static Color Field=>Get(Token.Field);
    public static Color Pill=>Get(Token.Pill);
    static int NameIndex(string id){int h=0;foreach(var c in id)h=unchecked(h*31+c);return (int)((uint)h%(uint)lightNames.Length);}
    // Text colour for a sender's name, and the solid avatar behind a white initial.
    public static Color Name(string id)=>(IsDark?darkNames:lightNames)[NameIndex(id)];
    public static Color Avatar(string id)=>lightNames[NameIndex(id)];
    public static Color Blend(Color a,Color b,double amount)=>Color.FromArgb((int)(a.R+(b.R-a.R)*amount),(int)(a.G+(b.G-a.G)*amount),(int)(a.B+(b.B-a.B)*amount));

    static bool SystemIsDark(){try{return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) is int value&&value==0;}catch{return false;}}
    // Returns the previous palette when the visible theme changed, so open windows can be retinted.
    public static Color[]? Select(ThemeMode mode)
    {
        Mode=mode;var next=mode==ThemeMode.Dark||mode==ThemeMode.System&&SystemIsDark()?dark:light;
        ToolStripManager.Renderer=new MenuRenderer();
        if(ReferenceEquals(next,active))return null;
        var old=active;active=next;return old;
    }
    static Color Translate(Color value,Color[] from)
    {
        for(int i=0;i<from.Length;i++)if(from[i].ToArgb()==value.ToArgb())return active[i];
        return value;
    }
    public static void Retint(Control root,Color[] from)
    {
        var back=Translate(root.BackColor,from);if(back!=root.BackColor)root.BackColor=back;
        var fore=Translate(root.ForeColor,from);if(fore!=root.ForeColor)root.ForeColor=fore;
        if(root is Button{FlatStyle:FlatStyle.Flat} button)button.FlatAppearance.BorderColor=Translate(button.FlatAppearance.BorderColor,from);
        foreach(Control child in root.Controls)Retint(child,from);
        NativeTheme(root);root.Invalidate();
    }
    // Styles the inputs and stock buttons of a window that did not choose colours of its own.
    public static void StyleInputs(Control root)
    {
        switch(root){
            case TextBox or ListBox or ListView or ComboBox or TreeView: root.BackColor=Field;root.ForeColor=Ink;break;
            case Button b when b is not RoundButton&&b.FlatStyle==FlatStyle.Standard: ChatWindow.StyleFlat(b);break;
        }
        foreach(Control child in root.Controls)StyleInputs(child);
        NativeTheme(root);
    }
    // Scroll bars and title bars are drawn by Windows, which has to be told separately.
    public static void NativeTheme(Control control)
    {
        if(!control.IsHandleCreated){control.HandleCreated-=OnHandle;control.HandleCreated+=OnHandle;return;}
        try{
            if(control is Form){int on=IsDark?1:0;_=DwmSetWindowAttribute(control.Handle,20,ref on,4);}
            else if(control is ScrollableControl or TextBox or ListBox or ListView or ComboBox)
                _=SetWindowTheme(control.Handle,IsDark?(control is ComboBox?"DarkMode_CFD":"DarkMode_Explorer"):"Explorer",null);
        }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
    }
    public static void DarkTitle(Form form){int on=1;try{_=DwmSetWindowAttribute(form.Handle,20,ref on,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
    static void OnHandle(object? sender,EventArgs e){if(sender is Control c)NativeTheme(c);}
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)] static extern int SetWindowTheme(IntPtr window,string? name,string? ids);

    // Shared fonts: a label per message must not also mean a native font per message.
    static readonly Dictionary<(float,FontStyle),Font> fonts=[];
    public static Font Font(float size,FontStyle style=FontStyle.Regular)=>fonts.TryGetValue((size,style),out var font)?font:fonts[(size,style)]=new Font("Segoe UI",size,style);

    static readonly string iconFamily=FontFamily.Families.Any(f=>f.Name=="Segoe Fluent Icons")?"Segoe Fluent Icons":"Segoe MDL2 Assets";
    static readonly Dictionary<float,Font> icons=[];
    public static Font IconFont(float size)=>icons.TryGetValue(size,out var font)?font:icons[size]=new Font(iconFamily,size);

    public static GraphicsPath RoundedPath(RectangleF r,float radius)
    {
        float d=Math.Max(1,Math.Min(radius*2,Math.Min(r.Width,r.Height)));var path=new GraphicsPath();
        path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;
    }

    sealed class MenuColors:ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground=>Surface;
        public override Color ImageMarginGradientBegin=>Surface;
        public override Color ImageMarginGradientMiddle=>Surface;
        public override Color ImageMarginGradientEnd=>Surface;
        public override Color MenuBorder=>Border;
        public override Color MenuItemBorder=>Theme.Selected;
        public override Color MenuItemSelected=>Theme.Selected;
        public override Color MenuItemSelectedGradientBegin=>Theme.Selected;
        public override Color MenuItemSelectedGradientEnd=>Theme.Selected;
        public override Color SeparatorDark=>Border;
        public override Color SeparatorLight=>Surface;
    }
    sealed class MenuRenderer():ToolStripProfessionalRenderer(new MenuColors())
    {
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Enabled?Ink:Muted;base.OnRenderItemText(e);}
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=Ink;base.OnRenderArrow(e);}
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)=>TextRenderer.DrawText(e.Graphics,"✓",Theme.Font(10,FontStyle.Bold),e.ImageRectangle,AccentText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
}

// A dialog that follows the theme without each caller styling its controls.
class ThemedForm:Form
{
    public ThemedForm(){BackColor=Theme.Panel;ForeColor=Theme.Ink;ShowInTaskbar=false;}
    protected override void OnLoad(EventArgs e){Theme.StyleInputs(this);if(Modal)Polish(this);if(Owner is {Icon:{} icon}&&ShowIcon)Icon=icon;base.OnLoad(e);}
    protected override void OnShown(EventArgs e){base.OnShown(e);if(ActiveControl is TextBox{ReadOnly:true} shown)shown.Select(0,0);}
    // The stock placeholder disappears as soon as the box has the focus, which in a small window is
    // immediately, so nothing would say what to type. The native cue stays until there is text.
    static void Polish(Control root)
    {
        if(root is TextBox{Multiline:false} box&&box.PlaceholderText.Length>0){var cue=box.PlaceholderText;box.PlaceholderText="";box.AccessibleName??=cue;SendMessage(box.Handle,0x1501,1,cue);}
        foreach(Control child in root.Controls)Polish(child);
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr window,int message,nint first,string second);
}

// Anti-aliased rounded button. Colours are read at paint time, so it needs no retinting.
sealed class RoundButton:Button
{
    bool hover,pressed,primary,plain;string glyph="";
    // An icon replaces the caption on screen; Text or AccessibleName still says what it does.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public string Glyph{get=>glyph;set{if(glyph==value)return;glyph=value;Invalidate();}}
    public float GlyphSize=13;
    public bool Round;
    public Func<Color>? Fill;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool Primary{get=>primary;set{primary=value;Invalidate();}}
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool Plain{get=>plain;set{plain=value;Invalidate();}}
    public RoundButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Font=Theme.Font(9.5f,FontStyle.Bold);Padding=new Padding(8,3,8,3);MinimumSize=new Size(0,30);Cursor=Cursors.Hand;UseMnemonic=false;SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){pressed=e.Button==MouseButtons.Left;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e)
    {
        var behind=Parent?.BackColor??Theme.Panel;e.Graphics.Clear(behind);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        var fill=primary?Theme.Accent:plain?behind:Theme.Soft;var text=primary?Theme.OnAccent:plain?Theme.Ink:Theme.OnSoft;
        if(Fill!=null){fill=Fill();text=fill.GetBrightness()>0.62?Color.Black:Color.White;}
        if(!Enabled){fill=plain?behind:Theme.Blend(fill,behind,primary?0.55:0.5);text=primary?Theme.Blend(text,fill,0.25):Theme.Blend(text,behind,0.5);}
        else if(pressed)fill=Theme.Blend(fill,Theme.Ink,0.16);else if(hover)fill=Theme.Blend(fill,Theme.Ink,0.07);
        var area=new RectangleF(0.5f,0.5f,Width-1,Height-1);
        using(var path=Theme.RoundedPath(area,Round?Height/2f:Math.Min(10,Height/2f))){using var brush=new SolidBrush(fill);e.Graphics.FillPath(brush,path);
            if(Focused&&ShowFocusCues){using var ring=new Pen(primary?Theme.Ink:Theme.Accent,2);e.Graphics.DrawPath(ring,path);}}
        if(glyph.Length>0)TextRenderer.DrawText(e.Graphics,glyph,Theme.IconFont(GlyphSize),ClientRectangle,text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        else TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    }
}

// The quoted line above a reply: a tinted block with an accent bar on the reading-start side.
sealed class QuoteLabel:Label
{
    public QuoteLabel(){UseMnemonic=false;AutoEllipsis=true;}
    protected override void OnPaint(PaintEventArgs e)
    {
        bool rtl=RightToLeft==RightToLeft.Yes;using var bar=new SolidBrush(Theme.AccentText);e.Graphics.FillRectangle(bar,rtl?Width-3:0,0,3,Height);
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(Padding.Left,0,Width-Padding.Horizontal,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left));
    }
}

// Same call shape as the stock class, which has no dark version. Being in this namespace, it is
// what every existing MessageBox.Show in the app resolves to.
static class MessageBox
{
    public static DialogResult Show(string text,string title)=>Show(null,text,title);
    public static DialogResult Show(string text,string title,MessageBoxButtons buttons)=>Show(null,text,title,buttons);
    public static DialogResult Show(IWin32Window? owner,string text,string title,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None)
    {
        using var form=new ThemedForm{Text=title,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,Font=Theme.Font(10.5f),AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,KeyPreview=true,
            StartPosition=owner==null?FormStartPosition.CenterScreen:FormStartPosition.CenterParent,ShowInTaskbar=owner==null,TopMost=owner==null,AccessibleRole=AccessibleRole.Alert,AccessibleDescription=text};
        var layout=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,Padding=new Padding(20,18,20,14),Dock=DockStyle.Fill};
        layout.Controls.Add(new Label{Text=text,AutoSize=true,MinimumSize=new Size(300,0),MaximumSize=new Size(460,0),UseMnemonic=false,Margin=new Padding(0,0,0,18)});
        var row=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Anchor=AnchorStyles.Right,Margin=Padding.Empty};
        void Add(string label,DialogResult result,bool primary)
        {
            var button=new RoundButton{Text=label,DialogResult=result,AutoSize=true,MinimumSize=new Size(84,34),Primary=primary,Margin=new Padding(8,0,0,0)};
            row.Controls.Add(button);if(primary)form.AcceptButton=button;if(result is DialogResult.No or DialogResult.Cancel||buttons==MessageBoxButtons.OK)form.CancelButton=button;
        }
        switch(buttons){
            case MessageBoxButtons.YesNo:Add("Yes",DialogResult.Yes,true);Add("No",DialogResult.No,false);break;
            case MessageBoxButtons.OKCancel:Add("OK",DialogResult.OK,true);Add("Cancel",DialogResult.Cancel,false);break;
            default:Add("OK",DialogResult.OK,true);break;
        }
        layout.Controls.Add(row);form.Controls.Add(layout);
        form.KeyDown+=(_,e)=>{if(e.Control&&e.KeyCode==Keys.C)try{Clipboard.SetText(title+"\r\n"+text);}catch(ExternalException){}};
        form.Shown+=(_,_)=>{if(icon==MessageBoxIcon.Warning)System.Media.SystemSounds.Exclamation.Play();form.Activate();};
        return owner==null?form.ShowDialog():form.ShowDialog(owner);
    }
}
