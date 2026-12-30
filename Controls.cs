using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZmiiThemes {
 internal static class Ui {
  internal static Color Base=Theme.Hex("10141E"),Pane=Theme.Hex("1A202E"),Field=Theme.Hex("252E40"),Line=Theme.Hex("343F53"),White=Theme.Hex("EBF1FA"),Muted=Theme.Hex("A5B4CC"),Accent=Theme.Hex("79E2CA");
  internal static Font Normal=new Font("Segoe UI",10),Bold=new Font("Segoe UI Semibold",10),
    Small=new Font("Segoe UI",9),Title=new Font("Segoe UI Semibold",18),Code=new Font("Consolas",10),
    Mini=new Font("Consolas",9.5f),Tiny=new Font("Segoe UI",8.5f);
  internal static void Rect(Graphics g,Rectangle r,Color fill,int rad=8,Color? line=null){
   if(r.Width<1||r.Height<1)return;
   int d=Math.Min(Math.Min(r.Width,r.Height),rad*2);
   using(var path=new GraphicsPath())using(var b=new SolidBrush(fill)){
    if(d<2){g.FillRectangle(b,r);return;}
    g.SmoothingMode=SmoothingMode.AntiAlias;
    path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);
    path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);
    path.CloseFigure();g.FillPath(b,path);
    if(line.HasValue)using(var pen=new Pen(line.Value))g.DrawPath(pen,path);
   }
  }
  internal static void Text(Graphics g,string s,Font font,Color c,int x,int y,int w,int h,bool center=false){
   TextRenderer.DrawText(g,s,font,new Rectangle(x,y,w,h),c,TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|
     TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|(center?TextFormatFlags.HorizontalCenter:0));
  }
 }
 internal class Pad:Panel {public Pad(){DoubleBuffered=true;ResizeRedraw=true;}}
 internal sealed class Tile:Button {
  public bool Selected,Primary;
  public Color? Swatch;
  public Theme Set;
  bool hot;
  public Tile(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;Font=Ui.Bold;DoubleBuffered=true;}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Parent.BackColor);
   Color fill=Primary?(hot?Theme.Hex("A1F4DA"):Ui.Accent):hot?Ui.Line:Selected?Theme.Hex("23413F"):Ui.Field;
   Color fg=!Enabled?Ui.Muted:Primary?Ui.Base:Selected?Ui.Accent:Ui.White;
   Ui.Rect(g,new Rectangle(1,1,Width-3,Height-3),fill,8,Selected||Focused&&ShowFocusCues?Ui.Accent:(Color?)null);
   if(Set!=null){
    Ui.Text(g,Text,Ui.Bold,fg,12,4,Width-20,23);
    int w=(Width-24)/5;int i=0;
    foreach(int index in new[]{0,5,6,7,8})Ui.Rect(g,new Rectangle(12+w*i++,31,w-1,10),Set.At(index),3);
   }else if(Swatch.HasValue){
    var c=Swatch.Value;
    Ui.Rect(g,new Rectangle(11,12,27,27),c,6,Theme.Mix(c,Ui.White,20));
    Ui.Text(g,Text,Ui.Bold,fg,49,5,Width-57,21);
    Ui.Text(g,"#"+(c.ToArgb()&0xffffff).ToString("X6"),Ui.Mini,Ui.Muted,49,25,Width-57,20);
   }else Ui.Text(g,Text,Font,fg,4,0,Width-8,Height,true);
  }
 }
 internal sealed class Adjust:Control {
  public int Low,High,Value;
  public string Unit;
  public Action<int> Change;
  public Adjust(){DoubleBuffered=true;TabStop=true;Cursor=Cursors.Hand;SetStyle(ControlStyles.Selectable,true);}
  void Set(int n){Value=Math.Min(High,Math.Max(Low,n));Change(Value);Invalidate();}
  void Drag(int x){Set(Low+(int)Math.Round((x-8.0)/(Width-90)*(High-Low)));}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();Capture=true;Drag(e.X);}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)Drag(e.X);}
  protected override void OnMouseUp(MouseEventArgs e){Capture=false;base.OnMouseUp(e);}
  protected override bool IsInputKey(Keys k)=>k==Keys.Left||k==Keys.Right||k==Keys.Home||k==Keys.End||base.IsInputKey(k);
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)Set(Value+(e.KeyCode==Keys.Left?-1:1)*(e.Shift?10:1));
   if(e.KeyCode==Keys.Home)Set(Low);if(e.KeyCode==Keys.End)Set(High);base.OnKeyDown(e);
  }
  protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
  protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;int x=8+(Width-90)*(Value-Low)/(High-Low),y=Height/2;
   Ui.Rect(g,new Rectangle(8,y-2,Width-90,4),Ui.Line,2);
   Ui.Rect(g,new Rectangle(8,y-2,x-8,4),Ui.Accent,2);
   Ui.Rect(g,new Rectangle(x-6,y-6,12,12),Ui.Accent,6,Focused?Ui.White:(Color?)null);
   Ui.Text(g,Value+Unit,Ui.Bold,Ui.White,Width-72,0,72,Height,true);
  }
 }
 internal sealed class Preview:Pad {
  internal Theme Style;
  internal Bitmap Art;
  internal bool Translation;
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;var t=Style;if(t==null)return;
   int width=Width-2,height=Height-2;
   Color C(int i)=>t.At(i);
   void Txt(string s,int x,int y,int w,int c,Font f=null)=>Ui.Text(g,s,f??Ui.Mini,C(c),x,y,w,20);
   void Box(int x,int y,int w,int h,int fill,int a){
    var r=new Rectangle(x,y,w,h);Ui.Rect(g,r,C(fill),0);Artwork.Draw(g,r,Art,t,a,.48f);
   }
   g.Clear(C(2));
   Ui.Rect(g,new Rectangle(12,10,9,9),C(5),5);
   Txt("Zmii Studio",30,4,95,3,Ui.Bold);Txt(Translation?"Переводчик":"Редактор",147,4,115,5,Ui.Small);
   Txt("Плагины",263,4,110,4,Ui.Small);Txt("▶  F5",width-55,4,49,5,Ui.Bold);
   if(Translation){
    Box(0,30,width/2-1,height-51,0,3);Box(width/2+1,30,width/2-1,height-51,0,3);
    Txt("Python",16,42,188,4);Txt("Змъи",width/2+16,42,188,4);
    Txt("print(\"Привет, мир!\")",16,85,220,7);Txt("писати(\"Привет, мир!\")",width/2+16,85,220,5);
   }else{
    int tw=(int)(Math.Abs(t.Tree)*.47),span=width-tw;
    int x=t.Tree>0?tw:0,l=t.Tree>0?0:span;
    int h=Math.Min(height-163,(int)(Math.Abs(t.Console)*.36));
    int code=t.Console>0?30:30+h,term=t.Console>0?height-21-h:30;
    Box(l,30,tw,height-51,1,2);
    Txt("ПРОЕКТ",l+12,39,tw-13,4,Ui.Tiny);Txt("⌄ Примеры",l+10,65,tw-13,3,Ui.Small);
    Txt("Глава.zmii",l+18,90,tw-20,5,Ui.Small);Txt("Окно.zmii",l+18,115,tw-20,4,Ui.Small);
    Box(x,code,span,height-51-h,0,0);
    int y=code+10;
    for(int i=0;i<5;i++)Txt((i+1).ToString(),x+12,y+i*22,20,4);
    Txt("деяние",x+37,y,50,6);Txt("приветствие(имя):",x+86,y,180,7);
    Txt("писати(",x+63,y+22,57,7);Txt("\"Привет, \" + имя)",x+112,y+22,180,5);
    Txt("для шаг во ряд(",x+37,y+66,112,6);Txt("3",x+142,y+66,13,8);Txt("):",x+149,y+66,40,3);
    Txt("приветствие(\"Мир\")",x+63,y+88,220,3);
    Box(x,term,span,h,2,1);Txt("КОНСОЛЬ",x+15,term+3,108,4,Ui.Tiny);Txt("› Привет, Мир",x+15,term+24,215,5);
   }
   Txt("Готово",12,height-21,100,4,Ui.Tiny);Txt("Змъи    ·    UTF-8",width-118,height-21,115,5,Ui.Tiny);
   using(var p=new Pen(Ui.Line))g.DrawRectangle(p,0,0,width,height);
  }
 }
}
