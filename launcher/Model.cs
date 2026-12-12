// Frameryn • FMS Gaming (FMSGaming) • GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Frameryn {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Adapter {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Name;
        public uint Vendor, MiB, SM, Tier, RT, WaveMin, WaveMax, Hz, Width, Height, AVX2, Barriers;
        public bool Nvidia { get { return Vendor == 0x10de; } }
        public bool Modern { get { return Barriers!=0 && SM >= 66 && Tier >= 3 && WaveMin > 0 && WaveMin <= 32 && WaveMax >= 32; } }
        public string Memory { get { return (MiB / 1024.0).ToString("0.#") + " GiB"; } }
        public string Screen { get { return Width == 0 ? "Display unavailable" : Width + " × " + Height + "   ·   " + Hz + " Hz"; } }
        public string Summary { get { return (Name ?? "No hardware adapter") + "   ·   " + Memory; } }
    }

    class Machine {
        [DllImport("Frameryn.Probe.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int probe([Out] Adapter[] items, int capacity);
        [DllImport("kernel32.dll")] static extern bool GetPhysicallyInstalledSystemMemory(out ulong memory);
        public Adapter[] Cards = new Adapter[0];
        public Adapter GPU { get { return Cards.FirstOrDefault(c=>c.Barriers!=0).Name==null ? Cards.FirstOrDefault() : Cards.First(c=>c.Barriers!=0); } }
        public string CPU, Drivers = "", Warning = "";
        public int Ram, Threads = Environment.ProcessorCount;
        public int Suggested { get { return !GPU.Modern || GPU.MiB < 7000 || Ram < 16 ? 0 : GPU.MiB >= 15000 && Ram >= 32 && GPU.Height >= 1440 ? 3 : 2; } }
        public static Machine Read() {
            var m = new Machine();
            m.CPU = Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString","Unknown CPU")).Trim();
            ulong kb;
            if (GetPhysicallyInstalledSystemMemory(out kb)) m.Ram = (int)(kb / 1048576);
            try {
                var a = new Adapter[16];
                m.Cards = a.Take(probe(a,a.Length)).ToArray();
                if (m.Cards.Length == 0) m.Warning = "No hardware adapter was reported by DXGI.";
                else if (!m.GPU.Modern) m.Warning = "Check enhanced barriers, shader model 6.6, binding tier 3 and 32-lane waves on the selected adapter.";
                using (var s = new ManagementObjectSearcher("SELECT Name,DriverVersion FROM Win32_VideoController"))
                    foreach (var row in s.Get()) m.Drivers += row["Name"] + "   ·   " + row["DriverVersion"] + "\n";
            } catch (Exception e) { m.Warning = "Hardware check incomplete. " + e.Message; }
            return m;
        }
    }

    public class Profile {
        public string Name = "Balanced", Console = "series-s", Resolution = "1920x1080", Cap = "60";
        public string Upscaler = "off", Scale = "quality", Generator = "off", Ratio = "2x", Reflex = "on", Workers = "auto", Overlay = "off";
        public bool Even = true;
        public static readonly string[] Sizes = {"1280x720","1664x936","1920x1080","2560x1440","3440x1440","3840x1200","3840x2160","5120x1440"};
        public static readonly string[] Caps = {"Title default","30","40","45","50","60","72","75","90","100","120","144","165","180","240"};
        public static readonly string[] Scales = {"native","ultra quality","quality","balanced","performance","ultra performance"};
        public static readonly string[] Jobs = {"auto","low","medium","high","max","2","4","6","8","12","16"};
        public static readonly string[] Ratios = {"2x","3x","4x","5x","6x"};
        public static Profile[] Presets() {
            return new[] {
                new Profile {Name="Maximum Performance", Resolution="1280x720", Scale="performance", Cap="120", Even=false},
                new Profile {Name="Competitive / Low Latency", Resolution="1664x936", Reflex="boost", Cap="120", Scale="balanced", Even=false},
                new Profile(),
                new Profile {Name="High Quality", Console="series-x", Resolution="2560x1440"},
                new Profile {Name="Maximum Quality", Console="series-x", Resolution="3840x2160", Scale="native"}
            };
        }
        public Profile Copy() { return (Profile)MemberwiseClone(); }
        public void Validate() {
            if (String.IsNullOrWhiteSpace(Name) || Name.Length > 56 || Name.Any(Char.IsControl) ||
                !Sizes.Contains(Resolution) || !Caps.Contains(Cap) || !Scales.Contains(Scale) || !Jobs.Contains(Workers) ||
                !Ratios.Contains(Ratio) || !new[]{"series-s","series-x"}.Contains(Console) ||
                !new[]{"off","dlss","fsr"}.Contains(Upscaler) || !new[]{"off","fsr","dlss","mvfg"}.Contains(Generator) ||
                !new[]{"off","on","boost"}.Contains(Reflex) || !new[]{"off","mini","medium"}.Contains(Overlay) ||
                (Upscaler=="off" && Generator!="off") || (Generator=="fsr" && Ratio!="2x"))
                throw new InvalidDataException("Unsupported profile. Check the name, output size and generation settings.");
        }
    }
    public class Runner {
        public string Path, Sha;
        public override string ToString() { return System.IO.Path.GetFileName(Path) + "   ·   " + Sha.Substring(0,8); }
    }
    public class Preferences {
        public bool Light, ReduceMotion, Capture, AutoBackup = true;
        public Profile Current = new Profile();
        public List<Profile> Saved = new List<Profile>();
        public List<string> Games = new List<string>();
        public List<Runner> Runners = new List<Runner>();
        public string Game = "", Engine = "", Previous = "";
        public void Validate() {
            if (Current==null || Saved==null || Games==null || Runners==null || Game==null || Engine==null || Previous==null ||
                Games.Any(x=>String.IsNullOrWhiteSpace(x)) || Runners.Any(x=>x==null || String.IsNullOrWhiteSpace(x.Path) || x.Sha==null || x.Sha.Length!=64))
                throw new InvalidDataException("Incomplete launcher settings.");
            Current.Validate();
            foreach (var p in Saved) p.Validate();
        }
    }
    class Library {
        public const string Title = "7952987A", GameExe = "game_scarlett_master.exe";
        public static readonly string Base = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string Bundled = Path.Combine(Base,@"Runtime\larp.exe");
        public static bool Portable { get { return File.Exists(Path.Combine(Base,"portable.flag")); } }
        public readonly string Root;
        public Preferences State = new Preferences();
        public string Notice = "";
        public Library(string dir) {
            Root = dir ?? (Portable ? Path.Combine(Base,"User") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"FMSGaming\Frameryn"));
            Directory.CreateDirectory(Root);
            if (File.Exists(Settings)) {
                try { State=Read<Preferences>(Settings); State.Validate(); }
                catch (Exception) {
                    File.Move(Settings,Settings+"."+Stamp()+".invalid");
                    State = new Preferences();
                    if (File.Exists(Settings+".bak")) {
                        try { var old=Read<Preferences>(Settings+".bak"); old.Validate(); State=old; } catch(Exception) { Notice="No valid backup was found. "; }
                    }
                    Notice+="Damaged settings were preserved. Review your configuration.";
                }
            }
        }
        public string Settings { get { return Path.Combine(Root,"settings.json"); } }
        public string Data { get { return Path.Combine(Root,"data",Title); } }
        public string History { get { return Path.Combine(Root,"backups"); } }
        public string Logs { get { return Path.Combine(Root,"logs"); } }
        public string Cache { get { return Path.Combine(Root,"cache"); } }
        public string Engine { get { return State.Engine=="" ? Bundled : State.Engine; } }
        public string Bin { get { return Path.GetDirectoryName(Engine); } }
        public static string Stamp() { return DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff"); }
        public static string Hash(string file) {
            using(var stream=File.OpenRead(file)) using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
        }
        public static T Read<T>(string file) {
            if(new FileInfo(file).Length>1048576) throw new InvalidDataException("JSON exceeds 1 MiB.");
            var value = new JavaScriptSerializer().Deserialize<T>(File.ReadAllText(file));
            if(value==null) throw new InvalidDataException("Empty document.");
            return value;
        }
        public static void Write(string dest, object value) {
            string temp=dest+"."+Guid.NewGuid().ToString("N")+".new";
            File.WriteAllText(temp,new JavaScriptSerializer().Serialize(value));
            if(File.Exists(dest)) File.Replace(temp,dest,dest+".bak"); else File.Move(temp,dest);
        }
        public void Save() { State.Validate(); Write(Settings,State); }
        public static string[] Discover() {
            var guesses=new List<string>();
            foreach(var d in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed && d.IsReady))
                foreach(var suffix in new[]{@"Games\GTA VI",@"Games\GTAVI",@"Games\GTA6",@"XboxGames\GTA VI\Content",@"GTAVI",@"GTA6"})
                    guesses.Add(Path.Combine(d.RootDirectory.FullName,suffix));
            guesses.Add(Environment.GetEnvironmentVariable("LARP_GAME_DIR") ?? "");
            return guesses.Where(p=>p.Length>0 && File.Exists(Path.Combine(p,GameExe))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        public static void CheckPE(string file) {
            using(var r=new BinaryReader(File.OpenRead(file))) {
                if(r.BaseStream.Length<128 || r.ReadUInt16()!=0x5a4d) throw new InvalidDataException("Expected a Windows executable. " + file);
                r.BaseStream.Position=60;
                uint pos=r.ReadUInt32();
                if(pos>r.BaseStream.Length-6) throw new InvalidDataException("Incomplete executable header.");
                r.BaseStream.Position=pos;
                if(r.ReadUInt32()!=0x4550 || r.ReadUInt16()!=0x8664) throw new InvalidDataException("Expected an x64 executable. " + file);
            }
        }
        public static string CheckGame(string dir) {
            if(String.IsNullOrEmpty(dir)) throw new InvalidDataException("Choose the folder containing "+GameExe+".");
            var exe=Path.Combine(dir,GameExe);
            CheckPE(exe);
            var manifest=new System.Xml.XmlDocument{XmlResolver=null};
            using(var reader=System.Xml.XmlReader.Create(Path.Combine(dir,"MicrosoftGame.config"),
                new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,MaxCharactersInDocument=4194304}))
                manifest.Load(reader);
            var title=manifest.SelectSingleNode("/*[local-name()='Game']/*[local-name()='TitleId']");
            string id=title==null?"":new string(title.InnerText.Where(c=>!Char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
            if(id.StartsWith("0X")) id=id.Substring(2);
            if(id!=Title) throw new InvalidDataException("Unexpected TitleId. Select the matching MicrosoftGame.config to keep saves isolated.");
            foreach(var rel in new[]{"appdata0.rpf","common.rpf","levels.rpf",@"data\ttdb\graphics\ttdb_graphics.ttpf"}) {
                var f=new FileInfo(Path.Combine(dir,rel));
                if(!f.Exists || f.Length==0) throw new InvalidDataException("Missing or empty file  ·  "+rel);
            }
            return FileVersionInfo.GetVersionInfo(exe).FileVersion ?? "Version unavailable";
        }
        public static void CheckRuntime(string path) {
            CheckPE(path);
            string shaders=Path.Combine(Path.GetDirectoryName(path),"shader-replace");
            if(!Directory.Exists(shaders) || !Directory.EnumerateFiles(shaders,"*.dxil").Any())
                throw new InvalidDataException("Select a complete runtime with shader-replace beside the executable.");
        }
        public void Activate(string file) {
            if(file==State.Engine) return;
            if(file!="") {
                var r=State.Runners.First(x=>x.Path==file);
                if(Hash(file)!=r.Sha) throw new InvalidDataException("Runtime changed. Review and register the updated copy.");
            }
            CheckRuntime(file=="" ? Bundled : file);
            State.Previous=State.Engine; State.Engine=file; Save();
        }
        static void Ordinary(string path) {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) throw new IOException("Linked files or folders cannot be backed up. "+path);
        }
        static void Tree(string source,string dest,int depth) {
            if(depth>32) throw new IOException("Save tree is too deep.");
            Ordinary(source); Directory.CreateDirectory(dest);
            foreach(var f in Directory.GetFiles(source)) {
                Ordinary(f);
                File.Copy(f,Path.Combine(dest,Path.GetFileName(f)));
            }
            foreach(var d in Directory.GetDirectories(source)) Tree(d,Path.Combine(dest,Path.GetFileName(d)),depth+1);
        }
        static readonly string[] Areas={"saves","storage"};
        public string Backup() {
            if(!Areas.Any(a=>Directory.Exists(Path.Combine(Data,a)))) return null;
            Directory.CreateDirectory(History);
            string dest=Path.Combine(History,Stamp());
            Ordinary(Data);
            foreach(var a in Areas) {
                string src=Path.Combine(Data,a);
                if(Directory.Exists(src)) Tree(src,Path.Combine(dest+".partial",a),0);
            }
            Directory.Move(dest+".partial",dest);
            return dest;
        }
        public void Import(string from) {
            if(Directory.Exists(Path.Combine(from,"data",Title))) from=Path.Combine(from,"data",Title);
            else if(Directory.Exists(Path.Combine(from,Title))) from=Path.Combine(from,Title);
            if(!Areas.Any(a=>Directory.Exists(Path.Combine(from,a)))) throw new IOException("Select the title directory containing saves or storage.");
            Ordinary(from); Directory.CreateDirectory(Data); Ordinary(Data);
            string stage=Path.Combine(Root,"staging-"+Stamp());
            if((stage+@"\").StartsWith(Path.GetFullPath(from).TrimEnd('\\')+@"\",StringComparison.OrdinalIgnoreCase))
                throw new IOException("Select a title folder outside the staging directory.");
            foreach(var a in Areas) if(Directory.Exists(Path.Combine(from,a))) Tree(Path.Combine(from,a),Path.Combine(stage,a),0);
            if(!Directory.EnumerateFiles(stage,"*",SearchOption.AllDirectories).Any()) throw new IOException("Import contains no save files.");
            Backup();
            string undo=stage+"-old";
            Directory.CreateDirectory(undo);
            var done=new List<string>();
            try {
                foreach(var a in Areas) {
                    string next=Path.Combine(stage,a), dst=Path.Combine(Data,a);
                    if(!Directory.Exists(next)) continue;
                    if(Directory.Exists(dst)) Directory.Move(dst,Path.Combine(undo,a));
                    done.Add(a);
                    Directory.Move(next,dst);
                }
            } catch {
                foreach(var a in done) {
                    string old=Path.Combine(undo,a), dst=Path.Combine(Data,a);
                    if(Directory.Exists(dst)) Directory.Move(dst,Path.Combine(stage,a));
                    if(Directory.Exists(old)) Directory.Move(old,dst);
                }
                throw;
            }
            Directory.Delete(stage);
            Directory.Delete(undo,true);
        }
        public string[] Upscalers(Adapter g) {
            var choices=new List<string>{"off"};
            if(g.Modern && g.Nvidia && g.Name.Contains("RTX") && File.Exists(Path.Combine(Bin,@"dlss\nvngx_dlss.dll"))) choices.Add("dlss");
            if(g.Modern && File.Exists(Path.Combine(Bin,@"fsr\amd_fidelityfx_loader_dx12.dll")) &&
                File.Exists(Path.Combine(Bin,@"fsr\amd_fidelityfx_upscaler_dx12.dll"))) choices.Add("fsr");
            return choices.ToArray();
        }
        public string[] Generators(Adapter g, Profile p) {
            var choices=new List<string>{"off"};
            if(p.Upscaler!="off" && Upscalers(g).Contains(p.Upscaler)) {
                if(State.Engine=="") choices.Add("mvfg");
                if(Upscalers(g).Contains("fsr") && File.Exists(Path.Combine(Bin,@"fsr\amd_fidelityfx_framegeneration_dx12.dll"))) choices.Add("fsr");
                if(g.Nvidia && System.Text.RegularExpressions.Regex.IsMatch(g.Name,@"RTX (40|50)\d\d") &&
                   (Streamline || File.Exists(Path.Combine(Bin,@"dlss\nvngx_dlssg.dll")))) choices.Add("dlss");
            }
            return choices.ToArray();
        }
        bool Streamline { get { return new[]{"sl.interposer","sl.common","sl.dlss_g","sl.pcl","sl.reflex","nvngx_dlssg"}
            .All(n=>File.Exists(Path.Combine(Bin,"streamline",n+".dll"))); } }
        public string[] Multipliers(Adapter g,Profile p) {
            if(p.Generator=="mvfg") return Profile.Ratios;
            if(p.Generator=="dlss" && g.Nvidia && g.Name.Contains("RTX 50")) return Profile.Ratios.Take(3).ToArray();
            return new[]{"2x"};
        }
        public ProcessStartInfo Plan(Adapter gpu,string trace) {
            var p=State.Current; p.Validate();
            CheckGame(State.Game); CheckRuntime(Engine);
            string digest=Hash(Engine);
            if(State.Engine!="" && !State.Runners.Any(r=>r.Path==Engine && r.Sha==digest))
                throw new InvalidDataException("The runner has changed. Check its origin and register it again.");
            if(!Upscalers(gpu).Contains(p.Upscaler) || !Generators(gpu,p).Contains(p.Generator) || (p.Generator!="off" && !Multipliers(gpu,p).Contains(p.Ratio)))
                throw new InvalidDataException("The graphics components changed. Choose an available upscaler and generator in Graphics.");
            var si=new ProcessStartInfo(Engine,"run \""+Path.Combine(State.Game,GameExe)+"\" --execute --console "+p.Console) {
                WorkingDirectory=Bin,UseShellExecute=false, CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=System.Text.Encoding.UTF8,StandardErrorEncoding=System.Text.Encoding.UTF8
            };
            var env=si.EnvironmentVariables;
            foreach(string key in env.Keys.Cast<string>().Where(k=>k.StartsWith("LARP_",StringComparison.OrdinalIgnoreCase)||k=="FRAMERYN_TRACE").ToArray()) env.Remove(key);
            env["LARP_DATA_DIR"]=Path.Combine(Root,"data");
            env["LARP_CACHE_DIR"]=Path.Combine(Cache,digest.Substring(0,16));
            env["LARP_GAME_DIR"]=State.Game;
            env["LARP_SHADER_REPLACE"]=Path.Combine(Bin,"shader-replace");
            env["LARP_NO_MODS"]="1";
            env["LARP_RESOLUTION"]=p.Resolution;
            env["LARP_UPSCALER"]=p.Upscaler;
            if(p.Upscaler!="off") env["LARP_UPSCALER_SCALE"]=p.Scale;
            env["LARP_FRAME_GENERATION"]=p.Generator=="off"?"off":p.Ratio;
            if(p.Generator!="off") env["LARP_FRAME_GENERATOR"]=p.Generator;
            if(p.Generator=="dlss" && Streamline) {
                env["LARP_FG_BACKEND"]="streamline";
                env["LARP_STREAMLINE_DIR"]=Path.Combine(Bin,"streamline");
            }
            if(gpu.Nvidia) env["LARP_REFLEX"]=p.Reflex;
            if(p.Cap!="Title default") env["LARP_FRAME_RATE"]=p.Cap;
            env["LARP_EVEN_PACING"]=p.Even?"1":"0";
            env["LARP_PERF_OVERLAY"]=p.Overlay;
            if(p.Workers!="auto") env["LARP_PRELOAD_THREADS"]=p.Workers;
            if(State.Capture && State.Engine=="") env["FRAMERYN_TRACE"]=trace;
            return si;
        }
    }
}
