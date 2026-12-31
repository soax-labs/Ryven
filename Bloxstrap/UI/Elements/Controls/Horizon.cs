using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Bloxstrap.UI.Elements.Controls;

public sealed class Horizon : FrameworkElement
{
    private static readonly ImageSource Orbit = Bloxstrap.UI.Utility.Motion.Raster(DrawOrbit(), 920, 460, 565, 230, 2);
    private readonly TranslateTransform _float = new();
    private readonly TranslateTransform _meteor = new(0,-230);
    public double CornerRadius { get; set; } = 16;

    public Horizon()
    {
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => Stop();
    }

    private void Stop()
    {
        _float.BeginAnimation(TranslateTransform.YProperty, null);
        _meteor.BeginAnimation(TranslateTransform.YProperty, null);
    }

    public void Refresh()
    {
        Stop();
        if (IsLoaded && SystemParameters.ClientAreaAnimation && !App.Settings.Prop.ReduceMotion)
        {
            var streak = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
            streak.KeyFrames.Add(new DiscreteDoubleKeyFrame(-230,TimeSpan.FromSeconds(2)));
            streak.KeyFrames.Add(new LinearDoubleKeyFrame(400,TimeSpan.FromSeconds(3.4)));
            streak.KeyFrames.Add(new DiscreteDoubleKeyFrame(400,TimeSpan.FromSeconds(12)));
            _meteor.BeginAnimation(TranslateTransform.YProperty, streak);
            _float.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -5, TimeSpan.FromSeconds(6))
            {
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            });
        }
    }

    private static Color Tint(string hex) => (Color)ColorConverter.ConvertFromString("#" + hex);

    private static DrawingGroup DrawOrbit()
    {
        var scene = new DrawingGroup();
        using (var dc = scene.Open())
        {
            var random = new Random(72);
            dc.DrawEllipse(new RadialGradientBrush(Tint("CC6F3CFF"), Tint("004116B9")), null, new Point(), 290, 240);
            for (int i = 0; i < 550; i++)
            {
                double x = random.Next(-560, 350), y = random.Next(-225, 230);
                double radius = .29 + Math.Pow(random.NextDouble(), 6) * .95;
                dc.DrawEllipse(i % 4 == 0 ? Brushes.White : Brushes.MediumPurple, null, new Point(x,y), radius, radius);
                if (i % 47 == 0)
                {
                    var shine = new Pen(Brushes.Lavender, .7);
                    dc.DrawLine(shine, new Point(x-3,y), new Point(x+3,y));
                    dc.DrawLine(shine, new Point(x,y-4), new Point(x,y+4));
                }
            }

            dc.PushTransform(new RotateTransform(-26));
            var ice = new LinearGradientBrush(new GradientStopCollection {
                new(Tint("6855FF"),0), new(Tint("9C83FF"),.19), new(Tint("FFF2FF"),.39),
                new(Tint("F5A4FF"),.65), new(Tint("9982FF"),.86), new(Tint("89DEFF"),1)
            }, new Point(0,0), new Point(1,0));

            void Rings(bool front)
            {
                dc.PushClip(new RectangleGeometry(new Rect(-270,front ? 0 : -90,540,90)));
                for (int i = 0; i < 100; i++)
                {
                    double r = 110 + i * 1.28;
                    if (i is > 53 and < 62 or > 85 and < 94) continue;
                    dc.PushOpacity((i < 30 ? .25 : .8) * (.12 + random.NextDouble() * .82));
                    dc.DrawEllipse(null, new Pen(ice, i == 52 ? 2 : .65), new Point(), r, r * .195);
                    dc.Pop();
                }
                dc.Pop();
            }

            Rings(false);
            var globe = new RadialGradientBrush {
                Center = new Point(.32,.77), GradientOrigin = new Point(.26,.79), RadiusX=.78, RadiusY=.8,
                GradientStops = new GradientStopCollection {
                    new(Tint("12102F"),0), new(Tint("24154D"),.47), new(Tint("6430BF"),.72),
                    new(Tint("AF76FF"),.91), new(Tint("E6FBFF"),1)
                }
            };
            dc.DrawEllipse(globe, new Pen(ice,1.3), new Point(), 91,91);
            dc.PushClip(new EllipseGeometry(new Point(),91,91));
            for (int i = 0; i < 120; i++)
            {
                double y = random.NextDouble()*185-92;
                dc.PushOpacity(random.NextDouble()*.075);
                dc.DrawEllipse(null,new Pen(i%2==0 ? Brushes.White : Brushes.Black,random.NextDouble()*4),
                    new Point(0,y-19),108,19);
                dc.Pop();
            }
            dc.Pop();
            Rings(true);
            dc.Pop();
            dc.DrawEllipse(new LinearGradientBrush(Tint("DFFBFF"),Tint("322296"),135),null,new Point(-139,-72),10,10);
            dc.DrawEllipse(new LinearGradientBrush(Tint("FCBFFF"),Tint("3B1A7F"),135),null,new Point(86,91),17,17);
        }
        scene.Freeze();
        return scene;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var bounds = new Rect(RenderSize);
        dc.PushClip(new RectangleGeometry(bounds, CornerRadius, CornerRadius));
        dc.DrawRectangle(new LinearGradientBrush(Tint("16122D"),Tint("17193F"),25),null,bounds);
        double scale = Math.Min(ActualHeight / 262, ActualWidth / 515);
        dc.PushTransform(new TranslateTransform(ActualWidth * .755, ActualHeight * .48));
        dc.PushTransform(new ScaleTransform(scale,scale));
        dc.PushTransform(_float);
        dc.DrawImage(Orbit, new Rect(-565,-230,920,460));
        dc.Pop();
        dc.PushTransform(new RotateTransform(56,-104,-65));
        dc.PushTransform(_meteor);
        var tail = new LinearGradientBrush(Tint("00C7AFFF"),Tint("FFF5FF"),90);
        dc.DrawRectangle(tail,null,new Rect(-105,-65,1.6,86));
        dc.DrawEllipse(Brushes.White,null,new Point(-104,21),1.8,1.8);
        dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.DrawRectangle(new LinearGradientBrush(new GradientStopCollection {
            new(Tint("15112E"),0),new(Tint("E615112E"),.30),new(Tint("0015112E"),.65)
        },new Point(),new Point(1,0)),null,bounds);
        dc.Pop();
    }
}
