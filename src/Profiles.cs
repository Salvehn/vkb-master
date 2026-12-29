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
        public string Name = L.T("Основной","Default");
        public double Dead = 2, Edge = 1, Expo = 25, Smooth = 0;
        public bool Inverted;
        public Dictionary<string,Profile> StickAxes;
        public Profile Copy()
        {
            var copy=Snapshot();
            if(StickAxes!=null)copy.StickAxes=StickAxes.ToDictionary(p=>p.Key,p=>p.Value.Snapshot());
            return copy;
        }
        internal Profile Snapshot()
        {
            var p=(Profile)MemberwiseClone();
            p.StickAxes=null;
            return p;
        }
        public void Validate()
        {
            Dead = Bound(Dead, 0, 25);
            Edge = Bound(Edge, 0, 25);
            Expo = Bound(Expo, -75, 100);
            Smooth = Bound(Smooth, 0, 150);
            if(StickAxes!=null)
            {
                StickAxes=StickAxes.Where(pair=>pair.Value!=null).ToDictionary(pair=>pair.Key,pair=>pair.Value);
                foreach(var axis in StickAxes.Values){axis.StickAxes=null;axis.Validate();}
            }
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

    public sealed class InputSettings
    {
        public string Axis;
        public Dictionary<string,Limits> Cal;
    }

    public sealed class Config
    {
        public string Language="auto";
        public List<Profile> Profiles = new List<Profile> {
            new Profile(), new Profile {Name=L.T("Вертолёт","Helicopter"),Dead=.5,Edge=0,Expo=12,Smooth=10},
            new Profile {Name=L.T("Линейный","Linear"),Dead=0,Edge=0,Expo=0,Smooth=0} };
        public int Current;
        public string Axis = "Rx", OutAxis = "Rz";
        public int OutId = 1;
        public Dictionary<string,Limits> Cal = new Dictionary<string,Limits>();
        // The current axis and calibration retain the 1.x JSON shape. When
        // moving between controllers only their input settings are swapped.
        public string PreferredDevice="", BoundDevice="";
        public bool Stick;
        public Dictionary<string,bool> PedalVersions=new Dictionary<string,bool>();
        internal bool UseMkV(PedalDevice device)
        {
            string key=device==null?BoundDevice:device.Key;
            bool selected;
            if(!String.IsNullOrEmpty(key) && PedalVersions.TryGetValue(key,out selected))return selected;
            return device!=null && device.MkV;
        }
        public Dictionary<string,bool> LeverAxes=new Dictionary<string,bool>();
        [ScriptIgnore] public bool Lever {
            get{bool value;return Stick && LeverAxes.TryGetValue(BoundDevice+"/"+Axis,out value) && value;}
            set{if(Stick && Axis!="")LeverAxes[BoundDevice+"/"+Axis]=value;}
        }
        public Dictionary<string,InputSettings> OtherInputs=new Dictionary<string,InputSettings>();
        const string Legacy="legacy-011F";
        static string Slot(string key,bool stick) {return stick?"stick-"+key:key;}
        // Only the original standalone 011F can claim settings saved before
        // profiles acquired device keys. The artwork preference is independent.
        static bool AcceptsLegacy(PedalDevice device,bool stick)
        {
            return !stick && device.Dedicated && device.Product==0x011F && !device.MkV;
        }
        InputSettings FindInput(PedalDevice device,bool stick)
        {
            if(Stick==stick && (BoundDevice==device.Key || (BoundDevice=="" && AcceptsLegacy(device,stick))))
                return new InputSettings{Axis=Axis,Cal=Cal};
            InputSettings saved;
            if(OtherInputs.TryGetValue(Slot(device.Key,stick),out saved))return saved;
            if(AcceptsLegacy(device,stick) && OtherInputs.TryGetValue(Legacy,out saved))return saved;
            return null;
        }
        internal string AxisFor(PedalDevice device,bool stick=false)
        {
            var input=FindInput(device,stick);
            if(input!=null && device.Axes.Contains(input.Axis))return input.Axis;
            if(stick)return device.Axes.Contains("X")?"X":device.Axes.FirstOrDefault()??"";
            return device.SuggestedAxis;
        }
        internal bool Bind(PedalDevice device,bool stick=false)
        {
            if(device==null || (PreferredDevice=="" ? (stick || !device.Dedicated) : PreferredDevice!=device.Key))return false;
            string axis=AxisFor(device,stick);
            if(BoundDevice==device.Key && Stick==stick && Axis==axis)return false;
            if(BoundDevice!=device.Key || Stick!=stick)
            {
                var next=FindInput(device,stick);
                if(BoundDevice!="") OtherInputs[Slot(BoundDevice,Stick)]=new InputSettings{Axis=Axis,Cal=Cal};
                else if(!AcceptsLegacy(device,stick)) OtherInputs[Legacy]=new InputSettings{Axis=Axis,Cal=Cal};
                if(!OtherInputs.Remove(Slot(device.Key,stick)) && AcceptsLegacy(device,stick))OtherInputs.Remove(Legacy);
                Cal=next!=null && next.Cal!=null?next.Cal:new Dictionary<string,Limits>();
                BoundDevice=device.Key;
                Stick=stick;
            }
            Axis=axis;
            return true;
        }
        [ScriptIgnore] public Profile Selected { get { return Profiles[Current]; } }
        [ScriptIgnore] public Profile Response
        {
            get
            {
                if(!Stick)return Selected;
                if(Selected.StickAxes==null)Selected.StickAxes=new Dictionary<string,Profile>();
                string key=BoundDevice+"/"+Axis;
                Profile tuning;
                if(!Selected.StickAxes.TryGetValue(key,out tuning))
                    Selected.StickAxes[key]=tuning=new Profile{Dead=0,Edge=0,Expo=0};
                return tuning;
            }
        }
        public void ResetResponse()
        {
            if(Stick){if(Selected.StickAxes!=null)Selected.StickAxes.Remove(BoundDevice+"/"+Axis);}
            else Profiles[Current]=new Profile{Name=Selected.Name,StickAxes=Selected.StickAxes};
        }
        public void Validate()
        {
            Language=(Language??"").Trim().ToLowerInvariant();
            if (Language!="ru" && Language!="en") Language="auto";
            if (Profiles == null) throw new InvalidDataException();
            Profiles = Profiles.Where(p=>p!=null && !String.IsNullOrWhiteSpace(p.Name) && p.Name.Length<=26)
                      .GroupBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();
            if (Profiles.Count==0) throw new InvalidDataException();
            foreach (Profile p in Profiles) p.Validate();
            if (Current<0 || Current>=Profiles.Count) Current=0;
            if (Cal==null) Cal=new Dictionary<string,Limits>();
            PreferredDevice=PreferredDevice??"";
            BoundDevice=BoundDevice??"";
            if(OtherInputs==null)OtherInputs=new Dictionary<string,InputSettings>();
            if(LeverAxes==null)LeverAxes=new Dictionary<string,bool>();
            if(PedalVersions==null)PedalVersions=new Dictionary<string,bool>();
            if (String.IsNullOrEmpty(Axis)) Axis=BoundDevice==""?"Rx":"";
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
                    if (file!=path) notice=L.T("Профили восстановлены из копии","Profiles restored from backup");
                    return c;
                }
                catch(Exception) { }
            }
            notice=L.T("Ошибка чтения профилей. Загружены стандартные.","Could not read profiles. Defaults loaded.");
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
            var p=Response;
            var text=new StringBuilder(L.T("Вход HID (%);Код HID;После калибровки (%);Выход без сглаживания (%)\r\n",
                                           "HID input (%),HID code,Calibrated (%),Unsmoothed output (%)\r\n"));
            string row=L.Russian?"{0:F2};{1};{2:F2};{3:F2}\r\n":"{0:F2},{1},{2:F2},{3:F2}\r\n";
            var points = new SortedSet<int> { c.Left, c.Mid, c.Right };
            for(int i=0;i<=100;i++) points.Add((int)Math.Round(a.Minimum+((double)a.Maximum-a.Minimum)*i/100.0));
            bool lever=Lever;
            Func<double,double> percent=x=>lever?(1+x)*50:x*100;
            foreach(int n in points)
            {
                double x = c.Normalize(n);
                text.AppendFormat(L.Culture,row,
                    percent(Limits.Defaults(a).Normalize(n)),n,percent(x),percent(p.Response(x)));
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
        public readonly bool Lever;
        public Wizard(AxisSample a,bool lever=false)
        {
            Lever=lever;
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
            if(Lever)
            {
                double pct=(n-(double)Result.Low)/span;
                if(pct>.35 && pct<.65)Hint=L.T("Переместите рычаг до упора.","Move the lever to a stop.");
                else if(Step==1 && (Math.Abs(n-(double)Result.Left)<.4*span ||
                    (pct>.5)==(Result.Left>(Result.Low+span/2))))Hint=L.T("Переместите рычаг к противоположному упору.","Move the lever to the opposite stop.");
            }
            else
            {
                if (Step==0 && Math.Abs((n-(double)Result.Low)/span-.5)>.33) Hint=L.T("Центр слишком близко к краю. Проверьте ось.","Center too near the edge. Check the axis.");
                if (Step==1 && Math.Abs((double)n-Result.Mid)<span*.15) Hint=L.T("Доведите ось до первого упора.","Move to the first stop.");
                if (Step==2 && (n-(double)Result.Mid)*Math.Sign(Result.Left-(double)Result.Mid)>-span*.15)
                    Hint=L.T("Доведите ось до противоположного упора.","Move to the opposite stop.");
                if (Step==3 && Math.Abs(n-(double)Result.Mid)>span*.025) Hint=L.T("Верните ось в центр.","Recenter the axis.");
            }
            if (Hint.Length>0) { Clear(); return; }
            double tolerance=Math.Max(2,span*(Step==0 || Step==3 ? .004 : .008));
            if (readings.Count>0 && (n<readings.Max()-tolerance || n>readings.Min()+tolerance)) Clear();
            if (readings.Count==0) since=ms;
            readings.Add(n);
            Progress=Math.Min(1,(ms-since)/(Step==0 && !Lever?1000.0:700.0));
            if (Progress<1 || readings.Count<4) return;
            readings.Sort();
            int value=readings[readings.Count/2];
            if(Lever)
            {
                if(Step==0){Result.Left=value;Step=1;}
                else
                {
                    Result.Right=value;
                    Result.Mid=(int)Math.Ceiling((Result.Left+(double)value)/2);
                    Result.Date=DateTime.Now.ToString("dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture);
                    Step=4;
                }
                Clear();return;
            }
            if (Step==0) Result.Mid=value;
            if (Step==1) Result.Left=value;
            if (Step==2) Result.Right=value;
            if (Step==3) Result.Date=DateTime.Now.ToString("dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture);
            ++Step; Clear();
        }
    }
}
