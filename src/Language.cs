using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

partial class Pod {
 // The original Chinese keys also appear in saved genre overrides.
 // Translate at display time so switching language never changes the current queue.
 static readonly Dictionary<string,string> English = new Dictionary<string,string>{
  {"音乐风格","Genres"},{"国家/地区","Countries"},{"语言","Languages"},{"全部电台","All Stations"},{"搜索电台","Search"},
  {"我的收藏","Favorites"},{"随机漫游","Shuffle"},{"正在播放","Now Playing"},
  {"搜索","Search"},{"选择电台","Tune in"},{"更改分类","Edit Genre"},
  {"无结果","No results"},{"输入台名","Type a name"},{"暂无收藏","No favorites"},{"已收藏","Saved"},{"收藏","Save"},
  {"就绪","Ready"},{"连接中","Tuning"},{"缓冲中","Buffering"},{"直播中","Live"},
  {"已停止","Stopped"},{"无法连接 · 点击重试","Retry"},{"播放失败 · 点击重试","Retry"},
  {"请检查 Windows 媒体组件","Check WMP"},
  {"爵士","Jazz"},{"古典","Classical"},{"低保真","Lo-fi"},{"氛围","Ambient"},
  {"轻松","Chillout"},{"蓝调","Blues"},{"嘻哈","Hip-hop"},{"灵魂与 R&B","Soul & R&B"},
  {"金属","Metal"},{"独立与另类","Indie & Alt"},{"摇滚","Rock"},{"浩室","House"},
  {"电子","Electronic"},{"乡村","Country"},{"民谣","Folk"},{"雷鬼","Reggae"},
  {"拉丁","Latin"},{"影视与游戏","Soundtracks"},{"日韩流行","J/K-pop"},{"华语流行","C-pop"},
  {"复古金曲","Oldies"},{"世界音乐","World"},{"节日","Holiday"},{"流行","Pop"},
  {"福音与宗教","Faith"},{"资讯与谈话","News & Talk"},{"综合音乐","Variety"},
  {"其他 · 待标注","Unclassified"}
 };
 bool chinese;
 readonly ToolStripMenuItem enItem=new ToolStripMenuItem("English");
 readonly ToolStripMenuItem zhItem=new ToolStripMenuItem("简体中文");
 string L(string key){
  StationGroup group;
  if(groupNames.TryGetValue(key,out group))return chinese?group.ChineseName:group.EnglishName;
  string value;
  return !chinese && English.TryGetValue(key,out value)?value:key;
 }
 string LanguageFile { get {return Path.Combine(folder,"language.txt");} }
 void LoadPreferences(){
  if(smoke)folder=Path.Combine(Environment.CurrentDirectory,"smoke-profile");
  try{
   chinese=File.Exists(LanguageFile)&&File.ReadAllText(LanguageFile).Trim()=="zh-CN";
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void ChooseLanguage(bool zh){
  try{
   Directory.CreateDirectory(folder);
   File.WriteAllText(LanguageFile,zh?"zh-CN":"en");
  }catch(Exception ex){
   MessageBox.Show((zh?"无法保存语言设置。":"Could not save language. ")+ex.Message,"radioPod");
   return;
  }
  chinese=zh;
  UpdateLanguage();
  tip.SetToolTip(this,"");
  Invalidate();
 }
 Action UpdateLanguage;
}
