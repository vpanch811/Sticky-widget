using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Xml.Serialization;
using System.Windows.Threading;

public class TaskItem { public string Text {get;set;} public bool Done {get;set;} }
public class NoteData {
 public string Id {get;set;} public string Kind {get;set;} public string Body {get;set;}
 public string Bg {get;set;} public string Ink {get;set;}
 public double X {get;set;} public double Y {get;set;} public double W {get;set;} public double H {get;set;}
 public List<TaskItem> Tasks {get;set;} public NoteData(){Tasks=new List<TaskItem>();}
}
public class StoreData { public List<NoteData> Notes {get;set;} public double X {get;set;} public double Y {get;set;} public StoreData(){Notes=new List<NoteData>();X=24;Y=100;} }
public static class StyleKit {
 public static SolidColorBrush Brush(string s) { return (SolidColorBrush)new BrushConverter().ConvertFromString(s); }
 public static Button Btn(string s, string tip, Action action) {
  var b=new Button {Content=s,ToolTip=tip,Padding=new Thickness(7,3,7,3),Margin=new Thickness(2),BorderThickness=new Thickness(0),Background=Brush("#33FFFFFF"),Foreground=Brush("#30313B"),Cursor=Cursors.Hand};
  b.Click+=(o,e)=>action(); return b;
 }
 public static Border Frame(Window w, UIElement child, string color, double radius) {
  return new Border {Background=Brush(color),CornerRadius=new CornerRadius(radius),Child=child,BorderBrush=Brush("#44000000"),BorderThickness=new Thickness(1)};
 }
 public static void Setup(Window w) {w.WindowStyle=WindowStyle.None;w.AllowsTransparency=true;w.Background=Brushes.Transparent;w.Topmost=false;w.ShowActivated=false;w.ShowInTaskbar=false;w.ResizeMode=ResizeMode.NoResize;w.WindowStartupLocation=WindowStartupLocation.Manual;}
 public static void FitOnScreen(Window w) {
  var virtualArea=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
  var bounds=new Rect(w.Left,w.Top,w.Width,w.Height);
  if(virtualArea.Contains(bounds))return;
  var area=SystemParameters.WorkArea;
  w.Width=Math.Min(w.Width,area.Width);w.Height=Math.Min(w.Height,area.Height);
  w.Left=Math.Max(area.Left,Math.Min(w.Left,area.Right-w.Width));
  w.Top=Math.Max(area.Top,Math.Min(w.Top,area.Bottom-w.Height));
 }
 public static Point Screen(Window w) {var p=System.Windows.Forms.Cursor.Position; var src=PresentationSource.FromVisual(w); var m=src==null?Matrix.Identity:src.CompositionTarget.TransformFromDevice; return m.Transform(new Point(p.X,p.Y));}
}
public static class DesktopFocus {
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [System.Runtime.InteropServices.DllImport("user32.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder name, int max);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
 public static IntPtr Foreground() {return GetForegroundWindow();}
 public static bool IsDesktopOrPaperDock() {
  IntPtr h=GetForegroundWindow();
  if(h==IntPtr.Zero)return false;
  if(h==GetShellWindow())return true;
  uint pid;GetWindowThreadProcessId(h,out pid);
  if(pid==(uint)System.Diagnostics.Process.GetCurrentProcess().Id)return true;
  var name=new System.Text.StringBuilder(256);GetClassName(h,name,name.Capacity);
  string cls=name.ToString();
  return cls=="Progman" || cls=="WorkerW";
 }
}
public class AppMain : Application {
 public StoreData Data=new StoreData();
 public Dictionary<string,NoteWin> Open=new Dictionary<string,NoteWin>();
 public BundleWin Bundle;
 string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PaperDock","notes.xml");
 DispatcherTimer timer; DispatcherTimer focusTimer; bool desktopVisible=true; IntPtr launchWindow=IntPtr.Zero;
 public void Save() {
  try {
   foreach(var n in Open.Values.ToArray()) n.Sync();
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   var ser=new XmlSerializer(typeof(StoreData)); var tmp=path+".tmp";
   using(var f=File.Create(tmp)) ser.Serialize(f,Data);
   if(File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path);
  } catch(Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
 }
 public void Schedule() { if(timer==null) {timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(700)}; timer.Tick+=(o,e)=>{timer.Stop();Save();};} timer.Stop();timer.Start(); }
 protected override void OnStartup(StartupEventArgs e) {
  base.OnStartup(e); ShutdownMode=ShutdownMode.OnExplicitShutdown;
  try {if(File.Exists(path)) using(var f=File.OpenRead(path)) Data=(StoreData)new XmlSerializer(typeof(StoreData)).Deserialize(f);} catch {Data=new StoreData();}
  Bundle=new BundleWin(this); Bundle.ShowActivated=true; Bundle.Show(); Bundle.Activate(); Bundle.ShowActivated=false; StyleKit.FitOnScreen(Bundle); if(!DesktopFocus.IsDesktopOrPaperDock())launchWindow=DesktopFocus.Foreground();
  Data.X=Bundle.Left;Data.Y=Bundle.Top;
  foreach(var n in Data.Notes.ToArray()) ShowNote(n); Schedule();
  focusTimer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(250)}; focusTimer.Tick+=(o,args)=>UpdateDesktopVisibility();focusTimer.Start();UpdateDesktopVisibility();
 }
 void UpdateDesktopVisibility() {
  bool visible=DesktopFocus.IsDesktopOrPaperDock();
  if(launchWindow!=IntPtr.Zero) { if(DesktopFocus.Foreground()==launchWindow && !visible) visible=true; else launchWindow=IntPtr.Zero; }
  if(visible && desktopVisible) { RestoreIfMinimized(Bundle); foreach(var w in Open.Values.ToArray())RestoreIfMinimized(w); return; }
  if(visible==desktopVisible)return;
  desktopVisible=visible;
  if(visible) {
   Bundle.Show();
   foreach(var w in Open.Values.ToArray())w.Show();
  } else {
   foreach(var w in Open.Values.ToArray())w.Hide();
   Bundle.Hide();
  }
 }
 void RestoreIfMinimized(Window w) {if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;}
 public NoteWin ShowNote(NoteData n) {var w=new NoteWin(this,n);Open[n.Id]=w;StyleKit.FitOnScreen(w);w.Show();return w;}
 public NoteWin NewNote(double x,double y) {
  var n=new NoteData {Id=Guid.NewGuid().ToString(),Kind="General",Body="",Bg="#FFF1A8",Ink="#343044",X=x,Y=y,W=310,H=290};
  Data.Notes.Add(n);var w=ShowNote(n);Schedule();return w;
 }
 public void RecoverNotes() {
  var area=SystemParameters.WorkArea;int i=0;
  foreach(var w in Open.Values.ToArray()) {w.Width=Math.Min(w.Width,area.Width);w.Height=Math.Min(w.Height,area.Height);w.Left=area.Left+Math.Min(24+(i%5)*28,Math.Max(0,area.Width-w.Width));w.Top=area.Top+Math.Min(24+(i%5)*28,Math.Max(0,area.Height-w.Height));i++;}
  Save();
 }
 public void Delete(NoteWin w) {Open.Remove(w.N.Id);Data.Notes.Remove(w.N);w.Close();Save();}
 public void Quit() {Save();Shutdown();}
 [STAThread] public static void Main() {new AppMain().Run();}
}
public class BundleWin : Window {
 AppMain app; Point down, origin; bool held, moved, relocating, shiftMove; NoteWin pulled;
 public BundleWin(AppMain a) {
  app=a; StyleKit.Setup(this);Width=112;Height=108;Left=a.Data.X;Top=a.Data.Y;Title="PaperDock";
  var grid=new Grid();
  for(int i=0;i<3;i++) {
   var back=new Border {Background=StyleKit.Brush(new[]{"#EAC96C","#F4D77D","#FFF0A5"}[i]),CornerRadius=new CornerRadius(5),BorderBrush=StyleKit.Brush("#887C49"),BorderThickness=new Thickness(1),Margin=new Thickness(8+i*4,8+i*4,17-i*4,20-i*4)};
   grid.Children.Add(back);
  }
  var label=new TextBlock {Text="PaperDock\nPull a note",FontFamily=new FontFamily("Segoe Print"),FontSize=14,Foreground=StyleKit.Brush("#51442D"),TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,7),IsHitTestVisible=false};grid.Children.Add(label);
  Content=grid; Cursor=Cursors.Hand;
  var menu=new ContextMenu();
  var add=new MenuItem {Header="New note"};add.Click+=(o,e)=>app.NewNote(Left+120,Top);menu.Items.Add(add);
  var move=new MenuItem {Header="Move bundle"};move.Click+=(o,e)=>{MessageBox.Show("Hold Shift while dragging the bundle to move it.","PaperDock");};menu.Items.Add(move);
  var recover=new MenuItem {Header="Bring all notes into view"};recover.Click+=(o,e)=>app.RecoverNotes();menu.Items.Add(recover);
  var exit=new MenuItem {Header="Save and quit"};exit.Click+=(o,e)=>app.Quit();menu.Items.Add(exit);ContextMenu=menu;
  MouseLeftButtonDown+=(o,e)=>{if(relocating){var pos=StyleKit.Screen(this);Left=pos.X-50;Top=pos.Y-40;relocating=false;Cursor=Cursors.Hand;app.Data.X=Left;app.Data.Y=Top;app.Schedule();return;} held=true;moved=false;shiftMove=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);pulled=null;down=StyleKit.Screen(this);origin=new Point(Left,Top);CaptureMouse();};
  MouseMove+=(o,e)=>{
   if(!held || e.LeftButton!=MouseButtonState.Pressed)return;
   var p=StyleKit.Screen(this);
   if(shiftMove){moved=true;Left=origin.X+p.X-down.X;Top=origin.Y+p.Y-down.Y;app.Data.X=Left;app.Data.Y=Top;return;} if(!moved && (p-down).Length>7) {moved=true;pulled=app.NewNote(p.X-35,p.Y-18);}
   if(pulled!=null) {pulled.Left=p.X-35;pulled.Top=p.Y-18;}
  };
  MouseLeftButtonUp+=(o,e)=>{if(!held)return;held=false;ReleaseMouseCapture();if(!moved){var fresh=app.NewNote(Left+115,Top);fresh.Activate();}else if(pulled!=null){StyleKit.FitOnScreen(pulled);pulled.Activate();}app.Schedule();};
  LostMouseCapture+=(o,e)=>{held=false;};
 }
}
public class NoteWin : Window {
 public NoteData N; AppMain app; Grid root; Border frame; StackPanel tools; ContentControl body; RichTextBox editor; StackPanel taskPanel; TextBlock kindLabel; bool loading;
 public NoteWin(AppMain a,NoteData n) {
  app=a;N=n; StyleKit.Setup(this);ShowActivated=false;Title="PaperDock note";Width=n.W;Height=n.H;Left=n.X;Top=n.Y;MinWidth=220;MinHeight=170;
  root=new Grid();root.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
  var header=new DockPanel {Margin=new Thickness(9,5,8,2)};
  var del=StyleKit.Btn("×","Delete note",()=>{var r=MessageBox.Show("Delete this note permanently?","PaperDock",MessageBoxButton.YesNo);if(r==MessageBoxResult.Yes)app.Delete(this);});DockPanel.SetDock(del,Dock.Right);header.Children.Add(del);
  var menuBtn=StyleKit.Btn("•••","Note options",()=>{});DockPanel.SetDock(menuBtn,Dock.Right);header.Children.Add(menuBtn);
  var menu=new ContextMenu();
  foreach(var k in new[]{"General","To-do list","Quote of the day"}) {string kind=k;var item=new MenuItem {Header=kind};item.Click+=(o,e)=>ChangeKind(kind);menu.Items.Add(item);}
  var colors=new MenuItem {Header="Background color"};menu.Items.Add(colors);
  foreach(var c in new[]{"#FFF1A8","#FFD2DF","#CDEDD6","#CDE4FF","#E7D6FF","#FFF9E8"}) {string col=c;var it=new MenuItem {Header=col,Background=StyleKit.Brush(col)};it.Click+=(o,e)=>{N.Bg=col;frame.Background=StyleKit.Brush(col);app.Schedule();};colors.Items.Add(it);}
  var inks=new MenuItem {Header="Text color"};menu.Items.Add(inks);
  foreach(var c in new[]{"#343044","#175DA8","#9D2845","#24633C","#7040A0","#111111"}) {string col=c;var it=new MenuItem {Header=col,Foreground=StyleKit.Brush(col)};it.Click+=(o,e)=>{N.Ink=col;RefreshInk();app.Schedule();};inks.Items.Add(it);}
  var move=new MenuItem {Header="Move note (drag top edge)"};move.Click+=(o,e)=>{MessageBox.Show("Drag the top edge of the note to move it.","PaperDock");};menu.Items.Add(move);
  menuBtn.Click+=(o,e)=>{menu.PlacementTarget=menuBtn;menu.IsOpen=true;};
  kindLabel=new TextBlock {Text=n.Kind,FontFamily=new FontFamily("Segoe Print"),FontSize=15,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Cursor=Cursors.SizeAll};header.Children.Add(kindLabel);
  header.MouseLeftButtonDown+=(o,e)=>{if(e.OriginalSource is Button || FindButton(e.OriginalSource as DependencyObject))return;try{DragMove();StyleKit.FitOnScreen(this);app.Schedule();}catch{}};
  Grid.SetRow(header,0);root.Children.Add(header);
  tools=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(8,0,4,3)};
  tools.Children.Add(StyleKit.Btn("H","Highlight selected text",()=>Format(TextElement.BackgroundProperty,StyleKit.Brush("#FFFF50"))));
  tools.Children.Add(StyleKit.Btn("U","Underline selected text",()=>{if(editor!=null){editor.Focus();EditingCommands.ToggleUnderline.Execute(null,editor);Changed();}}));
  tools.Children.Add(StyleKit.Btn("＋","Annotate selected text",Annotate));
  Grid.SetRow(tools,1);root.Children.Add(tools);
  body=new ContentControl {Margin=new Thickness(10,0,10,0),HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};Grid.SetRow(body,2);root.Children.Add(body);
  var bottom=new DockPanel {Height=20,Margin=new Thickness(8,0,4,3)};
  var grip=new Thumb {Width=18,Height=18,Cursor=Cursors.SizeNWSE,Template=GripTemplate()};DockPanel.SetDock(grip,Dock.Right);bottom.Children.Add(grip);
  grip.DragDelta+=(o,e)=>{Width=Math.Max(MinWidth,Width+e.HorizontalChange);Height=Math.Max(MinHeight,Height+e.VerticalChange);};grip.DragCompleted+=(o,e)=>app.Schedule();
  bottom.Children.Add(new TextBlock {Text="Drag corner to resize",FontSize=9,Foreground=StyleKit.Brush("#776B55"),VerticalAlignment=VerticalAlignment.Center});
  Grid.SetRow(bottom,3);root.Children.Add(bottom);
  frame=StyleKit.Frame(this,root,n.Bg,9);Content=frame;BuildBody();
  LocationChanged+=(o,e)=>{N.X=Left;N.Y=Top;app.Schedule();};
  SizeChanged+=(o,e)=>{N.W=Width;N.H=Height;app.Schedule();};
 }
 ControlTemplate GripTemplate() {var t=new ControlTemplate(typeof(Thumb));var f=new FrameworkElementFactory(typeof(TextBlock));f.SetValue(TextBlock.TextProperty,"◢");f.SetValue(TextBlock.ForegroundProperty,StyleKit.Brush("#897D65"));t.VisualTree=f;return t;}
 bool FindButton(DependencyObject d) {while(d!=null && d!=this){if(d is Button)return true;d=VisualTreeHelper.GetParent(d);}return false;}
 void Changed(){if(!loading)app.Schedule();}
 void BuildBody() {
  loading=true; editor=null;taskPanel=null;kindLabel.Text=N.Kind;
  if(N.Kind=="To-do list") {BuildTasks();}
  else {
   editor=new RichTextBox {Background=Brushes.Transparent,BorderThickness=new Thickness(0),FontFamily=new FontFamily("Segoe Print"),FontSize=16,Foreground=StyleKit.Brush(N.Ink),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(3),AcceptsTab=false};
   if(!String.IsNullOrEmpty(N.Body)) {try{var range=new TextRange(editor.Document.ContentStart,editor.Document.ContentEnd);using(var ms=new MemoryStream(Convert.FromBase64String(N.Body)))range.Load(ms,DataFormats.XamlPackage);}catch{editor.Document.Blocks.Clear();}}
   DataObject.AddPastingHandler(editor,(o,e)=>{if(e.DataObject.GetDataPresent(DataFormats.UnicodeText)){string plain=(string)e.DataObject.GetData(DataFormats.UnicodeText);e.CancelCommand();editor.Selection.Text=plain;}}); editor.Document.PagePadding=new Thickness(0);editor.TextChanged+=(o,e)=>Changed();body.Content=editor;
  }
  tools.Visibility=N.Kind=="To-do list"?Visibility.Collapsed:Visibility.Visible;loading=false;
 }
 void BuildTasks() {
  var panel=new DockPanel();var addRow=new DockPanel();
  var add=StyleKit.Btn("+","Add task",()=>{});DockPanel.SetDock(add,Dock.Right);addRow.Children.Add(add);
  var input=new TextBox {FontFamily=new FontFamily("Segoe Print"),FontSize=14,Background=Brushes.Transparent,BorderThickness=new Thickness(0,0,0,1),Foreground=StyleKit.Brush(N.Ink),ToolTip="Type a task and press Enter"};addRow.Children.Add(input);
  DockPanel.SetDock(addRow,Dock.Bottom);panel.Children.Add(addRow);
  var scroll=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto};taskPanel=new StackPanel();scroll.Content=taskPanel;panel.Children.Add(scroll);
  Action addTask=()=>{if(String.IsNullOrWhiteSpace(input.Text))return;N.Tasks.Add(new TaskItem {Text=input.Text.Trim()});input.Clear();FillTasks();Changed();};
  add.Click+= (o,e)=>addTask();input.KeyDown+=(o,e)=>{if(e.Key==Key.Enter){addTask();e.Handled=true;}};
  body.Content=panel;FillTasks();
 }
 void FillTasks() {
  taskPanel.Children.Clear();
  foreach(var task in N.Tasks.ToArray()) {
   var row=new DockPanel();var remove=StyleKit.Btn("×","Remove task",()=>{N.Tasks.Remove(task);FillTasks();Changed();});DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);
   var check=new CheckBox {IsChecked=task.Done,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,5,0)};DockPanel.SetDock(check,Dock.Left);row.Children.Add(check);
   var txt=new TextBox {Text=task.Text,FontFamily=new FontFamily("Segoe Print"),FontSize=14,Foreground=StyleKit.Brush(N.Ink),Background=Brushes.Transparent,BorderThickness=new Thickness(0),TextWrapping=TextWrapping.Wrap};row.Children.Add(txt);
   check.Checked+=(o,e)=>{task.Done=true;txt.TextDecorations=TextDecorations.Strikethrough;Changed();};
   check.Unchecked+=(o,e)=>{task.Done=false;txt.TextDecorations=null;Changed();};if(task.Done)txt.TextDecorations=TextDecorations.Strikethrough;
   txt.TextChanged+=(o,e)=>{task.Text=txt.Text;Changed();};taskPanel.Children.Add(row);
  }
 }
 void RefreshInk() {if(editor!=null)editor.Foreground=StyleKit.Brush(N.Ink);else if(N.Kind=="To-do list")BuildBody();}
 void Format(DependencyProperty prop,object val) {if(editor==null)return;editor.Focus();if(!editor.Selection.IsEmpty){editor.Selection.ApplyPropertyValue(prop,val);Changed();}}
 void Annotate() {
  if(editor==null)return;
  var dlg=new Window {Title="Add annotation",Width=320,Height=150,WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=this,Topmost=true};
  var p=new StackPanel {Margin=new Thickness(12)};var t=new TextBox {AcceptsReturn=false};p.Children.Add(new TextBlock {Text="Annotation for selected text"});p.Children.Add(t);
  var ok=StyleKit.Btn("Add","Add annotation",()=>{dlg.DialogResult=true;});p.Children.Add(ok);dlg.Content=p;
  var end=editor.Selection.End;
  if(dlg.ShowDialog()==true && !String.IsNullOrWhiteSpace(t.Text)) {var r=new TextRange(end,end);r.Text=" ["+t.Text.Trim()+"]";r.ApplyPropertyValue(TextElement.ForegroundProperty,StyleKit.Brush("#7040A0"));Changed();}
 }
 void ChangeKind(string k) {
  if(k==N.Kind)return;
  Sync();
  if(k=="Quote of the day" && (editor!=null ? String.IsNullOrWhiteSpace(new TextRange(editor.Document.ContentStart,editor.Document.ContentEnd).Text) : String.IsNullOrEmpty(N.Body))) {
   string[] quotes={"Well done is better than well said. — Benjamin Franklin","Hope is the thing with feathers. — Emily Dickinson","To thine own self be true. — William Shakespeare","Nothing can bring you peace but yourself. — Ralph Waldo Emerson","The only way out is through. — Robert Frost"};
   string q=quotes[DateTime.Today.DayOfYear%quotes.Length];N.Kind=k;BuildBody();editor.Document.Blocks.Clear();editor.Document.Blocks.Add(new Paragraph(new Run(q)));Changed();return;
  }
  N.Kind=k;BuildBody();Changed();
 }
 public void Sync() {
  N.X=Left;N.Y=Top;N.W=Width;N.H=Height;
  if(editor!=null) {try{using(var ms=new MemoryStream()){new TextRange(editor.Document.ContentStart,editor.Document.ContentEnd).Save(ms,DataFormats.XamlPackage);N.Body=Convert.ToBase64String(ms.ToArray());}}catch{}}
 }
}







