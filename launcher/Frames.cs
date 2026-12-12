using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;

namespace Frameryn {
    public class Frames {
        public int Count;
        public double AverageFps, P99Ms, P999Ms, WorstMs, StdDevMs;
        public double? Low1, Low01, PresentRate;
        public int Over50Ms;
        public string Source;
        public static Frames Analyze(double[] times,string source) {
            if(times.Length==0 || times.Any(x=>x<=0 || Double.IsInfinity(x) || Double.IsNaN(x)))
                throw new InvalidDataException("Expected positive, finite frame durations.");
            var s=new Frames { Source=source, Count=times.Length };
            int n=times.Length;
            double mean=times.Average();
            s.AverageFps=1000/mean;
            s.StdDevMs=Math.Sqrt(times.Sum(t=>(t-mean)*(t-mean))/n);
            s.Over50Ms=times.Count(t=>t>50);
            var slow=times.OrderByDescending(t=>t).ToArray();
            s.WorstMs=slow[0];
            s.P99Ms=slow[n/100]; s.P999Ms=slow[n/1000];
            if(n>=100) s.Low1=1000/slow.Take((n+99)/100).Average();
            if(n>=1000) s.Low01=1000/slow.Take((n+999)/1000).Average();
            return s;
        }
        public static Frames Load(string file) {
            var rows=new List<double>();
            long first=0,last=0;
            using(var input=File.OpenText(file)) {
                var header=input.ReadLine();
                bool trace=header=="TitleFrame,FrameUs,PresentCount";
                if(!trace && header!="FrameMs") throw new InvalidDataException("Choose a Frameryn trace or a single FrameMs column.");
                string line;
                while((line=input.ReadLine())!=null) {
                    if(rows.Count>=3000000) throw new InvalidDataException("Split this capture into smaller files.");
                    if(!trace) {rows.Add(Double.Parse(line,NumberStyles.Float,CultureInfo.InvariantCulture)); continue;}
                    var cells=line.Split(',');
                    if(cells.Length!=3 || Int64.Parse(cells[0])!=rows.Count+1)
                        throw new InvalidDataException("Frame sequence gap. Repeat the capture.");
                    long presented=Int64.Parse(cells[2]);
                    if(presented<last) throw new InvalidDataException("Present counter reset. Repeat the capture.");
                    if(rows.Count==0) first=presented;
                    last=presented;
                    rows.Add(UInt32.Parse(cells[1])/1000.0);
                }
                var s=Analyze(rows.ToArray(),trace ? "Title frames" : "Imported intervals");
                if(trace && rows.Count>1 && last>first) s.PresentRate=(last-first)*1000.0/rows.Skip(1).Sum();
                return s;
            }
        }
        public static Frames Synthetic() {
            var r=new Random(51);
            return Analyze(Enumerable.Range(0,12000).Select(i=>16.0+r.NextDouble()+(i%150==0?16:0)+(i%900==0?42:0)).ToArray(),"Synthetic intervals");
        }
        public static string Rate(double? n) { return n.HasValue ? n.Value.ToString("0.0") : "—"; }
    }
}
