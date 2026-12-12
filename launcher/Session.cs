using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
namespace Frameryn {
    partial class Shell {
        async void Report(string args) {
            try {
                RequireIdle();
                string dest=Path.Combine(lib.Logs,"report-"+Library.Stamp()+".txt");
                var start=new ProcessStartInfo(Library.Bundled,args) {
                    WorkingDirectory=Path.GetDirectoryName(Library.Bundled),UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=System.Text.Encoding.UTF8,
                    StandardErrorEncoding=System.Text.Encoding.UTF8
                };
                start.EnvironmentVariables["LARP_DATA_DIR"]=Path.Combine(lib.Root,"data");
                start.EnvironmentVariables["LARP_CACHE_DIR"]=lib.Cache;
                if(S.Game!="") start.EnvironmentVariables["LARP_GAME_DIR"]=S.Game;
                Say("Building report…");
                int exit=await Task.Run(()=>RunLogged(start,dest));
                Say(exit==0?"Report saved in logs.":"Report incomplete. See the output for details.",exit!=0);
                Open(dest);
            } catch(Exception e) {Say(e.Message,true);}
        }
        static int RunLogged(ProcessStartInfo start,string log) {
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            using(var output=new StreamWriter(new FileStream(log,FileMode.CreateNew,FileAccess.Write,FileShare.ReadWrite)))
            using(var p=new Process{StartInfo=start}) {
                output.AutoFlush=true;
                DataReceivedEventHandler collect=(sender,e)=>{
                    if(e.Data!=null)lock(output) {
                        try {output.WriteLine(e.Data);} catch(IOException) { /* Keep draining the runtime if disk space runs out. */ }
                    }
                };
                p.OutputDataReceived+=collect;p.ErrorDataReceived+=collect;
                output.WriteLine(DateTime.UtcNow.ToString("O")+"   "+Path.GetFileName(start.FileName));
                p.Start();
                p.BeginOutputReadLine();p.BeginErrorReadLine();
                p.WaitForExit();
                output.WriteLine("Exit 0x"+p.ExitCode.ToString("X8"));
                return p.ExitCode;
            }
        }
        async void Launch() {
            if(busy) return;
            try {
                string stamp=Path.Combine(lib.Logs,Library.Stamp());
                string file=stamp+".log";
                var plan=lib.Plan(G,stamp+".csv");
                bool backup=S.AutoBackup;
                busy=true;Navigate(tab);Say("Preparing the session…");
                if(backup) await Task.Run(()=>lib.Backup());
                Say("Runtime active   ·   Close the game to finish this session.");
                int exit=await Task.Run(()=>RunLogged(plan,file));
                latest=exit==0?"Session ended normally.":"Runtime stopped with exit code 0x"+exit.ToString("X8")+". See "+Path.GetFileName(file);
            } catch(Exception e) {latest=e.Message;}
            finally {busy=false;Navigate(tab);Say(latest);}
        }
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e) {
            if(busy){Say("Close the game before exiting so the launcher can finish writing the session log.",true);e.Cancel=true;}
            base.OnClosing(e);
        }
    }
}
