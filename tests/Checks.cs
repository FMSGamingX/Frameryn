using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Frameryn {
    partial class Shell {
        int checks;
        void Assert(bool value,string name) {
            if(!value)throw new InvalidOperationException("Test failed   "+name);
            checks++;
        }
        void Reject(Action action,string name) {
            try {action();} catch(InvalidDataException){checks++;return;} catch(IOException){checks++;return;}
            throw new InvalidOperationException("Accepted invalid input   "+name);
        }
        void Render(string file,int w,int h) {
            var root=(FrameworkElement)Content;
            root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
            var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            b.Render(root);
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(b));
            using(var stream=File.Create(file)) enc.Save(stream);
            Assert(new FileInfo(file).Length>3500,"render "+file);
        }
        static void Fixture(string dir,string file,string text) {
            var path=Path.Combine(dir,file);Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,text);
        }
        void Check(string dir) {
            machine=Machine.Read();ready=true;
            File.WriteAllText(Path.Combine(dir,"machine.txt"),machine.CPU+"\n"+machine.Drivers+"\n"+machine.Warning+"\n"+String.Join("\n",machine.Cards.Select(c=>c.Summary+" SM "+c.SM+" Tier "+c.Tier+" Wave "+c.WaveMin+"-"+c.WaveMax+" DXR "+c.RT)));
            Assert(machine.Threads>0 && machine.Ram>0,"system probe");
            for(int i=0;i<pages.Length;i++) {
                Navigate(i);Render(Path.Combine(dir,"page-"+i+".png"),1110,740);
            }
            S.Light=true;Palette();Navigate(0);Render(Path.Combine(dir,"light.png"),830,630);
            S.Light=false;Palette();Navigate(1);Render(Path.Combine(dir,"narrow.png"),740,520);
            foreach(var p in Profile.Presets()) {
                p.Validate();S.Current=p;lib.Save();
                Assert(new Library(lib.Root).State.Current.Name==p.Name,"preset "+p.Name);
            }
            Assert(Library.Read<Preferences>(lib.Settings+".bak").Current.Name=="High Quality","settings rollback");
            var bad=P.Copy();bad.Console="x --execute";Reject(()=>bad.Validate(),"console whitelist");
            bad=P.Copy();bad.Generator="fsr";Reject(()=>bad.Validate(),"generation without upscaler");
            string profile=Path.Combine(dir,"profile.json");Library.Write(profile,P);
            Assert(Library.Read<Profile>(profile).Resolution==P.Resolution,"profile round trip");
            string fake=Path.Combine(dir,"Mock build اختبار");
            Fixture(fake,Library.GameExe,"broken");
            Reject(()=>Library.CheckGame(fake),"truncated PE");
            File.Copy(typeof(Shell).Assembly.Location,Path.Combine(fake,Library.GameExe),true);
            Fixture(fake,"MicrosoftGame.config","<Game><TitleId>00000000</TitleId></Game>");
            Reject(()=>Library.CheckGame(fake),"wrong title");
            Fixture(fake,"MicrosoftGame.config","<Game><TitleId>0x7952 987A</TitleId></Game>");
            Reject(()=>Library.CheckGame(fake),"incomplete build");
            foreach(var f in new[]{"appdata0.rpf","levels.rpf","common.rpf",@"data\ttdb\graphics\ttdb_graphics.ttpf"})Fixture(fake,f,"TEST ONLY");
            Library.CheckGame(fake);S.Game=fake;
            var engine=Path.Combine(dir,"Mock runner","larp.exe");
            Fixture(Path.GetDirectoryName(engine),@"shader-replace\fake.dxil","fixture");
            File.Copy(typeof(Shell).Assembly.Location,engine,true);
            S.Runners.Add(new Runner{Path=engine,Sha=Library.Hash(engine)});lib.Activate(engine);
            var plan=lib.Plan(G,"unused");
            Assert(plan.Arguments=="run \""+Path.Combine(fake,Library.GameExe)+"\" --execute --console series-x","arguments preserve spaces");
            Assert(!plan.UseShellExecute && plan.EnvironmentVariables["LARP_FRAME_GENERATION"]=="off" && plan.EnvironmentVariables["LARP_NO_MODS"]=="1","controlled environment");
            Assert(plan.EnvironmentVariables["LARP_CACHE_DIR"].StartsWith(lib.Cache),"cache isolation");
            File.AppendAllText(engine,"changed");Reject(()=>lib.Plan(G,"unused"),"changed runner");
            if(File.Exists(Library.Bundled)) {
                lib.Activate("");S.Capture=true;
                var real=lib.Plan(G,Path.Combine(dir,"sample.csv"));
                Assert(real.EnvironmentVariables["FRAMERYN_TRACE"]!=null && S.Previous==engine,"runtime switch");
                real.Arguments="config";
                var log=Path.Combine(dir,"runtime-config.log");
                Assert(RunLogged(real,log)==0,"real config command");
                Assert(File.ReadAllText(log).Contains(fake) && File.ReadAllText(log).Contains(lib.Data),"UTF-8 and save path");
            }
            Fixture(lib.Data,@"saves\slot","old");Fixture(lib.Data,@"storage\sub\blob","kept");
            Fixture(lib.Data,"settings.ini","keep");
            var original=lib.Backup();
            var external=Path.Combine(dir,"external");
            Fixture(external,@"data\7952987A\saves\slot","new");lib.Import(external);
            Assert(File.ReadAllText(Path.Combine(lib.Data,@"saves\slot"))=="new","save import");
            Assert(File.ReadAllText(Path.Combine(lib.Data,@"storage\sub\blob"))=="kept","absent area preserved");
            lib.Import(original);Assert(File.ReadAllText(Path.Combine(lib.Data,@"saves\slot"))=="old","restore");
            Reject(()=>lib.Import(Path.Combine(dir,"absent")),"bad save path");
            Assert(File.ReadAllText(Path.Combine(lib.Data,"settings.ini"))=="keep","settings isolated");
            var known=Enumerable.Repeat(10.0,1000).ToArray();known[3]=110;
            var f0=Frames.Analyze(known,"fixture");
            Assert(Math.Abs(f0.AverageFps-1000/10.1)<0.00001 && f0.Low1==50 && f0.Low01==1000.0/110 && f0.P99Ms==10 && f0.Over50Ms==1,"tail statistics");
            Assert(!Frames.Analyze(new[]{5.0},"small").Low1.HasValue,"small sample");
            Reject(()=>Frames.Analyze(new[]{Double.NaN},"invalid"),"NaN");
            string csv=Path.Combine(dir,"trace.csv");
            File.WriteAllText(csv,"TitleFrame,FrameUs,PresentCount\n1,20000,2\n2,20000,4\n");
            Assert(Frames.Load(csv).AverageFps==50 && Frames.Load(csv).PresentRate==100,"present rate separate");
            File.AppendAllText(csv,"4,20000,6\n");Reject(()=>Frames.Load(csv),"gap");
            var restored=new Library(lib.Root);File.WriteAllText(restored.Settings,"{");
            Assert(new Library(lib.Root).Notice.Length>0,"settings recovery");
            File.WriteAllText(Path.Combine(dir,"passed.txt"),checks+" checks passed");
        }
    }
}
