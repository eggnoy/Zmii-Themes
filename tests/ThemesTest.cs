using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
using ZmiiThemes;
class TestDriver {
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("user32.dll")]static extern int SetProcessDPIAware();
 static void Call(object o,string m,params object[] args)=>o.GetType().GetMethod(m,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(o,args);
 static T Get<T>(object o,string field)=>(T)o.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);}
 static void Shot(Form d,string n){Application.DoEvents();using(var b=new Bitmap(d.Width,d.Height)){d.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save(n+".png");}}
 [STAThread] static int Main(){
  try{
   SetProcessDPIAware();Application.EnableVisualStyles();
   string dir="theme-test-"+DateTime.Now.Ticks;Directory.CreateDirectory(dir);
   using(var front=new Bitmap(320,200,System.Drawing.Imaging.PixelFormat.Format24bppRgb))using(var back=new Bitmap(320,200,System.Drawing.Imaging.PixelFormat.Format24bppRgb)){
    using(var g=Graphics.FromImage(front)){g.Clear(Color.Navy);g.FillRectangle(Brushes.White,0,0,100,100);}
    using(var g=Graphics.FromImage(back)){g.Clear(Color.Orange);}
    var h=back.GetHbitmap();var dest=front.GetHbitmap();var dc=CreateCompatibleDC(IntPtr.Zero);var orig=SelectObject(dc,dest);
    Surface.Composite(dc,h,front.Size,Color.Navy);SelectObject(dc,orig);DeleteDC(dc);DeleteObject(h);
    using(var bitmap=Bitmap.FromHbitmap(dest)){
     Console.WriteLine(bitmap.GetPixel(10,10)+" "+bitmap.GetPixel(150,150));
     Check(bitmap.GetPixel(10,10).ToArgb()==Color.White.ToArgb()&&bitmap.GetPixel(150,150).ToArgb()==Color.Orange.ToArgb(),"wallpaper stencil preserves text and changes background");
    }
    DeleteObject(dest);
   }
   using(var d=new Designer(dir,null)){
    d.ShowInTaskbar=false;d.StartPosition=FormStartPosition.Manual;d.Location=new Point(-16000,-16000);d.Show();
    Shot(d,"theme-1");
    var tiles=Get<List<Tile>>(d,"presets");
    foreach(var t in tiles){t.PerformClick();Check(d.Chosen.Colors.SequenceEqual(t.Set.Colors),"palette "+t.Text);}
    tiles[2].PerformClick();
    Call(d,"OpenPage",1);
    var art=new Bitmap(540,320);
    using(var g=Graphics.FromImage(art)){
     g.Clear(Color.MidnightBlue);g.FillEllipse(Brushes.CornflowerBlue,50,90,620,450);g.FillEllipse(Brushes.Orchid,300,30,220,220);
    }
    art.Save(Path.Combine(dir,"test.png"));art.Dispose();
    Call(d,"SetPicture",Artwork.Load(Path.Combine(dir,"test.png")),"Тестовый фон.png");
    typeof(Designer).GetField("added",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(d,true);
    d.Chosen.Strength=new[]{45,32,28,40};Call(d,"SyncAll");
    for(int i=0;i<5;i++){Get<ComboBox>(d,"fit").SelectedIndex=i;Application.DoEvents();}
    Get<ComboBox>(d,"fit").SelectedIndex=0;
    Shot(d,"theme-2");
    Call(d,"OpenPage",2);Get<ComboBox>(d,"side").SelectedIndex=1; Get<ComboBox>(d,"dock").SelectedIndex=1;
    Call(d,"SaveNamed");Shot(d,"theme-3");
    Call(d,"Commit");
   }
   var book=Collection.Read(dir);
   Check(book.Current.Tree<0&&book.Current.Console<0&&book.Saved.Count==1&&book.Current.Colors[0]=="20192E","save and restore user palette and layout");
   Check(File.Exists(Path.Combine(dir,book.Current.Picture)),"local copy of selected picture");
   using(var d=new Designer(dir,null)){Check(d.Chosen.Picture!=""&&d.Chosen.Strength[1]==32,"designer reload");}
   Console.WriteLine(dir);return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
