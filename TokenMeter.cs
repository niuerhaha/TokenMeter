using System.Linq;
using System.Web.Script.Serialization;
using D=System.Collections.Generic.Dictionary<string,object>;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;
class Widget:Window {
 Canvas panel=new Canvas();
 Brush Paint(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 T Put<T>(T element,double x,double y) where T:UIElement{Canvas.SetLeft(element,x);Canvas.SetTop(element,y);panel.Children.Add(element);return element;}
 Border Box(double x,double y,double w,double h,double r,string color){return Put(new Border{Width=w,Height=h,CornerRadius=new CornerRadius(r),Background=Paint(color)},x,y);}
 TextBlock Label(double x,double y,string s,double size,string color,bool bold=false){return Put(new TextBlock{Text=s,FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"),FontSize=size,Foreground=Paint(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal},x,y);}
 TextBlock daily,total,input,output,history,rate;
 Border bar,dot;
 const string white="#FAF9FF",gray="#B6B4CA",accent="#C4ABFF",green="#349A7F";
 const string ink="#392E40",paper="#FFF8E9",pink="#FFB5AD",mint="#AAE5CF",lilac="#D6C6FF",sun="#FFDA79";
 Border Tile(double x,double y,double w,double h,double r,string color){
 Box(x+1,y+3,w,h,r,ink);var b=Box(x,y,w,h,r,color);b.BorderBrush=Paint(ink);b.BorderThickness=new Thickness(1.8);return b;}
 TextBlock Txt(int x,int y,string text,int size,bool strong=false){return Label(x,y,text,size,ink,strong);}
 void Cat(int x,int y,double scale){
 var g=new DrawingGroup();using(var d=g.Open()){
 var pen=new Pen(Paint(ink),2.6){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
 d.DrawGeometry(Paint(sun),pen,Geometry.Parse("M5,27 L7,6 Q8,1 12,4 L26,14 Q35,12 43,14 L57,3 Q61,1 61,7 L64,28 C74,59 -6,59 5,27 Z"));
 d.DrawGeometry(Paint(pink),null,Geometry.Parse("M11,11 L19,17 L10,21 Z M57,10 L49,17 L58,21 Z"));
 foreach(int a in new[]{22,46}){d.DrawEllipse(Paint(ink),null,new Point(a,29),2.4,3.7);d.DrawEllipse(Paint("#F49583"),null,new Point(a==22?15:53,36),5,2.8);}
 d.DrawGeometry(null,pen,Geometry.Parse("M28,35 Q31,40 34,34 Q37,40 40,35 M31,30 L37,30 M34,30 L34,34"));
 d.DrawGeometry(Paint(sun),new Pen(Paint(ink),1.6),Geometry.Parse("M73,4 L76,12 L82,15 L76,18 L73,25 L70,18 L64,15 L70,12 Z"));
 }
 Put(new Image{Source=new DrawingImage(g),Width=80*scale,IsHitTestVisible=false},x,y);}
 void Tap(Border b,Action fn,string color){
 b.Cursor=System.Windows.Input.Cursors.Hand;b.MouseEnter+=delegate{b.Background=Paint(sun);};b.MouseLeave+=delegate{b.Background=Paint(color);};
 b.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;fn();};}
 bool retain;
 string LedgerPath{get{return Path.Combine(home,".tokenmeter","totals-v1.json");}}
 Dictionary<string,long> ledger;
 bool dirty;
 long Lifetime(long current,ref int errors){
 if(!retain)return current;
 try{
 if(ledger==null)ledger=File.Exists(LedgerPath)?json.Deserialize<Dictionary<string,long>>(File.ReadAllText(LedgerPath)):new Dictionary<string,long>();
 foreach(var key in ledger.Keys.Where(x=>!enabled.Contains(x.Split(':')[0])).ToList()){ledger.Remove(key);dirty=true;}
 using(var sha=System.Security.Cryptography.SHA256.Create()){
 foreach(var u in rows){
 if(u.Key==null){
 string id=String.IsNullOrEmpty(u.Id)?u.Fallback:u.Id;
 u.Key=u.Source+":"+Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(u.Agent+"\0"+id)));
 }
 long old;if(!ledger.TryGetValue(u.Key,out old)||old!=u.Total){ledger[u.Key]=u.Total;dirty=true;}
 }}
 if(dirty){
 var tmp=LedgerPath+".tmp";
 File.WriteAllText(tmp,json.Serialize(ledger));
 if(File.Exists(LedgerPath))File.Replace(tmp,LedgerPath,null);else File.Move(tmp,LedgerPath);
 dirty=false;
 }
 return ledger.Values.Sum();
 }catch{errors++;return current;}
 }

 readonly string[] choices={"Codex","Claude Code","DeepSeek Harness","WorkBuddy","Gemini CLI","OpenClaw","Cline","Roo Code","OpenAI Compatible","Custom"};
 readonly HashSet<string> enabled=new HashSet<string>();
 string SettingsPath {get{return Path.Combine(home,".tokenmeter","sources-v1.txt");}}
 bool LoadConsent(){
 enabled.Clear();
 try{
 var lines=File.ReadAllLines(SettingsPath);
 if(lines.Length==0||lines[0]!="TokenMeter-v1")return false;
 retain=lines.Contains("KeepTotals");enabled.UnionWith(lines.Skip(1).Intersect(choices));return true;
 }catch{return false;}}
 void ChooseSources(){
 var dialog=new Window{Title="TokenMeter · 数据来源",Owner=this,Width=466,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Paint(paper),ResizeMode=ResizeMode.NoResize};
 var grid=new StackPanel{Margin=new Thickness(24)};
 dialog.Content=new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=Math.Max(240,SystemParameters.WorkArea.Height-70)};
 grid.Children.Add(new TextBlock{Text="选择允许读取的数据来源",FontSize=20,Foreground=Paint(ink),FontWeight=FontWeights.Bold});
 grid.Children.Add(new TextBlock{Text="仅勾选你有权读取的来源。每 10 秒检查所选目录，包括历史记录。解析时可能在内存中接触对话正文。程序不上传日志。来源选择保存在本机。取消勾选并保存即可停止读取。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,12),Foreground=Paint(ink),FontSize=13});
 var boxes=new List<CheckBox>();
 foreach(var name in choices){
 var caption=name=="Custom"?"自定义事件（.tokenmeter/events）":name=="OpenAI Compatible"?"兼容响应（.tokenmeter/responses）":name;
 var box=new CheckBox{Content=caption,IsChecked=enabled.Contains(name),FontSize=14,Foreground=Paint(ink),Margin=new Thickness(4,4,0,4)};
 boxes.Add(box);grid.Children.Add(box);}
 grid.Children.Add(new TextBlock{Text="独立社区项目，与各厂商无隶属关系。\n未选择时暂停统计。右键组件可随时修改。",Margin=new Thickness(0,12,0,12),Foreground=Paint(ink)});
 var keep=new CheckBox{Content="保留累计用量（日志删除后仍计入）",IsChecked=retain,Margin=new Thickness(4,6,0,5),Foreground=Paint(ink)};
 grid.Children.Add(keep);
 grid.Children.Add(new TextBlock{Text="仅保留来源、请求标识摘要和计数。关闭保留或移除来源并保存，将清除相应累计记录。",FontSize=12,TextWrapping=TextWrapping.Wrap});
 var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
 var none=new Button{Content="全部取消",Padding=new Thickness(12,6,12,6),Background=Paint(white)};
 var save=new Button{Content="保存选择",Padding=new Thickness(16,6,16,6),Margin=new Thickness(12,0,0,0),Background=Paint(sun)};
 buttons.Children.Add(none);buttons.Children.Add(save);grid.Children.Add(buttons);
 none.Click+=delegate{foreach(var b in boxes)b.IsChecked=false;};
 save.Click+=delegate{
 var names=choices.Where((x,i)=>boxes[i].IsChecked==true).ToArray();
 try{Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));File.WriteAllLines(SettingsPath,new[]{"TokenMeter-v1"}.Concat(names).Concat(keep.IsChecked==true?new[]{"KeepTotals"}:new string[0]));}
 catch{MessageBox.Show(dialog,"无法保存设置，原选择未更改。");return;}
 retain=keep.IsChecked==true;ledger=null;dirty=false;
 try{if(!retain&&File.Exists(LedgerPath))File.Delete(LedgerPath);if(File.Exists(LedgerPath+".tmp"))File.Delete(LedgerPath+".tmp");}
 catch{MessageBox.Show(dialog,"累计文件未清除，请检查 .tokenmeter 目录权限。");}
 enabled.Clear();enabled.UnionWith(names);data.Clear();rows.Clear();if(details!=null)details.Close();
 q1.ToolTip=q2.ToolTip=null;dialog.DialogResult=true;};
 dialog.ShowDialog();UpdateStats();}

 Widget(){
 Title="TokenMeter";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;Width=344;Height=507;Left=SystemParameters.WorkArea.Right-Width-14;Top=SystemParameters.WorkArea.Top+16;
 Content=panel;
 Tile(7,5,329,494,24,paper);
 Cat(23,18,.49);Txt(71,18,"TokenMeter",16,true);dot=Box(176,26,8,8,4,green);
 var more=Txt(283,14,"•••",16,true);more.Padding=new Thickness(4);more.Cursor=System.Windows.Input.Cursors.Hand;
 int shiftStart=panel.Children.Count;
 Tile(21,56,300,92,17,lilac);Txt(36,67,"今日用量  /  tokens",12,true);Cat(244,82,.82);
 total=Txt(34,84,"",35,true);
 Tile(21,161,144,60,14,mint);Tile(177,161,144,60,14,pink);
 Txt(34,168,"输入",12,true);Txt(190,168,"输出",12,true);
 input=Txt(34,184,"",18,true);output=Txt(190,184,"",18,true);
 Txt(24,236,"缓存占比",12);rate=Txt(88,234,"",14,true);
 Box(24,257,130,6,3,"#E4DACE");bar=Box(24,257,0,6,3,"#9973DF");
 Txt(181,232,"今日记录",12);daily=Txt(181,247,"",15,true);
 Tile(21,278,300,67,14,"#FFFFFF");Txt(34,284,"Codex 剩余额度",12,true);Txt(218,284,"悬停看重置",11);
 q1=Txt(34,302,"",13,true);q2=Txt(178,302,"",13,true);
 Box(34,326,130,7,3,"#ECE7E1");Box(178,326,130,7,3,"#ECE7E1");
 b1=Box(34,326,0,7,3,"#9973DF");b2=Box(178,326,0,7,3,green);
 var action=Tile(21,358,300,40,13,sun);
 Txt(34,369,"上次",12).IsHitTestVisible=false;recent=Txt(68,367,"",14,true);recent.IsHitTestVisible=false;
 count=Txt(183,367,"",13,true);count.Width=125;count.TextAlignment=TextAlignment.Right;count.IsHitTestVisible=false;
 action.ToolTip="今日记录数 · 查看请求明细";Tap(action,delegate{if(enabled.Count==0)ChooseSources();else ShowDetails();},sun);
 for(int j=shiftStart;j<panel.Children.Count;j++){var elem=panel.Children[j];Canvas.SetTop(elem,Canvas.GetTop(elem)+86);}
 Tile(21,56,300,73,16,"#FFE4A1");Txt(36,64,"累计用量  /  tokens",12,true);
 history=Txt(34,81,"",28,true);
 var menu=new ContextMenu();ContextMenu=menu;
 var settings=new MenuItem{Header="数据来源与隐私…"};settings.Click+=delegate{ChooseSources();};menu.Items.Add(settings);
 var pin=new MenuItem{Header="保持置顶",IsCheckable=true};pin.Click+=delegate{Topmost=pin.IsChecked;};menu.Items.Add(pin);
 var refresh=new MenuItem{Header="立即刷新"};refresh.Click+=delegate{UpdateStats();};menu.Items.Add(refresh);
 var close=new MenuItem{Header="退出"};close.Click+=delegate{Close();};menu.Items.Add(close);
 more.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;menu.PlacementTarget=more;menu.IsOpen=true;};
 MouseLeftButtonDown+=delegate{if(System.Windows.Input.Mouse.LeftButton==System.Windows.Input.MouseButtonState.Pressed)DragMove();};
 var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(10)};timer.Tick+=delegate{UpdateStats();};Loaded+=delegate{if(!LoadConsent())ChooseSources();else UpdateStats();timer.Start();};
 }
 int lastCount,page;long lastTotal;Window details;TextBox filter;Canvas sheet,body;bool today,largest;
 void ButtonAt(int x,int y,int w,string text,string color,Action run){
 var b=Tile(x,y,w,32,11,color);Tap(b,run,color);var t=Txt(x,y+6,text,13,true);t.Width=w;t.TextAlignment=TextAlignment.Center;t.IsHitTestVisible=false;}
 void Filter(){
 var original=panel;panel=body;try{
 body.Children.Clear();var q=filter.Text.Trim();
 var items=rows.Where(x=>(!today||x.Time.Date==DateTime.Today)&&(x.When+" "+(x.Agent=="DeepSeek Harness"?"DSH ":"")+x.Agent+" "+x.Model).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).ToList();
 if(largest)items=items.OrderByDescending(x=>x.Total).ToList();
 int pages=Math.Max(1,(items.Count+3)/4);page=Math.Max(0,Math.Min(page,pages-1));
 long sum=items.Sum(x=>x.Total),inc=items.Sum(x=>x.Input),cached=items.Sum(x=>x.Cached);
 string[] names={"用量合计  /  tokens","请求记录","平均每次  /  tokens","缓存输入占比"};
 string[] values={sum.ToString("N0"),items.Count.ToString("N0"),items.Count==0?"—":(sum/(double)items.Count).ToString("N0"),inc==0?"—":((double)cached/inc).ToString("0.0%")};
 for(int j=0;j<4;j++){int x=26+j*198;Tile(x,71,186,76,15,new[]{lilac,sun,pink,mint}[j]);Txt(x+14,81,names[j],12,true);Txt(x+13,100,values[j],values[j].Length>11?19:24,true);}
 ButtonAt(472,167,87,"全部",today?"White":lilac,delegate{today=false;page=0;Filter();});
 ButtonAt(569,167,87,"今天",today?lilac:"White",delegate{today=true;page=0;Filter();});
 ButtonAt(666,167,140,largest?"消耗最高 ↓":"最新优先 ↓",sun,delegate{largest=!largest;page=0;Filter();});
 int y=217;
 foreach(var u in items.Skip(page*4).Take(4)){
 var bg=Tile(26,y,780,81,16,"White");
 Box(41,y+15,75,51,12,u.Agent=="Codex"?lilac:mint);
 var a=Txt(41,y+20,u.Agent=="DeepSeek Harness"?"DSH":u.Agent,12,true);a.Width=75;a.TextAlignment=TextAlignment.Center;a.TextTrimming=TextTrimming.CharacterEllipsis;a.ToolTip=u.Agent;
 var date=Txt(41,y+40,u.Time.ToString("MM / dd"),11);date.Width=75;date.TextAlignment=TextAlignment.Center;date.ToolTip=u.When;
 var m=Txt(131,y+14,u.Model,15,true);m.Width=190;m.TextTrimming=TextTrimming.CharacterEllipsis;m.ToolTip=u.Model;
 Txt(131,y+40,u.Time.ToString("HH:mm:ss"),13).ToolTip=u.When;
 int k=0;foreach(long v in new[]{u.Input,u.Cached,u.Output}){int x=323+k*107;Txt(x,y+14,new[]{"输入","其中缓存","输出"}[k],12);Txt(x,y+36,v.ToString("N0"),v>99999999?13:16,true);k++;}
 Box(640,y+11,151,59,12,"#FFF0C6");var num=Txt(645,y+16,u.Total.ToString("N0"),u.Total>99999999?16:21,true);num.Width=141;num.TextAlignment=TextAlignment.Center;
 var unit=Txt(645,y+45,"tokens",11,true);unit.Width=141;unit.TextAlignment=TextAlignment.Center;
 y+=93;}
 if(items.Count==0){Cat(375,303,1);Txt(313,377,"没找到记录，试试其他关键词",15,true);}
 Txt(28,605,"输入已含缓存  ·  每条对应一次用量更新",12);
 ButtonAt(528,595,87,"上一页",page==0?"#E7E1D9":"White",delegate{page--;Filter();});
 var pos=Txt(615,602,(page+1)+" / "+pages,13,true);pos.Width=104;pos.TextAlignment=TextAlignment.Center;
 ButtonAt(719,595,87,"下一页",page+1==pages?"#E7E1D9":"White",delegate{page++;Filter();});
 }finally{panel=original;}}
 void BuildSheet(){
 var original=panel;sheet=panel=new Canvas{Width=836,Height=656};page=0;
 Tile(6,5,822,641,24,paper);Cat(26,18,.78);Txt(103,21,"请求明细",22,true);Txt(207,29,"TokenMeter",14,true);
 ButtonAt(761,19,45,"×",pink,delegate{details.Close();});
 body=Put(new Canvas(),0,0);
 Tile(26,167,434,32,11,"White");Txt(40,173,"搜索",13,true);
 filter=Put(new TextBox{Width=356,Height=25,FontSize=14,Background=Brushes.Transparent,Foreground=Paint(ink),BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,ToolTip="按模型、Agent 或日期搜索"},85,171);
 var hint=Txt(87,174,"模型、Agent 或日期（yyyy-MM-dd）",12);hint.Opacity=.56;hint.IsHitTestVisible=false;
 panel=original;filter.TextChanged+=delegate{hint.Visibility=filter.Text==""?Visibility.Visible:Visibility.Hidden;page=0;Filter();};Filter();
 sheet.MouseWheel+=(s,e)=>{page+=e.Delta<0?1:-1;Filter();};
 sheet.MouseLeftButtonDown+=(s,e)=>{if(e.GetPosition(sheet).Y<65)details.DragMove();};}
 void ShowDetails(){
 if(details!=null){details.Activate();return;}
 BuildSheet();double scale=Math.Min(1,Math.Min(SystemParameters.WorkArea.Height/656,SystemParameters.WorkArea.Width/836));
 details=new Window{Title="TokenMeter  /  请求明细",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Width=836*scale,Height=656*scale,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.CenterScreen,Owner=this,Content=new Viewbox{Child=sheet}};
 details.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)details.Close();};
 details.Closed+=delegate{details=null;filter=null;sheet=body=null;};details.Show();}
 class Usage {
 public DateTime Time{get;set;} public string Agent{get;set;} public string Model{get;set;}
 public long Input{get;set;} public long Output{get;set;} public long Cached{get;set;}
 public long Total{get{return Input+Output;}} public string Id,Source,Fallback,Key;
 public string When{get{return Time.ToString("yyyy-MM-dd HH:mm:ss");}}
 }
 class Entry {public long stamp;public List<Usage> rows=new List<Usage>();public DateTime updated;public D limits;public int bad;}
 Dictionary<string,Entry> data=new Dictionary<string,Entry>();
 List<Usage> rows=new List<Usage>();
 JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=33554432};
 static object Get(D d,string key){object v;return d!=null&&d.TryGetValue(key,out v)?v:null;}
 static D Obj(D d,string key){return Get(d,key) as D;}
 static string Str(D d,string key){return Convert.ToString(Get(d,key));}
 static long N(D d,string key){return Convert.ToInt64(Get(d,key));}
 Entry Read(string path,long stamp,int kind){
 var a=new Entry{stamp=stamp};long i=0,o=0,c=0;string model="—";
 using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
 using(var reader=new StreamReader(stream)){
 string line;while((line=reader.ReadLine())!=null){
 if(kind==0&&!Regex.IsMatch(line.Substring(0,Math.Min(200,line.Length)),"^.{0,110}\"type\"\\s*:\\s*\"(turn_context|event_msg)\"") )continue;
 if(kind==0&&!line.Contains("turn_context")&&!line.Contains("token_count"))continue;
 if(kind==1&&!line.Contains("\"usage\""))continue;
 try{
 var d=json.Deserialize<D>(line);var p=Obj(d,"payload");
 if(kind==0&&Str(d,"type")=="turn_context"){model=Str(p,"model");continue;}
 DateTime t;if(!DateTime.TryParse(Str(d,"timestamp"),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out t)){a.bad++;continue;}
 t=t.ToLocalTime();var u=new Usage{Time=t,Model=model,Agent="Codex"};
 if(kind==0){
 if(Str(p,"type")!="token_count")continue;
 var lim=Obj(p,"rate_limits");
 if(Str(lim,"limit_id")=="codex"&&Obj(lim,"primary")!=null&&t>=a.updated){a.updated=t;a.limits=lim;}
 var v=Obj(Obj(p,"info"),"total_token_usage");if(v==null)continue;
 long ni=N(v,"input_tokens"),no=N(v,"output_tokens"),nc=N(v,"cached_input_tokens");
 bool reset=ni<i||no<o;
 u.Input=reset?ni:ni-i;u.Output=reset?no:no-o;u.Cached=reset?nc:Math.Max(0,nc-c);
 i=ni;o=no;c=nc;
 }else if(kind==1){
 var msg=Obj(d,"message");var v=Obj(msg,"usage");
 if(Str(d,"type")!="assistant"||v==null||Str(msg,"model")=="<synthetic>")continue;
 u.Agent="Claude Code";u.Model=Str(msg,"model");u.Id=Str(msg,"id");
 u.Cached=N(v,"cache_read_input_tokens");u.Input=N(v,"input_tokens")+u.Cached+N(v,"cache_creation_input_tokens");u.Output=N(v,"output_tokens");
 }else{
 u.Agent=Str(d,"agent");u.Model=Str(d,"model");u.Id=Str(d,"id");
 u.Input=N(d,"input_tokens");u.Output=N(d,"output_tokens");u.Cached=N(d,"cached_input_tokens");
 if(u.Agent==""||u.Model==""||u.Id==""||u.Agent=="Codex"||u.Agent=="Claude Code"||u.Input<0||u.Output<0||u.Cached<0||u.Cached>u.Input||Get(d,"input_tokens")==null||Get(d,"output_tokens")==null){a.bad++;continue;}
 }
 u.Source=kind==0?"Codex":kind==1?"Claude Code":"Custom";
 u.Fallback=Path.GetFileName(path)+"|"+t.ToUniversalTime().Ticks+"|"+a.rows.Count;
 if(u.Total>0)a.rows.Add(u);
 }catch{a.bad++;}
 }}return a;}
 string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
 TextBlock recent,q1,q2,count;
 Border b1,b2;
 void Quota(D v,TextBlock label,Border fill,DateTime snapshot){
 label.Text="暂无数据";fill.Width=0;
 if(Get(v,"used_percent")==null||N(v,"resets_at")==0)return;
 var end=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(N(v,"resets_at")).ToLocalTime();
 if(end<=DateTime.Now){label.Text="待更新";return;}
 double left=Math.Min(100,Math.Max(0,100-Convert.ToDouble(Get(v,"used_percent"))));
 long minutes=N(v,"window_minutes");
 label.Text=(minutes%1440==0?minutes/1440+" 天":minutes%60==0?minutes/60+" 小时":minutes+" 分钟")+"   "+left.ToString("0.#")+"%";
 fill.Width=130*left/100;
 label.ToolTip="重置 "+end.ToString("MM-dd HH:mm")+"  ·  快照 "+snapshot.ToString("MM-dd HH:mm");
 }
 void Extra(List<Usage> all,HashSet<string> paths,ref int errors){
 var files=new List<string[]>();var stamps=new List<long>();var cache=new List<Entry>();
 string[,] sources={{".dsh/sessions","session*.jsonl.zstd","DeepSeek Harness"},{".dsh/sessions","session*.jsonl","DeepSeek Harness"},{".workbuddy/projects","*.jsonl","WorkBuddy"},{".gemini/tmp","session-*.json","Gemini CLI"},{".openclaw/agents","*.jsonl","OpenClaw"},{".cline/data/tasks","ui_messages.json","Cline"},{"AppData/Roaming/Code/User/globalStorage/saoudrizwan.claude-dev/tasks","ui_messages.json","Cline"},{"AppData/Roaming/Code/User/globalStorage/rooveterinaryinc.roo-cline/tasks","ui_messages.json","Roo Code"},{".tokenmeter/responses","*.jsonl","OpenAI Compatible"}};
 for(int k=0;k<sources.GetLength(0);k++){
 if(!enabled.Contains(sources[k,2]))continue;
 var root=Path.Combine(home,sources[k,0]);if(!Directory.Exists(root))continue;
 try{foreach(string path in Directory.EnumerateFiles(root,sources[k,1],SearchOption.AllDirectories)){
 paths.Add(path);long stamp=File.GetLastWriteTimeUtc(path).Ticks;
 Entry e;
 if(data.TryGetValue(path,out e)&&e.stamp==stamp){all.AddRange(e.rows);continue;}
 files.Add(new[]{path,sources[k,2]});stamps.Add(stamp);cache.Add(new Entry());
 }}catch{errors++;}}
 if(files.Count==0)return;
 try{
 string python=null;
 foreach(var hive in new[]{Microsoft.Win32.Registry.CurrentUser,Microsoft.Win32.Registry.LocalMachine}){
 using(var core=hive.OpenSubKey(@"Software\Python\PythonCore")){
 if(core==null)continue;
 foreach(var name in core.GetSubKeyNames().OrderByDescending(x=>x)){
 using(var key=core.OpenSubKey(name+@"\InstallPath")){
 if(key==null)continue;var exe=key.GetValue("ExecutablePath") as string;
 if(File.Exists(exe)){if(python==null)python=exe;if(Directory.Exists(Path.Combine(Path.GetDirectoryName(exe),"Lib","site-packages","zstandard"))){python=exe;break;}}
 }}}
 if(python!=null)break;}
 if(python==null)throw new Exception();
 var start=new System.Diagnostics.ProcessStartInfo(python,"-I -B -"){UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,CreateNoWindow=true};
 using(var proc=System.Diagnostics.Process.Start(start)){
 using(var script=new StreamReader(typeof(Widget).Assembly.GetManifestResourceStream("readers.py"))){
 proc.StandardInput.WriteLine(script.ReadToEnd());}
 proc.StandardInput.WriteLine("collect('"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json.Serialize(files)))+"')");
 proc.StandardInput.Close();
 string line;while((line=proc.StandardOutput.ReadLine())!=null){
 var d=json.Deserialize<D>(line);int j=(int)N(d,"index");var e=cache[j];
 if(Get(d,"done")!=null){e.stamp=stamps[j];data[files[j][0]]=e;continue;}
 if(Get(d,"error")!=null)continue;
 var t=DateTime.Parse(Str(d,"time"),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind).ToLocalTime();
 e.rows.Add(new Usage{Source=files[j][1],Time=t,Model=Str(d,"model"),Agent=files[j][1],Id=Str(d,"id"),Input=N(d,"i"),Output=N(d,"o"),Cached=N(d,"c")});
 }}
 }catch{errors++;}
 for(int j=0;j<files.Count;j++){
 Entry e=cache[j];if(e.stamp==0){errors++;Entry previous;if(data.TryGetValue(files[j][0],out previous)&&previous.rows.Count>e.rows.Count)e=previous;}
 all.AddRange(e.rows);}
 }

 void UpdateStats(){
 try{
 long i=0,o=0,c=0,h=0;int errors=0;
 var paths=new HashSet<string>();var latest=new Entry();var all=new List<Usage>();
 string[] roots={".codex/sessions",".codex/archived_sessions",".claude/projects",".tokenmeter/events"};
 for(int k=0;k<roots.Length;k++){
 if(!enabled.Contains(k<2?"Codex":k==2?"Claude Code":"Custom"))continue;
 string root=Path.Combine(home,roots[k]);if(!Directory.Exists(root))continue;
 foreach(string p in Directory.EnumerateFiles(root,k<2?"rollout-*.jsonl":"*.jsonl",SearchOption.AllDirectories)){
 if(!paths.Add(k<2?Path.GetFileName(p):p))continue;
 try{long stamp=File.GetLastWriteTimeUtc(p).Ticks;Entry a;
 if(!data.TryGetValue(p,out a)||a.stamp!=stamp)data[p]=a=Read(p,stamp,Math.Max(0,k-1));
 all.AddRange(a.rows);errors+=a.bad;if(a.updated>latest.updated)latest=a;
 }catch{errors++;}
 }}
 Extra(all,paths,ref errors);var ids=new HashSet<string>();rows=all.OrderByDescending(x=>x.Time).Where(x=>String.IsNullOrEmpty(x.Id)||ids.Add(x.Agent+"\0"+x.Id)).ToList();
 int n=0;foreach(var u in rows){h+=u.Total;if(u.Time.Date==DateTime.Today){i+=u.Input;o+=u.Output;c+=u.Cached;n++;}}
 recent.Text=rows.Count==0?"—":rows[0].Total.ToString("N0")+" tokens";
 count.Text=n.ToString("N0")+" 次 · 明细 ›";
 Quota(Obj(latest.limits,"primary"),q1,b1,latest.updated);Quota(Obj(latest.limits,"secondary"),q2,b2,latest.updated);
 if(enabled.Count==0){recent.Text="未启用";count.Text="选择来源 ›";total.Text="已暂停";total.FontSize=26;}
 if(filter!=null && (lastCount!=rows.Count || lastTotal!=h))Filter();lastCount=rows.Count;lastTotal=h;
 total.Text=(i+o).ToString("N0"); total.FontSize=total.Text.Length>11?23:total.Text.Length>9?28:35;
 input.Text=i.ToString("N0");output.Text=o.ToString("N0");daily.Text=n.ToString("N0")+" 次";
 history.Text=Lifetime(h,ref errors).ToString("N0");history.FontSize=history.Text.Length>14?21:28;
 history.ToolTip=retain?"已开启本地累计 · 明细只显示现存日志":"已授权来源的现存日志合计 · 可在数据来源中开启保留";
 if(enabled.Count==0){total.Text="已暂停";total.FontSize=26;history.Text="—";}
 double fraction=i>0?Math.Min(1,(double)c/i):0;
 rate.Text=fraction.ToString("0.0%");bar.Width=130*fraction;
 rate.ToolTip="缓存输入  "+c.ToString("N0")+" tokens";
 dot.Background=Paint(errors>0||paths.Count==0?"#FFBB78":green);
 if(enabled.Count==0){dot.ToolTip="已暂停 · 右键选择数据来源";dot.Background=Paint(gray);return;}
 dot.ToolTip=DateTime.Now.ToString("HH:mm:ss")+(errors>0?" 部分记录读取失败":paths.Count==0?" 未找到记录":" 已更新 · 每 10 秒刷新");
 }catch{dot.Background=Paint("#FFBB78");dot.ToolTip="读取失败，稍后重试";}}
 [STAThread]static void Main(string[] args){bool first;using(var m=new System.Threading.Mutex(true,args.Length>0?Guid.NewGuid().ToString():"TokenMeterDesktopV3",out first)){if(!first)return;
 var w=new Widget();if(args.Length>1)w.home=args[1];if(args.Length>0)w.LoadConsent();if(args.Length==1&&args[0].EndsWith(".stats")){w.UpdateStats();File.WriteAllLines(args[0],w.rows.GroupBy(x=>x.Agent).Select(g=>g.Key+" "+g.Count()+" "+g.Sum(v=>v.Total)).Concat(new[]{w.dot.ToolTip.ToString()}));return;}if(args.Length==3 && args[2]=="--refresh-test"){w.UpdateStats();File.WriteAllText(args[0],w.rows.Count.ToString());for(int j=0;j<100&&!File.Exists(args[0]+".ready");j++)System.Threading.Thread.Sleep(100);w.UpdateStats();w.UpdateStats();File.AppendAllText(args[0],"|"+w.rows.Count+"|"+w.rows.Sum(x=>x.Total)+"|"+w.rows.Sum(x=>x.Cached));return;}if(args.Length==3 && args[2]=="--lifetime"){w.UpdateStats();File.WriteAllText(args[0],w.history.Text);return;}if(args.Length==3 && args[2]=="--test"){w.UpdateStats();File.WriteAllText(args[0],w.rows.Count+"|"+w.rows.Sum(x=>x.Total)+"|"+w.rows.Sum(x=>x.Cached)+"|"+w.q1.Text+"|"+(w.rows.Count==0?"":w.rows.First().Model));return;}if(args.Length>0){w.UpdateStats();if(args[0].EndsWith("cards.png")){w.BuildSheet();w.panel=w.sheet;}int width=w.sheet==null?344:836,height=w.sheet==null?507:656;w.panel.Measure(new Size(width,height));w.panel.Arrange(new Rect(0,0,width,height));w.panel.UpdateLayout();var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(w.panel);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var file=File.Create(args[0]))png.Save(file);return;}
 new Application().Run(w);}}
}
