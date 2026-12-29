using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Rudder
{
    internal static class StepTests
    {
        static Button[] Buttons(Panel panel, string prefix)
        {
            var matches = panel.Children.OfType<Button>().Where(b =>
                AutomationProperties.GetName(b).StartsWith(prefix, StringComparison.Ordinal)).ToArray();
            if (matches.Length != 4) throw new Exception("Expected four step buttons: " + prefix);
            return matches;
        }

        static void Press(Dashboard dash, Button button, int row, double expected)
        {
            var name = AutomationProperties.GetName(button);
            if (!button.IsEnabled || button.Visibility != Visibility.Visible)
                throw new Exception("Step button unavailable: " + name);
            var values = dash.controls.Select(s => s.Value).ToArray();
            values[row] = expected;
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var p = dash.cfg.Selected;
            var profile = new[] { p.Dead, p.Edge, p.Expo, p.Smooth };
            for (int i = 0; i < values.Length; ++i)
                if (values[i] != dash.controls[i].Value || values[i] != profile[i])
                    throw new Exception(name + ", row " + i + ": expected " + values[i] +
                        ", slider " + dash.controls[i].Value + ", profile " + profile[i]);
        }

        static void CheckCorners(Button button, CornerRadius expected)
        {
            button.ApplyTemplate();
            foreach (var name in new[] { "fill", "tint", "ring" })
            {
                var part = button.Template.FindName(name, button) as Border;
                if (part == null || part.CornerRadius != expected)
                    throw new Exception("Step button corner mismatch: " + name);
            }
        }

        public static void Verify(Dashboard dash)
        {
            if (dash.selected != 0 || dash.controls.Length != 4) throw new Exception("Expected four settings on page 0");
            var panel = (Panel)dash.controls[0].Parent;
            var less = Buttons(panel, "Уменьшить");
            var more = Buttons(panel, "Увеличить");
            double[] steps = { .5, .5, 1, 5 };
            double[] lower = { 0, 0, -75, 0 }, upper = { 25, 25, 100, 150 };
            double[] middle = { 4, 8, 0, 50 };
            var original = dash.controls.Select(s => s.Value).ToArray();
            try
            {
                for (int i = 0; i < 4; ++i) dash.controls[i].Value = middle[i];
                for (int i = 0; i < 4; ++i)
                {
                    var s = dash.controls[i];
                    CheckCorners(less[i], new CornerRadius(5, 0, 0, 5));
                    CheckCorners(more[i], new CornerRadius(0, 5, 5, 0));
                    Press(dash, less[i], i, middle[i] - steps[i]);
                    Press(dash, more[i], i, middle[i]);
                    Press(dash, more[i], i, middle[i] + steps[i]);
                    s.Value = lower[i] + steps[i] / 2;
                    Press(dash, less[i], i, lower[i]);
                    Press(dash, less[i], i, lower[i]);
                    Press(dash, more[i], i, lower[i] + steps[i]);
                    s.Value = upper[i] - steps[i] / 2;
                    Press(dash, more[i], i, upper[i]);
                    Press(dash, more[i], i, upper[i]);
                    Press(dash, less[i], i, upper[i] - steps[i]);
                    s.Value = middle[i];
                }
            }
            finally
            {
                for (int i = 0; i < 4; ++i) dash.controls[i].Value = original[i];
            }
            Console.WriteLine("PASS 36 step button clicks: four rows, direction, profile, isolation and bounds");
        }
    }
}
