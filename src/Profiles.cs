using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Rudder
{
    public sealed class Profile
    {
        public string Name = "Основной";
        public double Dead = 2, Edge = 1, Expo = 25, Smooth = 0;
        public bool Inverted;
        public Profile Copy() { return (Profile)MemberwiseClone(); }
        public void Validate()
        {
            Dead = Bound(Dead, 0, 25);
            Edge = Bound(Edge, 0, 25);
            Expo = Bound(Expo, -75, 100);
            Smooth = Bound(Smooth, 0, 150);
        }
        public static double Bound(double v, double min, double max)
        {
            return Double.IsNaN(v) ? 0 : Math.Max(min, Math.Min(v, max));
        }
        // Positive curvature blends a linear response with a cubic. Negative
        // curvature uses its mirror, preserving continuous, monotone travel.
        public double Response(double input)
        {
            double t = Bound((Math.Abs(input) * 100 - Dead) / (100 - Edge - Dead), 0, 1);
            double bend = Expo >= 0 ? t*t*t : 1 - (1-t)*(1-t)*(1-t);
            double value = t + (bend - t) * (Math.Abs(Expo)/100);
            return (input < 0 ^ Inverted) ? -value : value;
        }
    }

    public sealed class Limits
    {
        public int Low, High, Left, Mid, Right;
        public string Date;
        public static Limits Defaults(AxisSample a)
        {
            return new Limits { Low=a.Minimum, High=a.Maximum, Left=a.Minimum,
                Mid=(int)Math.Ceiling(((double)a.Minimum+a.Maximum)/2), Right=a.Maximum };
        }
        public bool Valid(AxisSample a)
        {
            if (Low!=a.Minimum || High!=a.Maximum || High<=Low) return false;
            double m = ((double)High-Low) * .15;
            return Math.Min(Left,Right)>=Low && Math.Max(Left,Right)<=High &&
                Mid - (double)Math.Min(Left,Right) >= m && Math.Max(Left,Right) - (double)Mid >= m;
        }
        public double Normalize(double raw)
        {
            double diff = raw - Mid;
            bool left = Left<Mid ? diff<0 : diff>0;
            double span = (double)(left?Left:Right) - Mid;
            return span==0 ? 0 : Profile.Bound((left?-1:1)*diff/span, -1, 1);
        }
    }

    public sealed class Config
    {
        public List<Profile> Profiles = new List<Profile> {
            new Profile(), new Profile {Name="Вертолёт",Dead=.5,Edge=0,Expo=12,Smooth=10},
            new Profile {Name="Линейный",Dead=0,Edge=0,Expo=0,Smooth=0} };
        public int Current;
        public string Axis = "Rx", OutAxis = "Rz";
        public int OutId = 1;
        public Dictionary<string,Limits> Cal = new Dictionary<string,Limits>();
        [ScriptIgnore] public Profile Selected { get { return Profiles[Current]; } }
        public void Validate()
        {
            if (Profiles == null) throw new InvalidDataException();
            Profiles = Profiles.Where(p=>p!=null && !String.IsNullOrWhiteSpace(p.Name) && p.Name.Length<=26)
                      .GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();
            if (Profiles.Count==0) throw new InvalidDataException();
            foreach (Profile p in Profiles) p.Validate();
            if (Current<0 || Current>=Profiles.Count) Current=0;
            if (Cal==null) Cal=new Dictionary<string,Limits>();
            if (String.IsNullOrEmpty(Axis)) Axis="Rx";
            if (!new[]{"X","Y","Z","Rx","Ry","Rz"}.Contains(OutAxis)) OutAxis="Rz";
            if (OutId<1 || OutId>16) OutId=1;
        }
        public Limits GetLimits(AxisSample a)
        {
            Limits result;
            return Cal.TryGetValue(a.Id,out result) && result!=null && result.Valid(a) ? result : Limits.Defaults(a);
        }
        public static Config Read(string path, out string notice)
        {
            notice="";
            if (!File.Exists(path)) return new Config();
            foreach(string file in new[]{path,path+".bak"})
            {
                try
                {
                    if (new FileInfo(file).Length>1048576) throw new InvalidDataException();
                    var c=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(file));
                    c.Validate();
                    if (file!=path) notice="Профили восстановлены из копии";
                    return c;
                }
                catch(Exception) { }
            }
            notice="Ошибка чтения профилей. Загружены стандартные.";
            return new Config();
        }
        public void Write(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this),new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(tmp,path,path+".bak");
                else File.Move(tmp,path);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        public string CurveCsv(AxisSample a)
        {
            var c=GetLimits(a);
            var p=Selected;
            var text=new StringBuilder("Вход HID (%);Код HID;После калибровки (%);Выход без сглаживания (%)\r\n");
            var points = new SortedSet<int> { c.Left, c.Mid, c.Right };
            for(int i=0;i<=100;i++) points.Add((int)Math.Round(a.Minimum+(a.Maximum-a.Minimum)*i/100.0));
            foreach(int n in points)
            {
                double x = c.Normalize(n);
                text.AppendFormat(CultureInfo.GetCultureInfo("ru-RU"),"{0:F2};{1};{2:F2};{3:F2}\r\n",
                    100*Limits.Defaults(a).Normalize(n),n,100*x,100*p.Response(x));
            }
            return text.ToString();
        }
    }

    public sealed class Wizard
    {
        public int Step {get; private set;}  // neutral, left, right, back to neutral, review
        public double Progress {get; private set;}
        public Limits Result {get; private set;}
        public string Hint {get; private set;}
        readonly double span;
        readonly string axis;
        readonly List<int> readings = new List<int>();
        long since, lastTime, sequence=-1;
        public Wizard(AxisSample a)
        {
            Result=new Limits{Low=a.Minimum,High=a.Maximum};
            axis=a.Id;
            span=(double)a.Maximum-a.Minimum;
            Hint="";
        }
        void Clear()
        {
            readings.Clear();
            Progress=0;
        }
        public void Feed(AxisSample a,long seq,long ms)
        {
            if (seq==sequence || Step>=4 || a.Id!=axis) return;
            sequence=seq;
            int n=a.Value;
            if (ms-lastTime>300 || ms<lastTime) Clear();
            lastTime=ms;
            Hint="";
            if (Step==0 && Math.Abs((n-Result.Low)/span-.5)>.33) Hint="Центр слишком близко к краю. Проверьте ось.";
            if (Step==1 && Math.Abs((double)n-Result.Mid)<span*.15) Hint="Нажмите левую педаль до упора.";
            if (Step==2 && (n-Result.Mid)*Math.Sign(Result.Left-Result.Mid)>-span*.15)
                Hint="Нажмите правую педаль в обратную сторону.";
            if (Step==3 && Math.Abs(n-(double)Result.Mid)>span*.025) Hint="Отпустите обе педали.";
            if (Hint.Length>0) { Clear(); return; }
            double tolerance=Math.Max(2,span*(Step==0 || Step==3 ? .004 : .008));
            if (readings.Count>0 && (n<readings.Max()-tolerance || n>readings.Min()+tolerance)) Clear();
            if (readings.Count==0) since=ms;
            readings.Add(n);
            Progress=Math.Min(1,(ms-since)/(Step==0?1000.0:700.0));
            if (Progress<1 || readings.Count<4) return;
            readings.Sort();
            int value=readings[readings.Count/2];
            if (Step==0) Result.Mid=value;
            if (Step==1) Result.Left=value;
            if (Step==2) Result.Right=value;
            if (Step==3) Result.Date=DateTime.Now.ToString("dd.MM.yyyy HH:mm");
            ++Step; Clear();
        }
    }
}
