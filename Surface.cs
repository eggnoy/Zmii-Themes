using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ZmiiThemes {
 // Native RichEdit and TreeView draw their own backgrounds. Stencil only the
 // flat background pixels so the native text, caret, selection and hit tests stay intact.
 internal sealed class Surface:NativeWindow,IDisposable {
  [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr window);
  [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
  [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
  [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleBitmap(IntPtr dc,int w,int h);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
  [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
  [DllImport("gdi32.dll")]static extern bool BitBlt(IntPtr dest,int x,int y,int w,int h,IntPtr src,int a,int b,uint rop);
  [DllImport("msimg32.dll")]static extern bool TransparentBlt(IntPtr dest,int x,int y,int w,int h,IntPtr src,int a,int b,int sw,int sh,int key);
  readonly Control target;
  readonly Bitmap art;
  readonly Theme style;
  readonly int area;
  IntPtr wallpaper;
  Size size;
  Color background;
  bool painting;
  public Surface(Control target,int area,Bitmap art,Theme theme){
   this.target=target;this.art=art;this.area=area;style=theme;
   target.HandleCreated+=Created;target.HandleDestroyed+=Destroyed;target.Resize+=Refresh;
   if(target is RichTextBox text){text.VScroll+=Refresh;text.HScroll+=Refresh;text.TextChanged+=Refresh;}
   if(target.IsHandleCreated)Created(null,null);
  }
  void Created(object s,EventArgs e){if(Handle==IntPtr.Zero)AssignHandle(target.Handle);target.Invalidate();}
  void Destroyed(object s,EventArgs e){if(Handle!=IntPtr.Zero)ReleaseHandle();}
  void Refresh(object s,EventArgs e){if(!painting)target.Invalidate();}
  public void Dispose(){
   target.HandleCreated-=Created;target.HandleDestroyed-=Destroyed;target.Resize-=Refresh;
   if(target is RichTextBox text){text.VScroll-=Refresh;text.HScroll-=Refresh;text.TextChanged-=Refresh;}
   Destroyed(null,null);
   if(wallpaper!=IntPtr.Zero){DeleteObject(wallpaper);wallpaper=IntPtr.Zero;}
   if(!target.IsDisposed)target.Invalidate();
  }
  void Prepare(){
   if(wallpaper!=IntPtr.Zero&&size==target.ClientSize&&background==target.BackColor)return;
   if(wallpaper!=IntPtr.Zero){DeleteObject(wallpaper);wallpaper=IntPtr.Zero;}
   size=target.ClientSize;background=target.BackColor;
   if(size.Width<1||size.Height<1)return;
   using(var img=new Bitmap(size.Width,size.Height)){
    using(var g=Graphics.FromImage(img)){
     g.Clear(background);Artwork.Draw(g,new Rectangle(Point.Empty,size),art,style,area);
    }
    wallpaper=img.GetHbitmap();
   }
  }
  internal static void Composite(IntPtr dc,IntPtr paper,Size dimensions,Color color){
   int w=dimensions.Width,h=dimensions.Height;
   var temp=CreateCompatibleBitmap(dc,w,h);
   var scratch=CreateCompatibleDC(dc);var src=CreateCompatibleDC(dc);
   if(temp==IntPtr.Zero||scratch==IntPtr.Zero||src==IntPtr.Zero){
    if(temp!=IntPtr.Zero)DeleteObject(temp);
    if(scratch!=IntPtr.Zero)DeleteDC(scratch);if(src!=IntPtr.Zero)DeleteDC(src);return;
   }
   var before=SelectObject(scratch,temp);var old=SelectObject(src,paper);
   try{
    if(BitBlt(scratch,0,0,w,h,src,0,0,0x00CC0020)&&TransparentBlt(scratch,0,0,w,h,dc,0,0,w,h,ColorTranslator.ToWin32(color)))
     BitBlt(dc,0,0,w,h,scratch,0,0,0x00CC0020);
   }finally{
    SelectObject(src,old);SelectObject(scratch,before);DeleteDC(scratch);DeleteDC(src);DeleteObject(temp);
   }
  }
  protected override void WndProc(ref Message m){
   base.WndProc(ref m);
   if(painting||Handle==IntPtr.Zero||target.IsDisposed)return;
   int msg=m.Msg;
   if(msg==0x115||msg==0x114||msg==0x20A||msg==0x20E||msg==0x100||msg==0x101){target.Invalidate();return;}
   if(msg!=15&&msg!=0x318)return;
   painting=true;
   try{
    Prepare();if(wallpaper==IntPtr.Zero)return;
    var dc=m.WParam!=IntPtr.Zero?m.WParam:GetDC(Handle);
    if(dc==IntPtr.Zero)return;
    try{Composite(dc,wallpaper,size,background);}finally{if(m.WParam==IntPtr.Zero)ReleaseDC(Handle,dc);}
   }catch(OutOfMemoryException){}catch(ExternalException){}finally{painting=false;}
  }
 }
 public sealed class Extension:IDisposable {
  readonly Form host;
  readonly string dir;
  readonly Dictionary<string,Control> targets;
  readonly Action<Dictionary<string,Color>,int,int> paint;
  readonly List<Surface> surfaces=new List<Surface>();
  Bitmap art;
  public Extension(Form host,string settings,Dictionary<string,Control> areas,Action<Dictionary<string,Color>,int,int> palette){
   this.host=host;dir=Path.Combine(settings,"Themes");targets=areas;paint=palette;
   try{var book=Collection.Read(dir);Apply(book.Current);}catch(Exception){Clear();}
  }
  void Clear(){
   foreach(var layer in surfaces)layer.Dispose();surfaces.Clear();
   art?.Dispose();art=null;
  }
  void Apply(Theme t){
   Clear();
   paint(t.Palette(),t.Tree,t.Console);
   host.Opacity=t.Window/100d;
   if(t.Picture=="")return;
   try{art=Artwork.Load(Path.Combine(dir,t.Picture));}catch(Exception){return;}
   foreach(var item in targets){
    int area=item.Key=="editor"?0:item.Key=="console"?1:item.Key=="tree"?2:3;
    if(t.Strength[area]>0)surfaces.Add(new Surface(item.Value,area,art,t));
   }
  }
  public void Open(){
   using(var dialog=new Designer(dir,host.Icon)){
    if(dialog.ShowDialog(host)==DialogResult.OK)Apply(dialog.Chosen);
   }
  }
  public void Dispose(){Clear();if(!host.IsDisposed)host.Opacity=1;}
 }
}
