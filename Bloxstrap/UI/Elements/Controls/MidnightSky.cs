using System.Windows;
using System.Windows.Media;

namespace Bloxstrap.UI.Elements.Controls;

public sealed class MidnightSky : FrameworkElement
{
    private static readonly Brush[] Lights = { Brushes.Lavender, Brushes.MediumPurple, Brushes.LightSkyBlue,
        Brushes.HotPink, Brushes.PeachPuff, Brushes.White, Brushes.Gold, Brushes.BlueViolet };
    private static readonly Lazy<ImageSource> Crystal = new(() => Bloxstrap.UI.Utility.Motion.Raster(BuildCrystal(),272,272,136,136,2));
    private static readonly Lazy<ImageSource> City = new(() => Bloxstrap.UI.Utility.Motion.Raster(BuildCity(),2400,760,1200,0,1));
    private static readonly Pen[] Trails = Lights.Select(brush => new Pen(brush,2)).ToArray();
    private static readonly Pen[] Paper = Lights.Select(brush => new Pen(brush,3)).ToArray();
    private static readonly Brush Bloom = Glow(Color.FromArgb(90,195,116,255));
    private static readonly Brush Flash = Glow(Colors.PeachPuff);

    private double _seconds = double.NaN;

    internal void Draw(double seconds)
    {
        if (_seconds == seconds) return;
        _seconds = seconds;
        InvalidateVisual();
    }

    private static RadialGradientBrush Glow(Color color) =>
        new(color, Color.FromArgb(0, color.R, color.G, color.B));

    private static DrawingGroup BuildCrystal()
    {
        var ball = new DrawingGroup();
        using (var dc = ball.Open())
        {
            dc.DrawEllipse(Glow(Color.FromArgb(190,164,107,255)),null,new Point(),136,136);
            dc.DrawEllipse(Brushes.Indigo,new Pen(Brushes.Lavender,2),new Point(),57,57);
            dc.PushClip(new EllipseGeometry(new Point(),56,56));
            var rand = new Random(2027);
            for (int y = -66; y < 66; y += 11)
            for (int x = -72; x <= 66; x += 14)
            {
                int u = x + (y % 2 == 0 ? 7 : 0);
                foreach (int direction in new[] { -1, 1 })
                {
                    var triangle = new StreamGeometry();
                    using (var path = triangle.Open())
                    {
                        path.BeginFigure(new Point(u,y),true,true);
                        path.LineTo(new Point(u+14,y),true,false);
                        path.LineTo(new Point(u+7,y+11*direction),true,false);
                    }
                    dc.DrawGeometry(Lights[rand.Next(6)],new Pen(Brushes.MidnightBlue,.5),triangle);
                }
            }
            dc.DrawEllipse(new RadialGradientBrush(Colors.Transparent,Color.FromArgb(145,59,2,149))
                { GradientOrigin = new Point(.36,.25) }, null, new Point(),57,57);
            dc.DrawEllipse(Glow(Colors.White), null, new Point(-18,-22),26,26);
            dc.Pop();
        }
        ball.Freeze();
        return ball;
    }

    private static DrawingGroup BuildCity()
    {
        var city = new DrawingGroup();
        using (var dc = city.Open())
        {
            var random = new Random(26);
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(9,8,34),Color.FromRgb(68,26,119),90),null,new Rect(-1200,0,2400,760));
            dc.DrawEllipse(Glow(Color.FromArgb(175,117,57,255)),null,new Point(0,460),730,560);
            for (int i=0;i<1150;i++)
            {
                double size = .3 + random.NextDouble();
                dc.DrawEllipse(Lights[random.Next(3)],null,new Point(random.Next(-1100,1100),random.Next(730)),size,size);
            }
            for (int layer=0;layer<2;layer++)
            {
                var ink = new SolidColorBrush(layer==0 ? Color.FromRgb(37,21,78) : Color.FromRgb(11,9,37));
                for (int x=-1120;x<1120;)
                {
                    int width=random.Next(24,68);
                    int top=702 + layer*36 - random.Next(22,80) - (int)(Math.Min(500,Math.Abs(x))*.14);
                    dc.DrawRectangle(ink,null,new Rect(x,top,width,760-top));
                    dc.DrawRectangle(ink,null,new Rect(x+7,top-12,width-14,12));
                    if(random.Next(4)==0)
                        dc.DrawLine(new Pen(ink,3),new Point(x+12,top),new Point(x+12,top-48));
                    for(int j=top+9;j<727;j+=12)
                    for(int k=x+5;k<x+width-5;k+=9)
                        if (random.Next(4)==0)
                            dc.DrawRectangle(Lights[random.Next(5)],null,new Rect(k,j,3,5));
                    x+=width;
                }
            }
        }
        city.Freeze();
        return city;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (double.IsNaN(_seconds) || ActualHeight <= 0) return;
        double scale=ActualHeight/740;
        dc.PushTransform(new TranslateTransform(ActualWidth/2,0));
        dc.PushTransform(new ScaleTransform(scale,scale));
        dc.DrawImage(City.Value,new Rect(-1200,0,2400,760));
        double span = Math.Min(524,ActualWidth/scale*.33);
        if (_seconds >= -.85)
        {
            for(int i=0;i<16;i++)
            {
                double t=_seconds-i*.46;
                if(t<-.85 || t>1.9) continue;
                double cx=span*(i%2==0 ? -1 : 1)*(.72+.32*Math.Sin(i*5));
                double cy=196+114*Math.Sin(3.7*i);
                var pen=Trails[(i*3+4)%7];
                if(t<0)
                {
                    double u=-t/.85;
                    var head=new Point(cx*(1-.23*u),cy+(645-cy)*Math.Pow(u,1.6));
                    dc.DrawLine(pen,head,new Point(head.X-cx*.025,head.Y+32*u+9));
                    dc.DrawEllipse(Flash,null,head,10,10);
                    continue;
                }
                dc.PushOpacity(Math.Min(1,(1.9-t)*.85));
                dc.DrawEllipse(Bloom,null,new Point(cx,cy),165,165);
                dc.DrawEllipse(Flash,null,new Point(cx,cy),48*Math.Exp(-6*t),48*Math.Exp(-6*t));
                for(int j=0;j<58;j++)
                {
                    double a=j*2.4;
                    double distance=(105+74*Math.Cos(j*3.8))*(1-Math.Exp(-2.5*t));
                    var tip=new Point(cx+distance*Math.Cos(a),cy+distance*Math.Sin(a)+39*t*t);
                    double tail = .68 + .28*Math.Min(1,t);
                    dc.DrawLine(pen,new Point(cx+tail*(tip.X-cx),cy+tail*(tip.Y-cy)+5*t*t),tip);
                    dc.DrawEllipse(Brushes.White,null,tip,1.5,1.5);
                }
                dc.Pop();
            }
        }
        double progress=Math.Clamp(1+_seconds/10,0,1);
        double y=104+206*progress*progress*(3-2*progress);
        dc.DrawLine(new Pen(Brushes.MediumPurple,4),new Point(0,43),new Point(0,362));
        dc.DrawLine(new Pen(Brushes.White,1),new Point(0,43),new Point(0,y));
        dc.DrawEllipse(Brushes.White,null,new Point(0,43),4,4);
        dc.DrawEllipse(Brushes.Plum,null,new Point(0,362),49,4);
        dc.PushTransform(new TranslateTransform(0,y));
        dc.DrawEllipse(Bloom,null,new Point(),114+15*Math.Sin(_seconds*2),114+15*Math.Sin(_seconds*2));
        dc.PushTransform(new RotateTransform(6*_seconds));
        dc.DrawImage(Crystal.Value,new Rect(-136,-136,272,272));
        dc.Pop();
        if (_seconds>=0 && _seconds<1.2)
        {
            dc.PushOpacity(1-_seconds/1.2);
            dc.DrawEllipse(Flash,null,new Point(),225,165);
            dc.DrawEllipse(null,Trails[4],new Point(),75+180*_seconds,75+180*_seconds);
            dc.Pop();
        }
        for(int i=0;i<12;i++)
        {
            double a=i*Math.PI/6;
            double radius=1.5+1.2*Math.Sin(i+_seconds*4);
            dc.DrawEllipse(Brushes.White,null,new Point(56*Math.Cos(a),56*Math.Sin(a)),radius,radius);
        }
        dc.Pop();
        if (_seconds>=0)
        {
            for(int i=0;i<155;i++)
            {
                double t=_seconds-(i%12)*.17;
                double x=span*Math.Sin(i*71.4)+28*Math.Sin(t*2+i);
                double h=156*t-i%57;
                if (h<0 || h>740 || Math.Abs(x)<166 && h>365 && h<620) continue;
                dc.DrawLine(Paper[i%8],new Point(x,h),new Point(x+6*Math.Cos(i+t*3),h+9*Math.Sin(t*4+i)));
            }
        }
        dc.Pop();
        dc.Pop();
    }
}
