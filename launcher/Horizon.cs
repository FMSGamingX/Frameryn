using System;
using System.Windows;
using System.Windows.Media;
namespace Frameryn {
    // The launcher landscape uses only device-independent vector geometry.
    sealed class Horizon : FrameworkElement {
        static SolidColorBrush Ink(string value) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(value)); }
        static void Shape(DrawingContext dc, string color, string path) { dc.DrawGeometry(Ink(color),null,Geometry.Parse(path)); }
        protected override void OnRender(DrawingContext dc) {
            double w=ActualWidth,h=ActualHeight;
            if(w<10 || h<10) return;
            dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h),15,15));
            dc.DrawRectangle(new LinearGradientBrush(Ink("#122932").Color,Ink("#316463").Color,90),null,new Rect(0,0,w,h));
            double scale=h/270.0;
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,w-820*scale,0));
            var glow=new RadialGradientBrush(Ink("#BDEFCA").Color,Ink("#00256C72").Color);
            dc.DrawEllipse(glow,null,new Point(648,120),284,242);
            var random=new Random(92);
            for(int i=0;i<82;i++) {
                double r=random.NextDouble()*.85+.28;
                dc.DrawEllipse(Ink("#8DE9FFEE"),null,new Point(random.Next(322,820),random.Next(5,139)),r,r);
            }
            dc.DrawEllipse(Ink("#D5FED9"),null,new Point(648,116),66,66);
            Shape(dc,"#72AB91","M270 195 L403 116 430 120 462 101 504 136 526 122 550 124 592 88 605 96 616 94 655 132 673 122 701 128 747 93 760 87 783 82 831 54 831 275 270 275Z");
            Shape(dc,"#447F76","M350 200 L455 140 501 117 514 123 522 127 580 160 635 140 657 149 719 113 756 119 793 86 830 72 830 270 350 270Z");
            Shape(dc,"#295958","M370 110 L426 129 486 158 535 151 558 165 596 177 644 159 680 170 718 148 738 147 830 114 830 271 350 271Z");
            Shape(dc,"#528D80","M454 183 L754 183 820 274 369 274Z");
            for(int i=0;i<85;i++) {
                double x=random.Next(468,762),y=random.Next(184,265);
                dc.DrawRectangle(Ink("#4AADEFD4"),null,new Rect(x,y,random.Next(3,45),.8));
            }
            Shape(dc,"#183D40","M140 150 L370 115 440 144 506 163 557 192 600 198 536 211 490 270 0 270Z");
            Shape(dc,"#132E34","M820 133 L786 138 738 175 690 186 664 192 718 201 820 232Z");
            Shape(dc,"#0C232B","M290 170 L410 178 525 219 611 248 727 270 295 275Z");
            Shape(dc,"#0C232B","M820 171 L742 212 640 244 562 275 825 275Z");
            for(int i=0;i<135;i++) {
                double x=random.Next(377,824);
                double edge=Math.Abs(x-626);
                if(edge<80) continue;
                double y=x<626?254-edge*.37:254-edge*.39;
                double s=(edge-65)*(.15+random.NextDouble()*.26);
                dc.PushTransform(new MatrixTransform(s*.007,0,0,s*.012,x,y));
                Shape(dc,"#0C232B","M0 -92 L-19 -45 -11 -46 -29 -19 -18 -23 -38 0 38 0 18 -23 29 -19 11 -46 19 -45Z");
                dc.Pop();
            }
            dc.Pop();
            var fade=new LinearGradientBrush();
            fade.StartPoint=new Point(0,0); fade.EndPoint=new Point(1,0);
            fade.GradientStops.Add(new GradientStop(Ink("#10252C").Color,0));
            fade.GradientStops.Add(new GradientStop(Ink("#FA10252C").Color,.32));
            fade.GradientStops.Add(new GradientStop(Ink("#0010252C").Color,.74));
            dc.DrawRectangle(fade,null,new Rect(0,0,w,h));
            dc.Pop();
        }
    }
}
