using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Frameryn {
    partial class Shell {
        string EngineName {get {return S.Engine==""?"Frameryn 0.1.0":Path.GetFileName(S.Engine);}}
        void Home() {
            bool chosen=S.Game!="";
            var hero=new Grid{Height=254,Margin=new Thickness(0,0,0,10)};
            hero.Children.Add(new Horizon());
            var intro=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(27,0,0,0)};
            intro.Children.Add(T("F R A M E R Y N     /     W I N D O W S   x 6 4",11,"#92E7D1",true));
            var name=T(busy?"In session":chosen?"Ready to launch":"Set up your game",ActualWidth>950?32:27,"#F4FFFB",true);
            name.Margin=new Thickness(0,10,0,7); intro.Children.Add(name);
            var sub=T(busy?"Return to the game to finish this session.":chosen?EngineName+"   ·   "+P.Console.ToUpperInvariant():"Select your game folder to connect a build.\nYou can tune a profile before installation.",13.5,"#C6DBDB");
            sub.Margin=new Thickness(0,0,0,20);intro.Children.Add(sub);
            var launch=B(busy?"View diagnostics":chosen?"▶    Launch game":"＋    Add game",()=>{if(busy) Navigate(8);else if(chosen) Launch();else AddGame();},true);
            launch.IsEnabled=!chosen||ready;launch.HorizontalAlignment=HorizontalAlignment.Left;launch.Padding=new Thickness(20,10,20,10);
            launch.Background=ColorOf("#86EFD0");launch.Foreground=ColorOf("#092822");intro.Children.Add(launch);
            hero.Children.Add(intro);body.Children.Add(hero);
            Section("Launch configuration");
            var p=new Grid();
            for(int i=0;i<3;i++)p.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(i==0?1.26:1,GridUnitType.Star)});
            string[] labels={"Profile","Output","Frame cap"};
            string[] values={P.Name,P.Resolution.Replace("x"," × "),P.Cap=="Title default"?P.Cap:P.Cap+" FPS"};
            int[] target={3,1,2};
            for(int i=0;i<3;i++) {
                int dest=target[i];
                var detail=new StackPanel();
                detail.Children.Add(T(labels[i],12,"Dim"));
                var value=T(values[i],16,"Ink",true);value.Margin=new Thickness(0,6,0,0);detail.Children.Add(value);
                var edit=B(labels[i],()=>Navigate(dest));edit.Content=Split(detail,T("›",22,"Dim"));edit.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                edit.Padding=new Thickness(14,13,14,13);edit.Background=C("Panel");
                edit.Margin=new Thickness(0,0,i==2?0:9,0);Grid.SetColumn(edit,i);p.Children.Add(edit);
                System.Windows.Automation.AutomationProperties.SetName(edit,labels[i]+" "+values[i]);
            }
            body.Children.Add(p);Section("System");
            Row(ready?G.Summary:"Detecting graphics adapters…",ready?machine.CPU+"   ·   "+machine.Ram+" GiB RAM":"Reading Direct3D capabilities",B("Hardware",()=>Navigate(4)));
            Row(EngineName,File.Exists(lib.Engine)?"Runtime installed   ·   "+(chosen?S.Game:"No game linked"):"Runtime file missing",B("Manage",()=>Navigate(5)));
        }
        void Graphics() {
            Field("Console preset","Series S uses less graphics memory. Series X targets higher detail.",P.Console,new[]{"series-s","series-x"},v=>P.Console=v);
            Field("Output resolution","The internal resolution depends on the rendering mode.",P.Resolution,Profile.Sizes,v=>P.Resolution=v);
            Section("Reconstruction");
            var options=lib.Upscalers(G);
            Field("Upscaler",options.Contains(P.Upscaler)?"Off uses the game’s own scaling. Install compatible vendor files to add options.":"Saved mode unavailable. Select an installed provider.",P.Upscaler,options,v=>{P.Upscaler=v;P.Generator="off";});
            if(G.Nvidia && P.Console=="series-s" && P.Upscaler=="off")
                Row("Series S on NVIDIA","LarpCity reports a possible black 3D scene with the built-in scaler. If you see this, try a compatible provider before benchmarking.",B("Provider guide",()=>Open(Path.Combine(Library.Base,@"Docs\Components.md"))));
            if(P.Upscaler!="off" && options.Contains(P.Upscaler)) {
                Field("Render scale","Native requests a 1:1 input. Verify the actual size in the runtime.",P.Scale,Profile.Scales,v=>P.Scale=v);
                Field("Frame generation","Additional presents are reported separately from rendered frames.",P.Generator,lib.Generators(G,P),v=>{P.Generator=v;P.Ratio="2x";});
                if(P.Generator!="off") Field("Output multiplier","Subject to driver and runtime approval.",P.Ratio,lib.Multipliers(G,P),v=>P.Ratio=v);
            }
            if(G.Nvidia) Field("NVIDIA Reflex","Requests low latency from the driver. Boost can increase power use.",P.Reflex,new[]{"off","on","boost"},v=>P.Reflex=v);
            Row("Optional components","Local files and GPU features determine the choices. The driver makes the final support check.",B("Manage",()=>Navigate(9)));
        }
        void Performance() {
            Field("Frame-rate cap","Set a target you can sustain. A high cap can expose frame-time spikes.",P.Cap,Profile.Caps,v=>P.Cap=v);
            Switch("Even pacing","Wait at least one target interval between starts. This can reduce catch-up bursts.",P.Even,v=>P.Even=v,true);
            Field("Pipeline workers","More workers may speed up loading and increase peak memory use. Auto respects the runtime budget.",P.Workers,Profile.Jobs,v=>P.Workers=v);
            Field("Performance overlay","Press F9 in Frameryn to cycle through live frame and memory statistics.",P.Overlay,new[]{"off","mini","medium"},v=>P.Overlay=v);
            Switch("Record title frames","Frameryn only. Save intervals and the cumulative present count to the logs folder.",S.Capture,v=>S.Capture=v);
            Row("Shader and pipeline cache","Each runtime uses its own cache. Start fresh by moving the current cache aside. Compilation will run again.",B("Archive cache",()=>{
                RequireIdle();
                if(!Directory.Exists(lib.Cache)) {Say("No cached data yet.");return;}
                if(Confirm("Move all Frameryn caches to a dated archive? The next launch may take longer.")) {
                    Directory.Move(lib.Cache,lib.Cache+"-"+Library.Stamp());Say("Cache archived. Saved games are unchanged.");
                }
            }));
        }
        void Apply(Profile p) {
            p.Validate();S.Current=p.Copy();lib.Save();Navigate(3,false);
            Say("Active profile   ·   "+p.Name);
        }
        void Profiles() {
            var field=new TextBox{Text=P.Name=="Custom"?"My profile":P.Name,MaxLength=56,Width=185,Height=37,Padding=new Thickness(9,7,9,0),
                Background=C("Control"),Foreground=C("Ink"),BorderBrush=C("Edge"),CaretBrush=C("Accent"),Margin=new Thickness(0,0,8,7)};
            System.Windows.Automation.AutomationProperties.SetName(field,"Profile name");
            Row("Active   ·   "+P.Name,P.Console+"   /   "+P.Resolution+"   /   "+P.Upscaler+"   /   "+P.Cap,B("Edit graphics",()=>Navigate(1)));
            var actions=Actions(B("Save as",()=>{
                var next=P.Copy();next.Name=field.Text.Trim();next.Validate();
                var prior=S.Saved.Find(x=>String.Equals(x.Name,next.Name,StringComparison.OrdinalIgnoreCase));
                if(prior!=null && !Confirm("Replace your saved profile “"+next.Name+"”?")) return;
                if(prior!=null) S.Saved.Remove(prior);
                S.Saved.Add(next);Apply(next);
            },true),B("Import",()=>{
                var file=Pick("Profile JSON|*.json","Import a profile");
                if(file==null)return;
                var item=Library.Read<Profile>(file);item.Validate();
                if(S.Saved.Any(p=>String.Equals(p.Name,item.Name,StringComparison.OrdinalIgnoreCase))) throw new IOException("A saved profile already has this name.");
                S.Saved.Add(item);Apply(item);
            }),B("Export active",()=>{
                var d=new SaveFileDialog{Filter="Profile JSON|*.json",FileName="Frameryn-profile.json"};
                if(d.ShowDialog()==true){Library.Write(d.FileName,P);Say("Profile exported.");}
            }));
            actions.Children.Insert(0,field);body.Children.Add(actions);
            if(S.Saved.Count>0) Section("Your profiles");
            foreach(var p in S.Saved) Row(p.Name,p.Resolution+"   ·   "+p.Console+"   ·   "+p.Cap,B("Apply",()=>Apply(p)));
            Section("Presets");
            var presets=Profile.Presets();
            for(int i=0;i<presets.Length;i++) {
                var item=presets[i];
                Row(item.Name+(ready && machine.Suggested==i?"   ·   Recommended":""),item.Console+"   ·   "+item.Resolution+"   ·   "+item.Cap+" FPS",B("Apply",()=>Apply(item)));
            }
        }
        void Hardware() {
            if(!ready){Row("Checking your system","Reading hardware and display information.");return;}
            if(machine.Warning!="") Row("Hardware check",machine.Warning);
            Row(machine.CPU,machine.Threads+" logical processors   ·   "+machine.Ram+" GiB installed RAM   ·   "+(G.AVX2!=0?"AVX2 detected":"AVX2 unconfirmed"));
            Row("Primary display",G.Screen);
            Section("Graphics adapters");
            foreach(var card in machine.Cards)
                Row(card.Summary,"Shader model "+(card.SM/10.0).ToString("0.0")+"   ·   Binding tier "+card.Tier+"   ·   Wave lanes "+card.WaveMin+"–"+card.WaveMax+"   ·   DXR "+(card.RT==0?"unavailable":(card.RT/10.0).ToString("0.0"))+"   ·   Enhanced barriers "+(card.Barriers!=0?"yes":"no"));
            Row("Display drivers",machine.Drivers.Trim());
            var rec=Profile.Presets()[machine.Suggested];
            Row("Suggested starting point   ·   "+rec.Name,"Based on the first high-performance adapter, dedicated memory, RAM and display size. The game may select a different GPU.",B("Apply profile",()=>Apply(rec)));
        }
        void Runtimes() {
            Row("Game builds",S.Game==""?"Choose an executable in a complete game folder.":S.Game,B("Add build",AddGame,true));
            body.Children.Add(Actions(B("Find installed builds",Scan),B("Validate selection",()=>{
                Say("Required files and x64 header present   ·   "+Library.CheckGame(S.Game)+"   ·   Integrity unverified");
            })));
            if(S.Game!="") body.Children.Add(Actions(B("Inspect build ID",()=>Report("inspect \""+Path.Combine(S.Game,Library.GameExe)+"\""))));
            foreach(var dir in S.Games) Row(dir,dir==S.Game?"Selected":"Local build",dir==S.Game?null:B("Select",()=>{
                RequireIdle();Library.CheckGame(dir);S.Game=dir;lib.Save();Navigate(tab);
            }));
            Section("Runtime versions");
            Row("Frameryn "+Version,S.Engine==""?"Selected   ·   System Direct3D 12":"Bundled runtime",S.Engine==""?null:B("Select",()=>Activate("")));
            foreach(var r in S.Runners) Row(r.ToString(),r.Path+(S.Engine==r.Path?"   ·   Selected":""),S.Engine==r.Path?null:B("Select",()=>Activate(r.Path)));
            body.Children.Add(Actions(B("Register local runtime",Register),B("Open runtime folder",()=>Open(lib.Bin))));
            if(S.Previous!=S.Engine) body.Children.Add(Actions(B("Roll back to previous",()=>Activate(S.Previous))));
        }
        async void Scan() {
            Say("Checking common game folders…");
            try {
                var dirs=await Task.Run(()=>Library.Discover());
                foreach(string dir in dirs) if(!S.Games.Contains(dir)) S.Games.Add(dir);
                lib.Save();Navigate(tab);Say(dirs.Length+" candidate folders found. Select a build to verify its files.");
            } catch(Exception e){Say(e.Message,true);}
        }
        void Activate(string path) {RequireIdle();lib.Activate(path);Navigate(tab);}
        void Register() {
            RequireIdle();
            string file=Pick("LARP-compatible runtime|larp.exe;vodka.exe","Select a trusted local runtime");
            if(file==null || file==Library.Bundled)return;
            Library.CheckRuntime(file);
            var r=new Runner{Path=file,Sha=Library.Hash(file)};
            if(!Confirm("Trust this local executable and its companion files? They will run with your Windows account.\n\n"+file+"\n\nSHA-256   "+r.Sha))return;
            S.Runners.RemoveAll(x=>x.Path==file);S.Runners.Add(r);Activate(file);lib.Save();
        }
        void Saves() {
            Switch("Back up before launch","Keep dated copies of saves and storage before starting any runtime.",S.AutoBackup,v=>S.AutoBackup=v);
            Row("Managed saves","All selected runtimes share this launcher’s title folder. Import a LarpCity or VODKA data folder to bring saves across.",B("Open folder",()=>Browse(lib.Data)));
            body.Children.Add(Actions(B("Back up now",()=>{
                RequireIdle();string saved=lib.Backup();Navigate(tab);Say(saved==null?"No saves found yet.":"Backup created.");
            },true),B("Import saves",()=>{
                RequireIdle();string folder=Folder("Choose a LarpCity or VODKA title or data folder");
                if(folder!=null) Restore(folder);
            }),B("Open backups",()=>Browse(lib.History))));
            Section("Restore points   ·   UTC");
            var list=Directory.Exists(lib.History)?Directory.GetDirectories(lib.History).Where(x=>!x.EndsWith(".partial")).OrderByDescending(x=>x).ToArray():new string[0];
            if(list.Length==0) Row("No backups yet","Your first backup will appear here after a save is available.");
            foreach(string dir in list.Take(20)) Row(Path.GetFileName(dir),"Local backup",B("Restore",()=>Restore(dir)));
        }
        void Restore(string folder) {
            RequireIdle();
            if(Confirm("Back up current saves, then replace the matching save folders with this copy?\n\n"+folder)) {
                lib.Import(folder);Navigate(tab);Say("Save folders restored. Existing configuration was kept.");
            }
        }
        void Bench() {
            Row("Frame-time analysis","Load a title trace or a CSV with one FrameMs column. Synthetic data checks the calculations only.",B("Open CSV",()=>{
                string f=Pick("Frame intervals|*.csv","Open a frame trace");if(f!=null) LoadTrace(f);
            },true));
            body.Children.Add(Actions(B("Synthetic check",()=>{metrics=Frames.Synthetic();Navigate(7);}),B("Open logs",()=>Browse(lib.Logs)),B("Comparison guide",()=>Open(Path.Combine(Library.Base,@"Docs\Benchmark.md")))));
            if(metrics!=null) {
                var f=metrics;
                Section(f.Source+"   ·   "+f.Count.ToString("N0")+" intervals");
                Row("Average   /   1% low   /   0.1% low",Frames.Rate(f.AverageFps)+"   /   "+Frames.Rate(f.Low1)+"   /   "+Frames.Rate(f.Low01)+" FPS   ·   Lows require 100 and 1,000 samples");
                Row("99th   /   99.9th   /   longest",String.Format("{0:0.00}   /   {1:0.00}   /   {2:0.00} ms     ·     {3} over 50 ms",f.P99Ms,f.P999Ms,f.WorstMs));
                if(f.PresentRate.HasValue) Row("All presents   ·   includes generated frames",Frames.Rate(f.PresentRate)+" per second. Driver interpolation may be invisible.");
            }
            Section("Captured sessions");
            var files=Directory.Exists(lib.Logs)?Directory.GetFiles(lib.Logs,"*.csv").OrderByDescending(x=>x).Take(5).ToArray():new string[0];
            if(files.Length==0) Row("No title captures yet","Turn on title recording under Performance and run the bundled runtime.",B("Performance",()=>Navigate(2)));
            foreach(var file in files) Row(Path.GetFileName(file),"Frameryn trace",B("Analyze",()=>LoadTrace(file)));
        }
        void LoadTrace(string file) {RequireIdle();metrics=Frames.Load(file);Navigate(7);}
        void Diagnostics() {
            Row("Preflight",info==""?"Check runtime files, graphics dependencies and the selected game.":info,B("Run checks",()=>{
                var checks=new System.Collections.Generic.List<string>();
                Action<string,Action> run=(title,fn)=>{try{fn();checks.Add(title+"   ·   Passed");}catch(Exception e){checks.Add(title+"   ·   "+e.Message);}};
                run("Game files",()=>Library.CheckGame(S.Game));run("Runtime files",()=>Library.CheckRuntime(lib.Engine));
                run("Profile",()=>P.Validate());
                checks.Add("Adapters   ·   "+(machine.Warning==""?G.Summary:machine.Warning));
                checks.Add("Upscalers   ·   "+String.Join(", ",lib.Upscalers(G)));
                if(G.Nvidia && P.Console=="series-s" && P.Upscaler=="off") checks.Add("Check the 3D scene for a black image. See Graphics for alternatives.");
                info=String.Join("\n",checks);Navigate(tab);
            },true));
            Row("Local logs",latest==""?"Launch output, crash reports and exit codes stay on this PC.":latest,B("Open logs",()=>Browse(lib.Logs)));
            body.Children.Add(Actions(B("Detailed hardware advice",()=>Report("recommend"))));
            if(Directory.Exists(lib.Logs)) foreach(var file in Directory.GetFiles(lib.Logs,"*.log").OrderByDescending(x=>x).Take(8))
                Row(Path.GetFileName(file),new FileInfo(file).Length/1024+" KiB",Actions(B("Read",()=>Open(file)),B("Startup report",()=>Report("startup-report --log \""+file+"\""))));
        }
        void Updates() {
            Row("Frameryn "+Version,"Private preview. Register trusted builds side by side for local updates and rollback.",B("Manage versions",()=>Navigate(5)));
            Row("Installation integrity","Check packaged files against the local SHA-256 manifest. This detects changed files. It cannot verify the publisher.",B("Verify files",()=>{
                int count=0;
                foreach(string line in File.ReadAllLines(Path.Combine(Library.Base,"SHA256SUMS.txt"))) {
                    var path=Path.GetFullPath(Path.Combine(Library.Base,line.Substring(66)));
                    if(!path.StartsWith(Library.Base,StringComparison.OrdinalIgnoreCase) || Library.Hash(path)!=line.Substring(0,64))
                        throw new IOException("Changed or missing file   ·   "+Path.GetFileName(path));
                    count++;
                }
                if(count==0) throw new IOException("Empty manifest.");
                Say(count+" installed files match the package manifest.");
            }));
            Section("Graphics components");
            Row("Local provider files","Use the component guide to install optional signed DLSS and FSR libraries. Select Graphics again to rescan.",B("Read guide",()=>Open(Path.Combine(Library.Base,@"Docs\Components.md"))));
            Row("Active runtime",lib.Bin,B("Open folder",()=>Open(lib.Bin)));
        }
        void Settings() {
            Switch("Light theme","Change launcher colors.",S.Light,v=>{S.Light=v;Palette();});
            Switch("Reduce motion","Turn off page transitions.",S.ReduceMotion,v=>S.ReduceMotion=v);
            Row(Library.Portable?"Portable user folder":"Local user folder",lib.Root,B("Open folder",()=>Browse(lib.Root)));
            Row("Configuration backup","The previous JSON configuration is kept on every save.",B("Restore previous",()=>{
                RequireIdle();var prior=Library.Read<Preferences>(lib.Settings+".bak");prior.Validate();
                if(Confirm("Restore the previous settings, profiles and local paths?")) {lib.State=prior;lib.Save();Palette();Navigate(tab);}
            }));
        }
        void About() {
            Row("Frameryn   ·   "+Version,"Performance tools and compatibility runtime for Windows x64.\nProject owner   ·   FMS Gaming   /   GitHub @FMSGaming");
            Row("Runtime credits","CNF, VIctory, LarpCity and contributors. The comparison study also covers skuza’s VODKA and iceboerg00’s larp-amd.",B("Attribution",()=>Open(Path.Combine(Library.Base,@"Docs\Credits.md"))));
            Row("GPL-3.0-or-later","Source and changes are provided with this preview. No game files or vendor graphics libraries are included.",B("License",()=>Open(Path.Combine(Library.Base,"LICENSE.txt"))));
        }
    }
}
