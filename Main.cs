using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using A=System.Windows.Automation.AutomationElement;
using T=System.Windows.Automation.ControlType;
using C=System.Windows.Automation.Condition;

[assembly: System.Reflection.AssemblyTitle("LinguaLayer")]
[assembly: System.Reflection.AssemblyVersion("0.4.1.0")]
[assembly: System.Reflection.AssemblyProduct("LinguaLayer")]
partial class Layer:Form {
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Rect r);
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint key);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
 struct Rect {public int left,top,right,bottom;}
 class TagInfo {public Rectangle box; public string text; public bool plain; public bool search; public bool auto;}
 Dictionary<string,string> words=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 List<TagInfo> tags=new List<TagInfo>();
 NotifyIcon tray;
 bool paused,busy,registered;
 IntPtr target;
 Rect last;
 int epoch;
 DateTime due,stillSince;
 Point mouse; bool hovering;
 static string exe=Application.ExecutablePath;
 static string dir=Application.StartupPath;
 static string local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LinguaLayer");
 static string signal=Path.Combine(local,"show");
 static Dictionary<string,string> systemWords;
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 static bool SettingsWindow(IntPtr h,A root){
  int pid;GetWindowThreadProcessId(h,out pid);
  using(var app=Process.GetProcessById(pid)){
   return app.ProcessName=="SystemSettings" || (app.ProcessName=="ApplicationFrameHost" && root.Current.Name=="Settings");
  }
 }
 static string Normalize(string s){
  s=System.Text.RegularExpressions.Regex.Replace(s.Replace("’","'").Replace("\u200b","").Replace("\u200e",""),@"[\r\n \u00a0]+"," ");
  return s.Split('\t')[0].Replace("&&","&").Replace("& ","§").Replace("&","").Replace("§","& ").Trim().TrimEnd('.','…',':').Trim();
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312){Toggle();return;}
  if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
  base.WndProc(ref m);
 }
 void Toggle(){paused=!paused;Offline.Clear();epoch++;Hide();RefreshMenu();}
 static void Demo(){Process.Start(exe,"demo");}
 Layer(){
  words=DictionaryFor(locale);systemWords=ResourcesFor(locale);
  Offline.Select(Model(locale),Pack(Model(locale)));
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  BackColor=TransparencyKey=Color.Magenta;DoubleBuffered=true;
  registered=RegisterHotKey(Handle,1,0x4007,(uint)Keys.L);
  menu=new ContextMenuStrip();
  menu.Items.Add("Pause",null,(s,e)=>Toggle());
  menu.Items.Add("Language",null,(s,e)=>Choose());
  machine=new ToolStripMenuItem("Offline"){CheckOnClick=true};
  machine.CheckedChanged+=(s,e)=>{Offline.enabled=machine.Checked;Offline.Clear();epoch++;Hide();};
  menu.Items.Add(machine);
  menu.Opening+=(s,e)=>RefreshMenu();
  menu.Items.Add("").Enabled=false;
  menu.Items.Add("Example",null,(s,e)=>Demo());
  menu.Items.Add("Open folder",null,(s,e)=>Process.Start("explorer.exe","\""+dir+"\""));
  menu.Items.Add("Exit",null,(s,e)=>Application.Exit());
  tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(exe)??SystemIcons.Information,Text=Caption(),ContextMenuStrip=menu,Visible=true};
  RefreshMenu();
  if(Environment.CommandLine.EndsWith("--choose") || englishPicker || !File.Exists(Pref) || (words.Count+systemWords.Count==0 && !Offline.Installed))BeginInvoke((Action)Choose);
  tray.DoubleClick+=(s,e)=>Toggle();
  Application.ApplicationExit+=(s,e)=>tray.Dispose();
  var timer=new System.Windows.Forms.Timer{Interval=85};timer.Tick+=(s,e)=>Tick();timer.Start();
  if(!registered)tray.ShowBalloonTip(4500,"Shortcut unavailable","Double-click the tray icon to pause or resume.",ToolTipIcon.Info);
 }
 static List<TagInfo> Scan(IntPtr h,Dictionary<string,string> dict){
  var result=new List<TagInfo>();
  var root=A.FromHandle(h);bool settings=SettingsWindow(h,root);
  int processId;GetWindowThreadProcessId(h,out processId);
  string app;
  using(var proc=Process.GetProcessById(processId))app=proc.ProcessName.ToLowerInvariant();
  bool chat=app.StartsWith("weixin")||app.StartsWith("wechat");
  bool web=app=="chrome"||app=="msedge"||app=="firefox"||app=="brave";
  Rect win;if(!GetWindowRect(h,out win))return result;
  var filters=new List<C>();
  foreach(T t in new[]{T.Text,T.Button,T.MenuItem,T.TabItem,T.ListItem,T.TreeItem,T.Hyperlink,T.CheckBox,T.RadioButton,T.HeaderItem,T.SplitButton,T.ComboBox})
   if(!chat||t==T.Button||t==T.MenuItem||t==T.TabItem||t==T.CheckBox||t==T.RadioButton)
    filters.Add(new PropertyCondition(A.ControlTypeProperty,t));
  if(settings)filters.Add(new PropertyCondition(A.ControlTypeProperty,T.Edit));
  var request=new CacheRequest{AutomationElementMode=AutomationElementMode.None};
  request.Add(A.ControlTypeProperty);request.Add(A.IsPasswordProperty);request.Add(A.NameProperty);request.Add(A.BoundingRectangleProperty);request.Add(A.IsOffscreenProperty);
  using(request.Activate()){
   var items=root.FindAll(TreeScope.Descendants,new OrCondition(filters.ToArray()));
   foreach(A item in items){
    var v=item.Cached;if(v.IsPassword)continue;string name=v.Name,cn;
    if(v.IsOffscreen||string.IsNullOrEmpty(name)||name.Length>(web?600:330))continue;
    var b=v.BoundingRectangle;if(b.IsEmpty||b.Width<10||b.Height<9||b.Height>(web?440:135)||b.Bottom<=win.top||b.Top>=win.bottom||b.Left>=win.right||b.Right<=win.left)continue;
    bool combo=v.ControlType==T.ComboBox;bool search=v.ControlType==T.Edit;
    if(search && name!="Search box, Find a setting")continue;
    string key=search?"Find a setting":Normalize(name);
    if(!dict.TryGetValue(key,out cn)&&(!settings||!systemWords.TryGetValue(key,out cn)))cn=null;
    if(combo || (settings && key=="Show more settings"))cn=null;
    bool plain=v.ControlType==T.Text||v.ControlType==T.Hyperlink;
    bool auto=false;
    if(cn==null && !chat && !combo && !search && Offline.enabled &&
       (((web||settings) && plain) || (name.Length<=80 && (v.ControlType==T.Button||v.ControlType==T.MenuItem||v.ControlType==T.CheckBox||v.ControlType==T.RadioButton)))){
      cn=Offline.Lookup(name.Trim());auto=cn!=null;
    }
    var box=new Rectangle((int)b.Left,(int)b.Top,(int)b.Width,(int)b.Height);
    if(settings && plain && box.Width>420 && box.Height<=32 && key.Length<160){
     using(var font=new Font("Segoe UI",box.Height*.72f,GraphicsUnit.Pixel)){
      int width=TextRenderer.MeasureText(key,font).Width+18;
      if(width<box.Width)box.Width=width;
     }
    }

    result.Add(new TagInfo{box=box,text=cn,auto=auto,plain=plain,search=search||combo});
    if(result.Count>=1500)break;
   }
  }
  result.Sort((x,y)=>x.plain!=y.plain?y.plain.CompareTo(x.plain):x.box.Width.CompareTo(y.box.Width));
  return result;
 }
 void Tick(){
  if(File.Exists(signal)){try{File.Delete(signal);if(paused)Toggle();tray.ShowBalloonTip(1800,"Lingua Layer 0.4.1","Right-click the tray icon to choose your language.",ToolTipIcon.Info);}catch{}}
  if(paused||dialog)return;
  IntPtr h=GetForegroundWindow();Rect r;
  if(h==IntPtr.Zero||!GetWindowRect(h,out r)){Hide();return;}
  if(target!=h||!last.Equals(r)){
   target=h;last=r;epoch++;Hide();due=DateTime.Now.AddMilliseconds(120);return;
  }
  if(mouse!=Cursor.Position){
   mouse=Cursor.Position;stillSince=DateTime.Now;
   if(hovering){hovering=false;Hide();due=DateTime.Now;}
  }
  if(busy||DateTime.Now<due)return;
  busy=true;int token=epoch;
  ThreadPool.QueueUserWorkItem(delegate {
   List<TagInfo> fresh=new List<TagInfo>();
   try{fresh=Scan(h,words);}catch{}
   try{BeginInvoke((Action)delegate{
    busy=false;due=DateTime.Now.AddMilliseconds(700);
    if(token!=epoch||paused||GetForegroundWindow()!=h)return;
    LayoutTags(h,r,fresh);
   });}catch(InvalidOperationException){}
  });
 }
 List<TagInfo> Place(IntPtr h,Rectangle area,List<TagInfo> fresh,bool live){
  var output=new List<TagInfo>();
  var seen=new List<TagInfo>();hovering=false;
  using(var g=CreateGraphics())using(var f=LabelFont()){
   foreach(var item in fresh){
    if(item.text==null)continue;
    var b=item.box;
    if(!area.Contains(b.Left+4,b.Top+b.Height/2))continue;
    if(seen.Exists(x=>x.text==item.text && Math.Abs(x.box.Top+x.box.Height/2-b.Top-b.Height/2)<=Math.Max(16,b.Height/2)
       && (x.box.IntersectsWith(b)||x.plain&&!item.plain)))continue;
    Size sz=TextRenderer.MeasureText(g,item.text,f);
    int w=sz.Width+6,ht=sz.Height+1;
    if(w>305){
     int limit=Math.Max(175,Math.Min(340,Math.Max(area.Right-b.Right,b.Left-area.Left)-16));
     var size=TextRenderer.MeasureText(g,item.text,f,new Size(limit-8,1000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
     w=size.Width+8;ht=size.Height+5;
    }
    int y=b.Top+(b.Height-ht)/2;
    var options=new List<Rectangle>();
    var parent=fresh.Find(x=>x.search && x.box.Contains(b) && x!=item);
    if(parent!=null)b=parent.box;
    if(b.Height>40 && item.plain && !item.auto)options.Add(new Rectangle(b.Left-w-6,y,w,ht));
    options.Add(new Rectangle(b.Right+6,y,w,ht));
    options.Add(new Rectangle(b.Left-w-6,y,w,ht));
    if(!item.search){
     options.Add(new Rectangle(b.Right+6,y+ht/2,w,ht));
     options.Add(new Rectangle(b.Right+6,y-ht/2,w,ht));
     options.Add(new Rectangle(b.Left,b.Bottom+1,w,ht));
     options.Add(new Rectangle(b.Left,b.Top-ht-1,w,ht));
    }
    if(item.auto){
     options.Add(new Rectangle(b.Left,b.Bottom+4,w,ht));
     options.Add(new Rectangle(Math.Max(area.Left+2,b.Right-w),b.Bottom+4,w,ht));
    }
    bool placed=false;
    foreach(var box in options){
     if(!area.Contains(box)||output.Exists(x=>x.box.IntersectsWith(box)))continue;
     if(fresh.Exists(x=>x.box.IntersectsWith(box) && !(x.text==item.text && x.box.IntersectsWith(item.box)) && !(x.box.Contains(b)&&x.box.Width>b.Width+20&&!x.plain&&!x.search)))continue;
     if(live){
      var under=GetAncestor(WindowFromPoint(new Point(box.Left+2,box.Top+ht/2)),2);
      if(under!=h&&under!=Handle)continue;
     }
     output.Add(new TagInfo{box=box,text=item.text,auto=item.auto});seen.Add(item);placed=true;break;
    }
    if(!placed && live && !hovering && b.Contains(mouse) && DateTime.Now.Subtract(stillSince).TotalMilliseconds>400 &&
      area.Width>w+8 && area.Height>ht+16 && GetAncestor(WindowFromPoint(mouse),2)==h){
     int x=Math.Max(area.Left+3,Math.Min(mouse.X,area.Right-w-3));
     int top=mouse.Y+24;
     if(top+ht>=area.Bottom)top=mouse.Y-ht-12;
     var tip=new Rectangle(x,top,w,ht);
     if(area.Contains(tip)){
      output.RemoveAll(t=>t.box.IntersectsWith(tip));
      output.Add(new TagInfo{box=tip,text=item.text,auto=item.auto});hovering=true;
     }
    }
    if(output.Count>=160)break;
   }
  }
  return output;
 }
 void LayoutTags(IntPtr h,Rect r,List<TagInfo> fresh){
  Rectangle area=Rectangle.Intersect(SystemInformation.VirtualScreen,Rectangle.FromLTRB(r.left,r.top,r.right,r.bottom));
  var output=Place(h,area,fresh,true);
  if(output.Count==0){Hide();return;}
  Rectangle union=output[0].box;
  foreach(var x in output)union=Rectangle.Union(union,x.box);
  foreach(var x in output)x.box.Offset(-union.X,-union.Y);
  tags=output;Bounds=union;if(!Visible)Show();Invalidate();
 }
 Font LabelFont(){return new Font(FontName(),9f,FontStyle.Regular);}
 protected override void OnPaint(PaintEventArgs e){
  using(var f=LabelFont())using(var brush=new SolidBrush(Color.FromArgb(211,246,237))){
   foreach(var t in tags){
    e.Graphics.FillRectangle(t.auto?Brushes.LightCyan:brush,t.box);
    TextRenderer.DrawText(e.Graphics,t.text,f,t.box,Color.FromArgb(9,83,75),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|(Cultures[locale]!=null&&Cultures[locale].TextInfo.IsRightToLeft?TextFormatFlags.RightToLeft:0)|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
   }
  }
 }
 static void Example(){
  var form=new Form{Text="Lingua Layer   /   English demo",ClientSize=new Size(476,494),BackColor=Color.FromArgb(246,249,251),StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle,AutoScaleMode=AutoScaleMode.Dpi};
  form.AutoScaleDimensions=new SizeF(96,96);
  form.Controls.Add(new Label{Text="COMPANION     /     WINDOWS",Bounds=new Rectangle(26,20,420,25),Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=Color.Teal});
  var note=new Label{Text="Select a button for an example. Close this window to keep working.",Bounds=new Rectangle(26,398,435,54),Font=new Font(FontName(),10)};
  string[] labels={"System","Display","Sound","Storage","Personalization","Accessibility","Windows Update"};
  string[] usage={"Check your system settings.","Adjust the display brightness.","Turn off the sound.","Free up storage space.","Open Personalization.","Find Accessibility in Settings.","Check for updates."};
  for(int i=0;i<labels.Length;i++){
   int j=i;
   var b=new Button{Text=labels[i],Bounds=new Rectangle(26,52+48*i,215,42),Font=new Font("Segoe UI",12),TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.White,FlatStyle=FlatStyle.Flat};
   b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>note.Text=usage[j];form.Controls.Add(b);
  }
  form.Controls.Add(note);
  form.Controls.Add(new Label{Text="Ctrl + Alt + Shift + L   Pause / resume   ·   Right-click tray icon",Bounds=new Rectangle(26,455,440,30),Font=new Font(FontName(),9),ForeColor=Color.Teal});
  form.Shown+=(s,e)=>form.Activate();Application.Run(form);
 }
 [STAThread] static void Main(string[] args){
  try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  Directory.CreateDirectory(local);InitLanguages();
  if(args.Length>0&&args[0]=="--languages"){
   var rows=new List<string>();
   foreach(string tag in Cultures.Keys){
    string m=Model(tag);
    rows.Add(tag+"|"+Title(tag)+"|"+m+"|"+DictionaryFor(tag).Count+"|"+Offline.Available(Pack(m)));
   }
   File.WriteAllLines(Path.Combine(dir,"language-report.tsv"),rows.ConvertAll(x=>x.Replace('|','\t')).ToArray());
   return;
  }
  if(args.Length>0&&args[0]=="--test"){
   if(args.Length>1)locale=args[1];
   if(!Cultures.ContainsKey(locale))Environment.Exit(3);
   string code=Model(locale);Offline.Select(code,Pack(code));
   if(DictionaryFor(locale).Count==0 && !Offline.Installed && ResourcesFor(locale).Count==0)Environment.Exit(4);
   if(Normalize("&Save...")!="Save" || !File.Exists(Path.Combine(dir,"words.txt")))Environment.Exit(1);
   if(Offline.Installed){
    for(int i=0;i<150;i++){
     if(Offline.Lookup("Choose a topic that interests you.")!=null)return;
     if(Offline.failed)break;
     Thread.Sleep(100);
    }
    Environment.Exit(2);
   }
   return;
  }
  if(args.Length>0&&args[0]=="demo"){Example();return;}
  bool first;
  using(var mutex=new Mutex(true,"LinguaLayer_Win_01",out first)){
   if(!first){File.WriteAllText(signal,"");return;}
   var layer=new Layer();Application.Run();GC.KeepAlive(layer);
  }
 }
}
