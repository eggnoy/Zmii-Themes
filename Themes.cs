using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Security.Cryptography;

[assembly: AssemblyTitle("Zmii Темы")]
[assembly: AssemblyVersion("0.1.0.0")]
namespace ZmiiThemes {
 public sealed class Theme {
  public string Name {get;set;}="Моя тема";
  public string[] Colors {get;set;}
  public string Picture {get;set;}="";
  public int Fit {get;set;}=0;
  public int Anchor {get;set;}=4;
  public int[] Strength {get;set;}=new[]{22,0,0,0};
  public int Window {get;set;}=100;
  public int Tree {get;set;}=237;
  public int Console {get;set;}=199;
  public static readonly string[] Roles={"Ink","Side","Deep","Text","Soft","Mint","Pink","Blue","Gold","Red"};
  public static readonly string[] Labels={"Редактор","Панели","Консоль","Текст","Подписи","Акцент и строки","Команды","Функции","Числа","Ошибки"};
  public static Color Hex(string s)=>ColorTranslator.FromHtml("#"+s);
  public Color At(int i)=>Hex(Colors[i]);
  public static Color Mix(Color a,Color b,int amount){
   int L(int x,int y)=>(x*(100-amount)+y*amount+50)/100;
   return Color.FromArgb(L(a.R,b.R),L(a.G,b.G),L(a.B,b.B));
  }
  static Theme Make(string name,string colors)=>new Theme{Name=name,Colors=colors.Split(' ')};
  public static readonly Theme[] Sets={
   Make("Графит","181C25 1D222C 12151C E2E9F5 ACB8CC 68E2BE DD9FFF 7BBBFF FFC985 FF8E91"),
   Make("Полярная ночь","0D1B30 122642 091425 DEECFF 98B4D7 59D6FA BFAFFF 79ACFF F6CD80 FF8FA2"),
   Make("Ирис","20192E 2B223E 171221 F0E9FE BFB1D6 C49AFF FF98C7 83C8FF F6CC87 FF858C"),
   Make("Хвоя","10251F 18332C 0B1C18 E2F4EB 9FBEAF 82E2AC E2B4FE 69DADD F1D183 FF958B"),
   Make("Янтарь","271D1B 342623 1B1414 F9EEE6 CEB1A1 FFB774 F599AD 92D4E5 FCDF8D FF9183"),
   Make("Фарфор","F8F9FD EBF0F7 E0E8F3 212B40 4C607B 026E66 8639A0 1454A4 92540F B82842")
  };
  public Dictionary<string,Color> Palette(){
   var p=Roles.Select((s,i)=>new {s,i}).ToDictionary(k=>k.s,k=>At(k.i));
   if(Colors.SequenceEqual(Sets[0].Colors)){
    p["Edge"]=Hex("333A48");p["Wash"]=Hex("24343C");p["Hover"]=Hex("2F3644");
    p["Faint"]=Hex("8592A6");p["Bar"]=Hex("262D3A");
   }else{
    p["Edge"]=Mix(At(1),At(3),18);p["Wash"]=Mix(At(1),At(5),15);
    p["Hover"]=Mix(At(1),At(3),10);p["Faint"]=Mix(At(1),At(4),82);
    p["Bar"]=Mix(At(1),At(3),6);
   }
   return p;
  }
  public Theme Copy(){
   var t=(Theme)MemberwiseClone();t.Colors=(string[])Colors.Clone();t.Strength=(int[])Strength.Clone();return t;
  }
  public bool Valid()=>!String.IsNullOrWhiteSpace(Name)&&Name.Length<=40&&Colors?.Length==10&&
   Colors.All(s=>s!=null&&Regex.IsMatch(s,@"\A[0-9a-fA-F]{6}\z"))&&Strength?.Length==4&&Strength.All(v=>v>=0&&v<=100)&&
   Window>=65&&Window<=100&&Tree>=-360&&Tree<=360&&Math.Abs(Tree)>=175&&Console>=-390&&Console<=390&&Math.Abs(Console)>=140&&
   Fit>=0&&Fit<5&&Anchor>=0&&Anchor<9&&Picture!=null&&Regex.IsMatch(Picture,@"\A(?:[0-9a-f]{64}\.png)?\z");
  public override string ToString()=>Name;
 }
 public sealed class Collection {
  public Theme Current {get;set;}=Theme.Sets[0].Copy();
  public List<Theme> Saved {get;set;}=new List<Theme>();
  internal static Collection Read(string dir){
   var f=Path.Combine(dir,"themes.json");
   if(!File.Exists(f))return new Collection();
   if(new FileInfo(f).Length>1048576)throw new InvalidDataException("Слишком большой файл настроек.");
   var c=new JavaScriptSerializer().Deserialize<Collection>(File.ReadAllText(f));
   if(c?.Current==null||!c.Current.Valid()||c.Saved==null||c.Saved.Any(t=>t==null||!t.Valid()))
    throw new InvalidDataException("Проверь настройки тем.");
   return c;
  }
  internal void Save(string dir){
   Directory.CreateDirectory(dir);string f=Path.Combine(dir,"themes.json"),tmp=f+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    string json=new JavaScriptSerializer().Serialize(this);
    if(Encoding.UTF8.GetByteCount(json)>1048576)throw new IOException("Слишком много сохранённых тем.");
    File.WriteAllText(tmp,json,new UTF8Encoding(false));
    if(File.Exists(f))File.Replace(tmp,f,null);else File.Move(tmp,f);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
 internal static class Artwork {
  internal static Bitmap Load(string file){
   var f=new FileInfo(file);
   if(!f.Exists||f.Length>32*1024*1024)throw new InvalidDataException("Выбери PNG, JPEG или BMP размером до 32 МБ.");
   using(var stream=f.OpenRead())
   using(var image=Image.FromStream(stream,true,false)){
    var fmt=image.RawFormat.Guid;
    if((fmt!=ImageFormat.Png.Guid&&fmt!=ImageFormat.Jpeg.Guid&&fmt!=ImageFormat.Bmp.Guid)||(long)image.Width*image.Height>40000000)
     throw new InvalidDataException("Нужен PNG, JPEG или BMP до 40 мегапикселей.");
    double scale=Math.Min(1.0,2560.0/Math.Max(image.Width,image.Height));
    var dest=new Bitmap(Math.Max(1,(int)(image.Width*scale)),Math.Max(1,(int)(image.Height*scale)),PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(dest)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(image,new Rectangle(0,0,dest.Width,dest.Height));
    }
    return dest;
   }
  }
  internal static string Store(string dir,Bitmap b){
   Directory.CreateDirectory(dir);
   using(var stream=new MemoryStream())using(var sha=SHA256.Create()){
    b.Save(stream,ImageFormat.Png);
    var data=stream.ToArray();
    string key=BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant()+".png";
    var file=Path.Combine(dir,key);
    if(!File.Exists(file))File.WriteAllBytes(file,data);
    return key;
   }
  }
  internal static void Draw(Graphics g,Rectangle bounds,Bitmap b,Theme theme,int area,float unit=1){
   if(b==null||theme.Strength[area]==0||bounds.Width<=0||bounds.Height<=0)return;
   var save=g.Save();g.SetClip(bounds,CombineMode.Intersect);
   g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.PixelOffsetMode=PixelOffsetMode.Half;
   using(var opt=new ImageAttributes()){
    opt.SetWrapMode(WrapMode.TileFlipXY);
    opt.SetColorMatrix(new ColorMatrix{Matrix33=theme.Strength[area]/100f});
    double sx=(double)bounds.Width/b.Width,sy=(double)bounds.Height/b.Height;
    double k=theme.Fit==0?Math.Max(sx,sy):theme.Fit==1?Math.Min(sx,sy):unit;
    int w=theme.Fit==2?bounds.Width:Math.Max(1,(int)Math.Round(b.Width*k));
    int h=theme.Fit==2?bounds.Height:Math.Max(1,(int)Math.Round(b.Height*k));
    int x=bounds.X+(bounds.Width-w)*(theme.Anchor%3)/2,y=bounds.Y+(bounds.Height-h)*(theme.Anchor/3)/2;
    if(theme.Fit==4){
     using(var brush=new TextureBrush(b,new Rectangle(0,0,b.Width,b.Height),opt)){
      brush.TranslateTransform(x,y);brush.ScaleTransform(unit,unit);g.FillRectangle(brush,bounds);
     }
    }else g.DrawImage(b,new Rectangle(x,y,w,h),0,0,b.Width,b.Height,GraphicsUnit.Pixel,opt);
   }
   g.Restore(save);
  }
 }
}
