using System;
using System.Globalization;
using System.Threading;

namespace Rudder
{
    internal static class L
    {
        // Keep the Windows UI language separate from the user's in-app override.
        static readonly CultureInfo windows;
        static volatile CultureInfo display;
        static L()
        {
            windows=CultureInfo.CurrentUICulture;
            display=Resolve("auto",windows);
        }
        internal static CultureInfo Resolve(string choice,CultureInfo system)
        {
            bool ru=choice=="ru" || (choice!="en" && system.TwoLetterISOLanguageName=="ru");
            return CultureInfo.GetCultureInfo(ru?"ru-RU":"en-US");
        }
        internal static CultureInfo Culture {get{return display;}}
        internal static bool Russian {get{return display.TwoLetterISOLanguageName=="ru";}}
        internal static string T(string russian,string english){return Russian?russian:english;}
        internal static string AutomaticName {get{return windows.NativeName;}}
        internal static void Apply(string choice)
        {
            display=Resolve(choice,windows);
            Thread.CurrentThread.CurrentUICulture=display;
            Thread.CurrentThread.CurrentCulture=display;
        }
    }
}
