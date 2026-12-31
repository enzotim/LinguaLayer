using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;

partial class Layer {
 static readonly Dictionary<string,string> Models=new Dictionary<string,string>();
 static readonly Dictionary<string,CultureInfo> Cultures=new Dictionary<string,CultureInfo>(StringComparer.OrdinalIgnoreCase);
 static readonly string Pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LinguaLayer","target.txt");
 static string locale;
 static bool englishPicker;
 static Dictionary<string,string> ResourcesFor(string t){
  var direct=SettingsResources.Load(Normalize,t);
  if(direct.Count>0)return direct;
  string lang=t.Split('-')[0];
  string script="";
  foreach(string part in t.Split('-'))if(part.Length==4)script=part;
  foreach(string candidate in Tokens("locales.txt")){
   if(candidate.Equals(t,StringComparison.OrdinalIgnoreCase)||candidate.Split('-')[0]!=lang)continue;
   if(lang=="zh" && Model(candidate)!=Model(t))continue;
   if(lang!="zh" && script!="" && candidate.IndexOf(script,StringComparison.OrdinalIgnoreCase)<0)continue;
   if(lang=="sr" && script=="")continue;
   var fallback=SettingsResources.Load(Normalize,candidate);
   if(fallback.Count>0)return fallback;
  }
  return direct;
 }
 static string Model(string tag){
  string code=tag.Split('-')[0].ToLowerInvariant();
  if(code=="zh"&&!tag.Contains("Hans")&&(tag.Contains("Hant")||tag.EndsWith("-TW")||tag.EndsWith("-HK")||tag.EndsWith("-MO")))code="zt";
  if(code=="pt"&&tag.EndsWith("-BR"))code="pb";
  if(code=="fil")code="tl";
  if(code=="az"&&tag.Contains("Cyrl"))return "";
  return Models.ContainsKey(code)?code:"";
 }
 static string Pack(string code){return Models.ContainsKey(code)?"translate-en_"+code+"-"+Models[code]:"";}
 static string[] Tokens(string file){return File.ReadAllText(Path.Combine(dir,file)).Split((char[])null,StringSplitOptions.RemoveEmptyEntries);}
 static void InitLanguages(){
  foreach(var v in Tokens("models.txt")){
   var pair=v.Split(':');
   if(System.Text.RegularExpressions.Regex.IsMatch(v,@"^[a-z]{2}:[0-9_]+$"))Models[pair[0]]=pair[1];
  }
  foreach(var c in CultureInfo.GetCultures(CultureTypes.SpecificCultures)){
   if(c.Name!="" && c.TwoLetterISOLanguageName!="en")Cultures[c.Name]=c;
  }
  foreach(var t in Tokens("locales.txt")){
   try{Cultures[t]=CultureInfo.GetCultureInfo(t);}catch(CultureNotFoundException){Cultures[t]=null;}
  }
  foreach(string file in Directory.GetFiles(dir,"words.*.txt")){
   string t=Path.GetFileName(file).Split('.')[1];
   if(System.Text.RegularExpressions.Regex.IsMatch(t,@"^[a-z]{2,3}(-[A-Za-z0-9]{2,8})*$")&&t.Split('-')[0]!="en"&&!Cultures.ContainsKey(t))
    try{Cultures[t]=CultureInfo.GetCultureInfo(t);}catch(CultureNotFoundException){Cultures[t]=null;}
  }
  string preferred=CultureInfo.CurrentCulture.Name;
  if(File.Exists(Pref)){var saved=File.ReadAllText(Pref).Trim();if(Cultures.ContainsKey(saved))preferred=saved;}
  englishPicker=!Cultures.ContainsKey(preferred);
  locale=englishPicker?"zh-CN":preferred;
 }
 static string Title(string t){
  var c=Cultures[t];return (c==null?t:c.NativeName+"   /   "+c.EnglishName)+"   ["+t+"]";
 }
 static string Ui(string zh,string en,string ja,string ko){
  if(englishPicker)return en; switch(Model(locale)){case "zh":return zh;case "ja":return ja;case "ko":return ko;default:return en;}
 }
 static string FontName(){switch(Model(locale)){case "zh":return "Microsoft YaHei UI";case "zt":return "Microsoft JhengHei UI";case "ja":return "Yu Gothic UI";case "ko":return "Malgun Gothic";default:return "Segoe UI";}}
 static Dictionary<string,string> DictionaryFor(string t){
  var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  var code=Model(t);
  string baseTag=t.Split('-')[0];
  var rows=File.ReadAllLines(Path.Combine(dir,"starter.txt"));
  var labels=rows[0].Split('|');
  foreach(var row in rows){
   var values=row.Split('|');
   if(values[0]!=(code==""?(baseTag=="az"?"":baseTag):code)||values.Length!=labels.Length)continue;
   for(int i=1;i<labels.Length;i++)d[Normalize(labels[i])]=values[i];
  }
  var files=new List<string>();
  if(code=="zh")files.Add("words.txt");
  if(baseTag!="zh")files.Add("words."+baseTag+".txt");
  files.Add("words."+t+".txt");
  foreach(string f in files){
   string path=Path.Combine(dir,f);
   if(!File.Exists(path))continue;
   foreach(string line in File.ReadAllLines(path)){
    int i=line.IndexOf('=');if(i>0&&line.Substring(i+1).Trim().Length>0)d[Normalize(line.Substring(0,i))]=line.Substring(i+1).Trim();
   }
  }
  return d;
 }
 ToolStripMenuItem machine;
 ContextMenuStrip menu;
 bool dialog;
 string Caption(){return "LinguaLayer 0.4.1 · EN → "+locale+(paused?" · Paused":"");}
 void RefreshMenu(){
  tray.Text=Caption();
  menu.Items[0].Text=paused?Ui("恢复标注","Resume","再開","다시 시작"):Ui("暂停标注","Pause","一時停止","일시 중지");
  menu.Items[1].Text="Language / "+Ui("提示语言","Translation","翻訳言語","번역 언어")+"   ·   "+locale;
  machine.Enabled=Offline.Installed;
  machine.Checked=Offline.enabled;
  machine.Text=!Offline.Installed?Ui("未安装离线模型","No offline model","モデル未導入","모델 미설치"):Offline.failed?"Offline model error":Ui("离线翻译","Offline translation","オフライン翻訳","오프라인 번역");
  menu.Items[3].Text="Windows  "+systemWords.Count+"    ·    "+Ui("词典","Dictionary","辞書","사전")+"  "+words.Count;
  menu.Items[4].Text=Ui("英文示例","Example","使用例","예시");
  menu.Items[5].Text=Ui("打开词典目录","Open folder","フォルダーを開く","폴더 열기");
  menu.Items[6].Text=Ui("退出","Exit","終了","종료");
 }
 void UseLanguage(string t,Dictionary<string,string> d,Dictionary<string,string> sys){
  epoch++;Hide();englishPicker=false;locale=t;words=d;systemWords=sys;
  string code=Model(t);
  Offline.Select(code,Pack(code));
  RefreshMenu();
 }
 void Choose(){
  if(dialog)return;
  dialog=true;epoch++;Hide();
  try{
   using(var form=new Form{Text="LinguaLayer   ·   English → "+Ui("选择提示语言","Select language","言語を選択","언어 선택"),ClientSize=new Size(680,544),StartPosition=FormStartPosition.CenterScreen,Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
    form.AutoScaleDimensions=new SizeF(96,96);
    var heading=new Label{Text=Ui("搜索语言、地区或代码","Search by language, region or code","言語・地域・コードで検索","언어, 지역 또는 코드 검색"),Bounds=new Rectangle(20,14,640,25)};
    var search=new TextBox{Bounds=new Rectangle(20,42,640,30)};
    var list=new ListBox{Bounds=new Rectangle(20,80,640,248),IntegralHeight=false,HorizontalScrollbar=true};
    var status=new Label{Bounds=new Rectangle(20,340,640,66)};
    string python=Path.Combine(dir,@"runtime\Scripts\python.exe");
    bool bundled=File.Exists(Path.Combine(dir,@"runtime\Scripts\python314._pth"));
    var cmd=new TextBox{Bounds=new Rectangle(20,407,640,30),ReadOnly=true};
    var os=new Button{Text=Ui("Windows 语言设置","Windows languages","Windows の言語","Windows 언어"),Bounds=new Rectangle(20,458,200,40)};
    var install=new Button{Text=Ui("安装离线模型","Install model","モデルを導入","모델 설치"),Bounds=new Rectangle(228,458,200,40)};
    var ok=new Button{Text=Ui("应用","Apply","適用","적용"),Bounds=new Rectangle(460,458,200,40)};
    var hint=new Label{Text=Ui("可选模型安装命令需在程序目录运行。可用性以本机检测结果为准。","Run optional install command in the app folder. Model compatibility varies.","アプリのフォルダーでインストールコマンドを実行してください。","앱 폴더에서 설치 명령을 실행하세요."),Bounds=new Rectangle(20,508,645,30)};
    if(bundled)hint.Text=Ui("点击安装离线模型，下载完成后点击应用。","Select Install model for sentence translation, then Apply.","モデルを導入したら、適用を押してください。","설치 후 적용을 누르세요.");
    form.Controls.AddRange(new Control[]{heading,search,list,status,cmd,os,install,ok,hint});
    var all=new List<string>(Cultures.Keys);
    all.Sort((x,y)=>string.Compare(Title(x),Title(y),StringComparison.CurrentCultureIgnoreCase));
    all.Remove(locale);all.Insert(0,locale);
    var keys=new List<string>();
    Dictionary<string,string> d=null,sys=null;
    list.SelectedIndexChanged+=(s,e)=>{
     int i=list.SelectedIndex;ok.Enabled=false;install.Enabled=false;cmd.Clear();status.Text="";
     if(i<0||i>=keys.Count)return;
     string t=keys[i],code=Model(t);
     d=DictionaryFor(t);sys=ResourcesFor(t);
     bool model=Offline.Available(Pack(code));
     string state=model?Ui("已安装","installed","導入済み","설치됨"):code==""?Ui("无模型","not listed","対象外","없음"):Ui("可选安装","optional download","追加可能","설치 가능");
     status.Text=t+"   ·   Windows "+sys.Count+"   ·   "+Ui("词典","Dictionary","辞書","사전")+" "+d.Count+"   ·   "+Ui("离线模型","Model","モデル","모델")+" "+state;
     ok.Enabled=d.Count+sys.Count>0||model;
     if(ok.Enabled&&sys.Count==0&&!model)status.Text+=Environment.NewLine+Ui("仅词典提示，安装模型后可翻译句子。","Dictionary hints only. Sentences require a compatible model.","辞書のみ。文章にはモデルが必要です。","사전만 지원됩니다. 문장 번역에는 모델이 필요합니다.");
     if(!ok.Enabled)status.Text+=Environment.NewLine+Ui("需要 Windows 语言资源、词典或兼容模型才能启用。","Add Windows resources, a dictionary or a compatible model to enable.","言語リソース、辞書またはモデルが必要です。","언어 리소스, 사전 또는 모델이 필요합니다.");
     cmd.Text=code!=""&&!model?(bundled?@".\runtime\Scripts\python.exe -I -B setup_offline.py ":"py -3.14 setup_offline.py ")+code:"words."+t+".txt";
     install.Enabled=code!=""&&!model;
    };
    Action filter=()=>{
     list.BeginUpdate();list.Items.Clear();keys.Clear();
     string q=search.Text.Trim();
     foreach(var t in all){
      var label=Title(t);
      if((label+" "+(Cultures[t]==null?"":Cultures[t].DisplayName)).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)<0)continue;
      keys.Add(t);list.Items.Add(label);
     }
     list.EndUpdate();
     if(keys.Count>0)list.SelectedIndex=0;else{status.Text="No results";cmd.Clear();ok.Enabled=install.Enabled=false;}
    };
    search.TextChanged+=(s,e)=>filter();filter();
    os.Click+=(s,e)=>Process.Start("ms-settings:regionlanguage");
    install.Click+=(s,e)=>{
     if(list.SelectedIndex<0)return;
     string code=Model(keys[list.SelectedIndex]);
     if(code=="")return;
     string question=Ui("下载此语言的翻译模型？首次还会从 PyPI 下载翻译组件。完成后请点击应用。","Download this model from Argos? The first install also downloads translation components from PyPI. Click Apply afterwards.","翻訳モデルをダウンロードしますか？初回は PyPI からもダウンロードします。","번역 모델을 다운로드할까요? 처음에는 PyPI에서도 다운로드합니다.");
     if(MessageBox.Show(form,question+(bundled?"":" Requires Python 3.14 x64."),"LinguaLayer · "+code,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
     try{
      var proc=Process.Start(new ProcessStartInfo(bundled?python:"py.exe",(bundled?"-I -B ":"-3.14 ")+"setup_offline.py "+code){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true});
      install.Text=Ui("正在下载…","Downloading…","ダウンロード中…","다운로드 중…");
      install.Enabled=false;ok.Enabled=false;list.Enabled=false;search.Enabled=false;
      var poll=new System.Windows.Forms.Timer{Interval=400};
      poll.Tick+=(a,b)=>{
       if(!proc.HasExited)return;
       poll.Stop();poll.Dispose();int exit=proc.ExitCode;proc.Dispose();
       if(form.IsDisposed)return;
       install.Text=Ui("安装离线模型","Install model","モデルを導入","모델 설치");
       list.Enabled=true;search.Enabled=true;
       int pos=list.SelectedIndex;list.SelectedIndex=-1;list.SelectedIndex=pos;
       if(exit!=0)MessageBox.Show(form,"Installation failed. Check your connection and disk space, then retry.");
      };
      poll.Start();
     }catch(Exception ex){MessageBox.Show(form,ex.Message+"\n"+cmd.Text);}
    };
    ok.Click+=(s,e)=>{
     if(list.SelectedIndex<0||!ok.Enabled)return;
     string t=keys[list.SelectedIndex];
     File.WriteAllText(Pref,t);
     UseLanguage(t,d,sys);form.Close();
    };
    form.AcceptButton=ok;form.Shown+=(s,e)=>{form.Activate();search.Focus();};form.ShowDialog();
   }
  }finally{dialog=false;}
 }
}
