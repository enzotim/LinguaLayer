using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;

static class Offline {
 static readonly object gate=new object();
 static readonly Dictionary<string,string> cache=new Dictionary<string,string>();
 static readonly Queue<string> queue=new Queue<string>();
 static readonly HashSet<string> pending=new HashSet<string>();
 static Process worker;
 static bool running;
 static readonly string python=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"runtime\Scripts\python.exe");
 static string lang="",folder="",workerLang="";
 public static bool Available(string pack){
  var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,pack);
  return pack!=""&&File.Exists(python)&&File.Exists(Path.Combine(path,"model","model.bin"))&&File.Exists(Path.Combine(path,"sentencepiece.model"));
 }
 public static bool Installed {get{return Available(folder);}}
 public static void Select(string code,string pack){
  lock(gate){Clear();lang=code;folder=pack;failed=false;enabled=Installed;}
 }
 public static volatile bool enabled=true;
 public static volatile bool failed;
 static int epoch;
 public static void Clear(){
  lock(gate){epoch++;queue.Clear();pending.Clear();cache.Clear();}
 }
 public static string Lookup(string text){
  if(!enabled||text.Length<2||text.Length>600||!Regex.IsMatch(text,"[A-Za-z]{2}") ||
     Regex.IsMatch(text,@"[\u3400-\u9fff@{}\\]|://|www\.|\d{5,}|\S{42}"))return null;
  lock(gate){
   string cn;
   if(cache.TryGetValue(text,out cn))return cn;
   if(pending.Count<100 && pending.Add(text))queue.Enqueue(text);
   if(!running&&queue.Count>0){running=true;ThreadPool.QueueUserWorkItem(_=>Run());}
   return null;
  }
 }
 static void Run(){
  while(true){
   var batch=new List<string>();int version;string code;
   lock(gate){
    if(queue.Count==0){running=false;return;}
    version=epoch;code=lang;
    while(queue.Count>0&&batch.Count<8)batch.Add(queue.Dequeue());
   }
   try{
    if(worker!=null && workerLang!=code){
     worker.StandardInput.Close();worker.Dispose();worker=null;
    }
    if(worker==null||worker.HasExited){
     workerLang=code;
     var psi=new ProcessStartInfo(python,"-I -B -u \""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"translate.py")+"\" "+code){
      CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true};
     worker=Process.Start(psi);
    }
    worker.StandardInput.WriteLine(string.Join(" ",batch.ConvertAll(x=>Convert.ToBase64String(Encoding.UTF8.GetBytes(x)))));
    var task=worker.StandardOutput.ReadLineAsync();
    if(!task.Wait(20000)||task.Result==null)throw new IOException();
    var result=task.Result.Split(' ');
    if(result.Length!=batch.Count)throw new IOException();
    lock(gate){
     if(version!=epoch)continue;
     if(cache.Count>750)cache.Clear();
     for(int i=0;i<result.Length;i++){
      var cn=result[i]=="-"?"":Encoding.UTF8.GetString(Convert.FromBase64String(result[i]));
      cn=Regex.Replace(cn,@"\s+([。！？,，.])","$1");
      cache[batch[i]]=cn.Length<=260&&Regex.IsMatch(cn,@"\p{L}")&&!string.Equals(cn,batch[i],StringComparison.OrdinalIgnoreCase)?cn:null;
      pending.Remove(batch[i]);
     }
     failed=false;
    }
   }catch{
    lock(gate){if(version==epoch){failed=true;Clear();}}
    try{if(worker!=null&&!worker.HasExited)worker.Kill();}catch{}
    worker=null;Thread.Sleep(1000);
   }
  }
 }
}
