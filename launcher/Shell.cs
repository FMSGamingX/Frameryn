using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

[assembly: AssemblyTitle("Frameryn")]
[assembly: AssemblyProduct("Frameryn • LARP Runtime & Launcher")]
[assembly: AssemblyCompany("FMS Gaming")]
[assembly: AssemblyCopyright("© 2026 FMS Gaming • github.com/FMSGaming")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]

namespace Frameryn {
    partial class Shell : Window {
        public const string Version="0.1.0 preview";
        readonly Library lib;
        Preferences S { get { return lib.State; } }
        Profile P { get { return S.Current; } }
        Machine machine=new Machine();
        Adapter G { get { return machine.GPU; } }
        readonly StackPanel body = new StackPanel();
        readonly TextBlock status = new TextBlock();
        readonly StackPanel links = new StackPanel();
        readonly ScrollViewer view = new ScrollViewer();
        readonly string[] pages={"Home","Graphics","Performance","Profiles","Hardware","Builds & runtimes","Save manager","Benchmarks","Diagnostics","Updates","Settings","About & licenses"};
        readonly string[] icons={"\uE80F","\uE7F4","\uE945","\uE77B","\uE950","\uE7B8","\uE74E","\uE9D2","\uE9D9","\uE895","\uE713","\uE946"};
        int tab;
        bool ready, busy, test;
        string latest="", info="";
        Frames metrics;
        static SolidColorBrush ColorOf(string hex) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
        Brush C(string name) {return name.StartsWith("#")?ColorOf(name):(Brush)FindResource(name);}
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int v,int cb);
        void Palette() {
            string[] names={"Canvas","Nav","Panel","Edge","Control","Ink","Dim","Accent","Selected","Button","OnButton","Warn"};
            string[] values=S.Light ? new[]{"#F3F6F8","#FFFFFF","#FFFFFF","#DCE5E7","#E7EEF0","#102A30","#496169","#006953","#D6F1EA","#006953","#FFFFFF","#8B470B"}
                : new[]{"#0D1217","#10161D","#151D25","#26323B","#25323D","#F1F6F8","#A0B2C0","#75EAC7","#1A3635","#75EAC7","#092822","#FFC68B"};
            for(int i=0;i<names.Length;i++) Resources[names[i]]=ColorOf(values[i]);
            Background=C("Canvas");Foreground=C("Ink");
            status.Foreground=C("Dim");
            int dark=S.Light?0:1;
            var handle=new WindowInteropHelper(this).Handle;
            if(handle!=IntPtr.Zero) DwmSetWindowAttribute(handle,20,ref dark,4);
        }
        public Shell(Library store,bool testing) {
            lib=store;test=testing;
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))
                Resources=(ResourceDictionary)XamlReader.Load(input);
            Title="Frameryn    •    FMS Gaming";
            FontFamily=new FontFamily("Segoe UI");FontSize=14;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Width=Math.Min(1136,SystemParameters.WorkArea.Width);Height=Math.Min(775,SystemParameters.WorkArea.Height);
            MinWidth=740;MinHeight=520;
            UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            Palette();
            var frame=new Grid(); frame.SetResourceReference(Grid.BackgroundProperty,"Canvas"); Content=frame;
            frame.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(209)});
            frame.ColumnDefinitions.Add(new ColumnDefinition());
            var nav=new Border{BorderThickness=new Thickness(0,0,1,0)};
            nav.SetResourceReference(Border.BackgroundProperty,"Nav");nav.SetResourceReference(Border.BorderBrushProperty,"Edge");
            frame.Children.Add(nav);
            var dock=new DockPanel();nav.Child=dock;
            var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(24,24,0,24)};
            var mark=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0 25 L12 3 33 3 29 10 16 10 8 25Z M13 25 L19 14 28 14 24 21 21 21 19 25Z"),Width=33,Height=28};
            mark.SetResourceReference(System.Windows.Shapes.Path.FillProperty,"Accent");
            brand.Children.Add(mark);
            var word=T("Frameryn",21,"Ink",true);word.Margin=new Thickness(8,0,0,0);
            word.SetResourceReference(TextBlock.ForegroundProperty,"Ink");brand.Children.Add(word);
            DockPanel.SetDock(brand,Dock.Top);dock.Children.Add(brand);
            var credit=T("FMS Gaming   /   v0.1.0",12,"Dim");credit.Margin=new Thickness(25,14,0,18);credit.SetResourceReference(TextBlock.ForegroundProperty,"Dim");
            DockPanel.SetDock(credit,Dock.Bottom);dock.Children.Add(credit);
            dock.Children.Add(new ScrollViewer{Content=links,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            var main=new DockPanel();Grid.SetColumn(main,1);frame.Children.Add(main);
            status.Margin=new Thickness(32,10,24,14);status.FontSize=12;status.TextWrapping=TextWrapping.Wrap;
            AutomationProperties.SetName(status,"Launcher status");
            DockPanel.SetDock(status,Dock.Bottom);main.Children.Add(status);
            view.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;view.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
            body.MaxWidth=1100;body.Margin=new Thickness(32,24,32,10);view.Content=body;main.Children.Add(view);
            SizeChanged+=(o,e)=>{body.Margin=new Thickness(ActualWidth<920?18:32,24,ActualWidth<920?18:32,10);};
            SourceInitialized+=(o,e)=>Palette();
            if(!test) Loaded+=async (o,e)=>{
                try {
                    machine=await Task.Run(()=>Machine.Read()); ready=true;
                    if(!File.Exists(lib.Settings)) S.Current=Profile.Presets()[machine.Suggested];
                    if(S.Games.Count==0) S.Games.AddRange(await Task.Run(()=>Library.Discover()));
                    Navigate(tab);
                    Say(lib.Notice!=""?lib.Notice:machine.Warning);
                } catch(Exception err) {Say(err.Message,true);}
            };
            Navigate(0);Say("Checking your system…");
        }
        TextBlock T(string s,double size=14,string color="Ink",bool strong=false) {
            return new TextBlock{Text=s,FontSize=size,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,
                Foreground=C(color),TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        }
        void Say(string text="",bool error=false) {
            status.Text=String.IsNullOrEmpty(text)?(busy?"Runtime active   ·   Save and cache tools are locked":"Settings save automatically   ·   "+(Library.Portable?"Portable":"Local storage")):text;
            status.Foreground=C(error?"Warn":"Dim");
        }
        void Guard(Action action) {try {action();} catch(Exception e) {Say(e.Message,true);}}
        Button B(string text,Action action,bool primary=false,string tip=null) {
            var b=new Button{Content=text,ToolTip=tip??text,VerticalAlignment=VerticalAlignment.Center};
            if(primary) {b.Background=C("Button");b.Foreground=C("OnButton");}
            b.Click+=(o,e)=>Guard(action);return b;
        }
        static DockPanel Split(UIElement left,UIElement right) {
            var dock=new DockPanel{LastChildFill=true};
            if(right!=null) {DockPanel.SetDock(right,Dock.Right);dock.Children.Add(right);}
            dock.Children.Add(left);return dock;
        }
        static WrapPanel Actions(params Button[] items) {
            var wrap=new WrapPanel{Margin=new Thickness(0,10,0,0)};
            foreach(var b in items){b.Margin=new Thickness(0,0,9,7);wrap.Children.Add(b);}
            return wrap;
        }
        Border Box(UIElement child,int pad=17) {
            return new Border{Child=child,CornerRadius=new CornerRadius(11),Background=C("Panel"),BorderBrush=C("Edge"),
                BorderThickness=new Thickness(1),Padding=new Thickness(pad),Margin=new Thickness(0,0,0,10)};
        }
        void Section(string name) {
            var s=T(name,17,"Ink",true);s.Margin=new Thickness(0,13,0,12);body.Children.Add(s);
        }
        void Row(string name,string detail,FrameworkElement action=null) {
            var desc=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            desc.Children.Add(T(name,14,"Ink",true));
            if(detail!=""){var line=T(detail,13,"Dim");line.Margin=new Thickness(0,4,0,0);desc.Children.Add(line);}
            if(action!=null) {action.Margin=new Thickness(16,0,0,0); AutomationProperties.SetName(action,name);}
            body.Children.Add(Box(Split(desc,action)));
        }
        void Field(string title,string help,string value,string[] options,Action<string> set,bool edit=true) {
            var pick=new ComboBox{ItemsSource=options,SelectedItem=value,Width=170,Height=37,VerticalAlignment=VerticalAlignment.Center,ToolTip=help};
            if(pick.SelectedIndex<0) pick.Text="Unavailable";
            pick.SelectionChanged+=(o,e)=>Guard(()=>{
                if(pick.SelectedItem==null) return;
                set((string)pick.SelectedItem);
                if(edit) P.Name="Custom";
                lib.Save();Navigate(tab,false); Say("Saved   ·   "+title);
            });
            Row(title,help,pick);
        }
        void Switch(string title,string help,bool enabled,Action<bool> set,bool edit=false) {
            Field(title,help,enabled?"On":"Off",new[]{"Off","On"},v=>set(v=="On"),edit);
        }
        void Navigate(int id,bool reset=true) {
            tab=id;
            links.Children.Clear();
            for(int i=0;i<pages.Length;i++) {
                int dest=i;
                if(i==1||i==5||i==9) {
                    var label=T(i==1?"CONFIGURE":i==5?"MANAGE":"APPLICATION",10.5,"Dim",true);
                    label.Margin=new Thickness(26,17,0,6);links.Children.Add(label);
                }
                bool on=id==i;
                var b=B(pages[i],()=>Navigate(dest));b.HorizontalContentAlignment=HorizontalAlignment.Left;
                b.Margin=new Thickness(12,1,12,1);b.Padding=new Thickness(13,7,2,7);
                b.Background=on?C("Selected"):Brushes.Transparent;
                var line=new StackPanel{Orientation=Orientation.Horizontal};
                var glyph=T(icons[i],16,on?"Accent":"Dim");glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");glyph.Width=30;
                line.Children.Add(glyph);line.Children.Add(T(pages[i],13.3,on?"Accent":"Dim",on));b.Content=line;
                AutomationProperties.SetName(b,pages[i]);
                links.Children.Add(b);
            }
            body.Children.Clear();
            var heading=Split(T(pages[id],28,"Ink",true),T(busy?"●   Runtime active":ready?"●   "+(Library.Portable?"Portable":"Local")+"   /   "+Version:"Checking hardware…",12,busy?"Accent":"Dim"));
            heading.Margin=new Thickness(0,0,0,21);body.Children.Add(heading);
            Action[] render={Home,Graphics,Performance,Profiles,Hardware,Runtimes,Saves,Bench,Diagnostics,Updates,Settings,About};
            render[id]();
            if(reset) {
                view.ScrollToTop(); Say();
                if(!S.ReduceMotion && !test && SystemParameters.ClientAreaAnimation)
                    body.BeginAnimation(OpacityProperty,new DoubleAnimation(.66,1,TimeSpan.FromMilliseconds(130)));
            }
        }
        static string Pick(string filter,string title) {
            var d=new OpenFileDialog{Filter=filter,Title=title,CheckFileExists=true};
            return d.ShowDialog()==true?d.FileName:null;
        }
        static string Folder(string prompt) {
            using(var d=new System.Windows.Forms.FolderBrowserDialog{Description=prompt,ShowNewFolderButton=false}) {
                return d.ShowDialog()==System.Windows.Forms.DialogResult.OK?d.SelectedPath:null;
            }
        }
        static void Open(string path) {
            if(!File.Exists(path) && !Directory.Exists(path)) throw new IOException("Path is unavailable. "+path);
            if(File.Exists(path)) Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+path+"\"");
            else Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
        }
        static void Browse(string path) {Directory.CreateDirectory(path);Open(path);}
        bool Confirm(string msg) {return MessageBox.Show(this,msg,"Frameryn",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
        void RequireIdle() {if(busy) throw new InvalidOperationException("Close the active runtime first.");}
        void AddGame() {
            RequireIdle();
            string path=Pick("Game executable|"+Library.GameExe,"Select "+Library.GameExe);
            if(path==null) return;
            string dir=Path.GetDirectoryName(path);
            var version=Library.CheckGame(dir);
            if(!S.Games.Contains(dir)) S.Games.Add(dir);
            S.Game=dir;lib.Save();Navigate(tab);Say("Required files present   ·   "+version+"   ·   Runtime compatibility untested");
        }
        [STAThread]
        public static int Main(string[] args) {
            var self=args.Length==2 && args[0]=="--self-test";
            var qa=self?args[1]:null;
            try {
                if(self) {
                    if(Directory.Exists(qa)) return 2;
                    Directory.CreateDirectory(qa);
                }
                using(var single=new Mutex(false,@"Local\FMSGaming.Frameryn."+Library.Hash(Assembly.GetExecutingAssembly().Location).Substring(0,10))) {
                    if(!self && !single.WaitOne(0)) {MessageBox.Show("Frameryn is already open.");return 0;}
                    var app=new Application();
                    var store=new Library(self?Path.Combine(qa,"User"):null);
                    var shell=new Shell(store,self);
                    if(self) {shell.Check(qa);return 0;}
                    app.Run(shell);return 0;
                }
            } catch(Exception e) {
                if(self) File.WriteAllText(Path.Combine(qa,"failure.txt"),e.ToString());
                else MessageBox.Show(e.Message,"Frameryn",MessageBoxButton.OK,MessageBoxImage.Error);
                return 1;
            }
        }
    }
}
