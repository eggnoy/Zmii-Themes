using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ZmiiThemes {
 internal sealed class Designer:Form {
  readonly string dir;
  readonly Collection book;
  internal Theme Chosen;
  readonly Preview preview=new Preview();
  readonly Pad[] pages={new Pad(),new Pad(),new Pad()};
  readonly List<Tile> presets=new List<Tile>(),chips=new List<Tile>(),tabs=new List<Tile>();
  readonly ComboBox profiles,fit,anchor,side,dock;
  readonly Adjust[] strength=new Adjust[4];
  readonly Adjust width,height,opacity;
  readonly TextBox name;
  readonly Label status,imageName;
  readonly Tile remove;
  bool sync,added;
  internal Designer(string dir,Icon icon){
   this.dir=dir;
   book=Collection.Read(dir);
   Text="Zmii Темы";Icon=icon;ClientSize=new Size(968,652);
   Font=Ui.Normal;BackColor=Ui.Base;ForeColor=Ui.White;FormBorderStyle=FormBorderStyle.FixedSingle;
   StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;MaximizeBox=false;AutoScaleMode=AutoScaleMode.None;
   LabelAt(this,"Zmii Темы",24,12,212,37,Ui.Title,Ui.White);
   status=LabelAt(this,"Выбери палитру или создай свою тему",26,49,902,22,Ui.Normal,Ui.Muted);
   LabelAt(this,"Живой предпросмотр",788,27,164,22,Ui.Bold,Ui.Accent);
   preview.SetBounds(24,83,490,286);Controls.Add(preview);
   LabelAt(this,"Готовые палитры",24,377,480,26,Ui.Bold,Ui.White);
   for(int i=0;i<Theme.Sets.Length;i++){
    var set=Theme.Sets[i];
    var tile=ButtonAt(this,set.Name,24+(i%3)*166,408+(i/3)*57,158,51,()=>{
     Chosen.Colors=(string[])set.Colors.Clone();SyncAll();
    });
    tile.Set=set;presets.Add(tile);
   }
   LabelAt(this,"Мои темы",24,534,100,35,Ui.Bold,Ui.White);
   profiles=Choice(this,122,540,277,new string[0],i=>SelectTheme(book.Saved[i]));
   remove=ButtonAt(this,"Удалить",405,535,109,35,DeleteSaved);
   var panel=new Pad{BackColor=Ui.Pane};panel.SetBounds(534,83,410,487);Controls.Add(panel);
   string[] labels={"Цвета","Фон","Расположение"};
   for(int i=0;i<3;i++){
    int j=i;
    tabs.Add(ButtonAt(panel,labels[i],13+128*i,13,126,37,()=>OpenPage(j)));
    pages[i].SetBounds(0,57,410,430);panel.Controls.Add(pages[i]);
   }
   var colors=pages[0];
   LabelAt(colors,"Нажми на цвет, чтобы изменить его",19,5,380,30,Ui.Normal,Ui.Muted);
   for(int i=0;i<10;i++){
    int role=i;
    chips.Add(ButtonAt(colors,Theme.Labels[i],16+193*(i%2),43+62*(i/2),185,53,()=>ChooseColor(role)));
   }
   LabelAt(colors,"Палитра меняет оформление всей Studio.\nКартинка и расположение панелей сохраняются.",19,359,375,52,Ui.Small,Ui.Muted);
   var bg=pages[1];
   ButtonAt(bg,"Выбрать картинку…",15,5,228,35,PickImage);
   ButtonAt(bg,"Убрать",250,5,143,35,()=>SetPicture(null,""));
   imageName=LabelAt(bg,"",18,42,373,23,Ui.Small,Ui.Muted);
   LabelAt(bg,"Масштаб",19,70,178,22,Ui.Small,Ui.Muted);
   LabelAt(bg,"Положение",211,70,178,22,Ui.Small,Ui.Muted);
   fit=Choice(bg,18,96,180,new[]{"Заполнить","Вписать","Растянуть","Исходный размер","Мозаика"},i=>{Chosen.Fit=i;preview.Invalidate();});
   anchor=Choice(bg,211,96,180,new[]{"Слева сверху","Сверху","Справа сверху","Слева","По центру","Справа","Слева снизу","Снизу","Справа снизу"},i=>{Chosen.Anchor=i;preview.Invalidate();});
   LabelAt(bg,"Видимость картинки по областям",18,132,380,30,Ui.Bold,Ui.White);
   string[] areas={"Редактор","Консоль","Дерево проекта","Переводчик"};
   for(int i=0;i<4;i++){
    int j=i;
    LabelAt(bg,areas[i],19,168+44*i,130,34,Ui.Normal,Ui.White);
    strength[i]=Slider(bg,areas[i],150,168+44*i,245,0,100," %",v=>{
     Chosen.Strength[j]=v;preview.Translation=j==3;preview.Invalidate();
    });
   }
   LabelAt(bg,"0 % скрывает картинку. При 100 % она видна полностью. Копия хранится на этом компьютере.",19,347,370,66,Ui.Small,Ui.Muted);
   var layout=pages[2];
   LabelAt(layout,"Дерево проекта",18,8,189,34,Ui.Bold,Ui.White);
   side=Choice(layout,203,12,188,new[]{"Слева","Справа"},i=>{Chosen.Tree=(i==0?1:-1)*Math.Abs(Chosen.Tree);preview.Invalidate();});
   LabelAt(layout,"Ширина",18,53,108,33,Ui.Normal,Ui.Muted);
   width=Slider(layout,"Ширина проекта",120,53,276,175,360," пкс",v=>{Chosen.Tree=Math.Sign(Chosen.Tree)*v;preview.Invalidate();});
   LabelAt(layout,"Консоль",18,118,180,34,Ui.Bold,Ui.White);
   dock=Choice(layout,203,122,188,new[]{"Снизу","Сверху"},i=>{Chosen.Console=(i==0?1:-1)*Math.Abs(Chosen.Console);preview.Invalidate();});
   LabelAt(layout,"Высота",18,163,108,33,Ui.Normal,Ui.Muted);
   height=Slider(layout,"Высота консоли",120,163,276,140,390," пкс",v=>{Chosen.Console=Math.Sign(Chosen.Console)*v;preview.Invalidate();});
   LabelAt(layout,"Непрозрачность окна Studio",18,234,385,29,Ui.Bold,Ui.White);
   opacity=Slider(layout,"Непрозрачность окна",18,271,378,65,100," %",v=>{Chosen.Window=v;Opacity=v/100d;});
   LabelAt(layout,"При 100 % окно полностью непрозрачно. Чтобы изменить только картинку, перейди на вкладку «Фон».",18,322,377,76,Ui.Normal,Ui.Muted);
   var line=new Panel{BackColor=Ui.Line};line.SetBounds(24,586,920,1);Controls.Add(line);
   name=new TextBox{MaxLength=40,Font=Ui.Normal,ForeColor=Ui.White,BackColor=Ui.Field,BorderStyle=BorderStyle.FixedSingle,AccessibleName="Имя своей темы"};
   name.SetBounds(24,605,190,30);Controls.Add(name);
   ButtonAt(this,"Сохранить тему",222,599,157,39,SaveNamed);
   ButtonAt(this,"Сбросить",431,599,132,39,()=>SelectTheme(Theme.Sets[0]));
   var cancel=ButtonAt(this,"Отмена",638,599,124,39,Close);CancelButton=cancel;
   var ok=ButtonAt(this,"Применить",773,599,171,39,Commit);ok.Primary=true;
   LoadProfiles();SelectTheme(book.Current);OpenPage(0);
  }
  Label LabelAt(Control c,string text,int x,int y,int w,int h,Font f,Color fg){
   var a=new Label{Text=text,UseMnemonic=false,Font=f,ForeColor=fg,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
   a.SetBounds(x,y,w,h);c.Controls.Add(a);return a;
  }
  Tile ButtonAt(Control c,string s,int x,int y,int w,int h,Action op){
   var t=new Tile{Text=s,AccessibleName=s};t.SetBounds(x,y,w,h);
   t.Click+=(o,e)=>{try{op();}catch(Exception ex){Error(ex);}};
   c.Controls.Add(t);return t;
  }
  void Error(Exception ex){status.ForeColor=Theme.Hex("FFA29A");status.Text=ex is OutOfMemoryException?"Не удалось открыть изображение. Проверь файл и его размер.":ex.Message;}
  void Info(string s){status.ForeColor=Ui.Muted;status.Text=s;}
  ComboBox Choice(Control p,int x,int y,int w,string[] options,Action<int> change){
   var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Ui.Field,ForeColor=Ui.White,Font=Ui.Normal,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=21};
   c.DrawItem+=(o,e)=>{
    var r=e.Bounds;
    bool hot=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;
    using(var brush=new SolidBrush(hot?Ui.Line:Ui.Field))e.Graphics.FillRectangle(brush,r);
    string label=e.Index<0?(c.Items.Count==0?"Пока нет сохранённых тем":"Выбрать тему"):c.Items[e.Index].ToString();
    Ui.Text(e.Graphics,label,Ui.Normal,e.Index<0?Ui.Muted:Ui.White,r.X+5,r.Y,r.Width-6,r.Height);
   };
   c.SetBounds(x,y,w,28);c.Items.AddRange(options);
   c.SelectedIndexChanged+=(o,e)=>{if(!sync&&c.SelectedIndex>=0)try{change(c.SelectedIndex);}catch(Exception ex){Error(ex);}};
   p.Controls.Add(c);return c;
  }
  Adjust Slider(Control p,string title,int x,int y,int w,int lo,int hi,string unit,Action<int> change){
   var s=new Adjust{AccessibleName=title,Low=lo,High=hi,Change=change,Unit=unit};
   s.SetBounds(x,y,w,34);p.Controls.Add(s);return s;
  }
  void OpenPage(int page){
   for(int i=0;i<pages.Length;i++){pages[i].Visible=i==page;tabs[i].Selected=i==page;tabs[i].Invalidate();}
   preview.Translation=false;preview.Invalidate();
  }
  void SyncAll(){
   sync=true;
   try{
    foreach(var t in presets){t.Selected=Chosen.Colors.SequenceEqual(t.Set.Colors);t.Invalidate();}
    for(int i=0;i<chips.Count;i++){chips[i].Swatch=Chosen.At(i);chips[i].Invalidate();}
    fit.SelectedIndex=Chosen.Fit;anchor.SelectedIndex=Chosen.Anchor;
    side.SelectedIndex=Chosen.Tree<0?1:0;dock.SelectedIndex=Chosen.Console<0?1:0;
    for(int j=0;j<4;j++){strength[j].Value=Chosen.Strength[j];strength[j].Invalidate();}
    width.Value=Math.Abs(Chosen.Tree);height.Value=Math.Abs(Chosen.Console);opacity.Value=Chosen.Window;
    width.Invalidate();height.Invalidate();opacity.Invalidate();Opacity=Chosen.Window/100d;
    preview.Style=Chosen;preview.Invalidate();
   }finally{sync=false;}
  }
  void LoadProfiles(){
   sync=true;profiles.Items.Clear();profiles.Items.AddRange(book.Saved.ToArray());profiles.Enabled=profiles.Items.Count>0;
   profiles.SelectedIndex=book.Saved.FindIndex(t=>t.Name==book.Current.Name);
   remove.Enabled=profiles.SelectedIndex>=0;sync=false;
  }
  void ChooseColor(int i){
   using(var c=new ColorDialog{FullOpen=true,Color=Chosen.At(i),AnyColor=true}){
    if(c.ShowDialog(this)!=DialogResult.OK)return;
    Chosen.Colors[i]=(c.Color.ToArgb()&0xffffff).ToString("X6");SyncAll();
   }
  }
  void PickImage(){
   using(var dialog=new OpenFileDialog{Title="Фон Studio",Filter="Изображения|*.png;*.jpg;*.jpeg;*.bmp",CheckFileExists=true}){
    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
    var art=Artwork.Load(dialog.FileName);
    SetPicture(art,Path.GetFileName(dialog.FileName));added=true;
    if(Chosen.Strength.All(n=>n==0)){Chosen.Strength[0]=22;SyncAll();}
   }
  }
  void SetPicture(Bitmap b,string description){
   preview.Art?.Dispose();preview.Art=b;added=false;
   if(b==null)Chosen.Picture="";
   imageName.Text=b==null?"PNG, JPG или BMP  ·  до 32 МБ":description;
   preview.Translation=false;preview.Invalidate();
  }
  void SelectTheme(Theme t){
   Chosen=t.Copy();string key=Chosen.Picture;
   SetPicture(null,"");Info("Выбери палитру или создай свою тему");
   if(key!=""){
    try{SetPicture(Artwork.Load(Path.Combine(dir,key)),"Сохранённый фон");Chosen.Picture=key;}
    catch(Exception){Info("Картинка недоступна. Выбери новую на вкладке «Фон».");}
   }
   name.Text=Theme.Sets.Any(x=>x.Name==t.Name)?"Моя тема":t.Name;
   sync=true;profiles.SelectedIndex=book.Saved.FindIndex(x=>x.Name==t.Name);remove.Enabled=profiles.SelectedIndex>=0;sync=false;
   SyncAll();
  }
  void PersistImage(){if(added){Chosen.Picture=Artwork.Store(dir,preview.Art);added=false;}}
  void SaveNamed(){
   string n=name.Text.Trim();
   if(n==""||Theme.Sets.Any(x=>String.Equals(x.Name,n,StringComparison.OrdinalIgnoreCase)))throw new Exception("Придумай своё название темы.");
   int index=book.Saved.FindIndex(x=>String.Equals(x.Name,n,StringComparison.OrdinalIgnoreCase));
   if(index>=0&&MessageBox.Show(this,"Заменить тему «"+n+"»?","Мои темы",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   PersistImage();Chosen.Name=n;
   if(index<0)book.Saved.Add(Chosen.Copy());else book.Saved[index]=Chosen.Copy();
   book.Save(dir);LoadProfiles();sync=true;profiles.SelectedIndex=book.Saved.FindIndex(x=>x.Name==n);remove.Enabled=true;sync=false;
   Info("Тема «"+n+"» сохранена. Нажми «Применить», чтобы включить её.");
  }
  void DeleteSaved(){
   int i=profiles.SelectedIndex;if(i<0)return;
   if(MessageBox.Show(this,"Удалить тему «"+book.Saved[i].Name+"» из списка?","Мои темы",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   book.Saved.RemoveAt(i);book.Save(dir);LoadProfiles();Info("Тема удалена из списка. Текущий вид можно сохранить под другим именем.");
  }
  void Commit(){
   PersistImage();book.Current=Chosen.Copy();book.Save(dir);DialogResult=DialogResult.OK;Close();
  }
  protected override void Dispose(bool disposing){
   if(disposing){preview.Art?.Dispose();preview.Art=null;}
   base.Dispose(disposing);
  }
 }
}
