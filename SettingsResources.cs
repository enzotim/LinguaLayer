using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

// Read only matching, single-map PRI2 language pairs. Never join by string order.
class SettingsResources {
 readonly byte[] bytes;
 readonly int values,count,data,small,large,start;
 int U16(int p){return BitConverter.ToUInt16(bytes,p);}
 int I32(int p){return BitConverter.ToInt32(bytes,p);}
 void Require(bool valid){if(!valid)throw new InvalidDataException();}
 SettingsResources(string path){
  bytes=File.ReadAllBytes(path);
  Require(Encoding.ASCII.GetString(bytes,0,8)=="mrm_pri2" && U16(24)==5);
  int map=I32(20)+I32(I32(16)+3*32+24);
  data=I32(20)+I32(I32(16)+4*32+24);
  Require(Encoding.ASCII.GetString(bytes,map,15)=="[mrm_res_map2_]" && Encoding.ASCII.GetString(bytes,data,14)=="[mrm_dataitem]");
  count=I32(map+52);
  Require(count>0 && count<65536 && map+I32(map+24)==data);
  values=data-8-count*8;
  small=U16(data+36);large=U16(data+38);
  start=data+44+4*small+8*large;
  Require(values>map+32 && start+I32(data+40)<=bytes.Length);
 }
 string Read(int i){
  int p=values+i*8,index=U16(p+4);
  if(bytes[p]!=1 || U16(p+2)!=0 || U16(p+6)!=4 || index>=small+large)return null;
  int table=data+44+4*index,off,len;
  if(index<small){off=U16(table);len=U16(table+2);}
  else{table+=4*(index-small);off=I32(table);len=I32(table+4);}
  if(len<2 || len>1100 || off<0 || off+len>I32(data+40))return null;
  int kind=bytes[p+1];
  if(kind!=0 && kind!=3 && kind!=4)return null;
  return (kind==0?Encoding.Unicode:Encoding.UTF8).GetString(bytes,start+off,len).TrimEnd('\0').Trim();
 }
 public static Dictionary<string,string> Load(Func<string,string> normalize,string tag){
  var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  var conflicts=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string id in new[]{"Windows.UI.SettingsAppThreshold","Windows.UI.SettingsHandlers-nt","Windows.UI.SettingsAdminFlowUIThreshold"}){
   try{
    string prefix=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"SystemResources",id,"pris",id+".");
    var en=new SettingsResources(prefix+"en-US.pri");
    var target=new SettingsResources(prefix+tag+".pri");
    if(en.values!=target.values||en.count!=target.count)continue;
    // Require identical schema, key ranges and candidate indices in both languages.
    int schema=en.I32(20)+en.I32(en.I32(16)+2*32+24);
    for(int k=schema;k<en.values;k++)en.Require(en.bytes[k]==target.bytes[k]);
    for(int i=0;i<en.count;i++){
     var a=en.Read(i);var b=target.Read(i);
     if(a==null||b==null||a.Length<2||a.Length>320||b.Length>110||
        !Regex.IsMatch(a,"[A-Za-z]")||string.Equals(a,b,StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(b,@"\p{L}")||
        Regex.IsMatch(a+b,@"[\x00%{}<>�]|://"))continue;
     string key=normalize(a),old;
     if(result.TryGetValue(key,out old)&&old!=b)conflicts.Add(key);
     else result[key]=b;
    }
   }catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
  }
  foreach(string k in conflicts)result.Remove(k);
  return result;
 }
}
