using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Rudder
{
    internal static class IconTests
    {
        const double Tolerance = .6;

        static IEnumerable<T> Visible<T>(DependencyObject root) where T : UIElement
        {
            // Offscreen controls lack a presentation source, so IsVisible stays false.
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); ++i)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var element = child as UIElement;
                if (element != null && (element.Visibility != Visibility.Visible || element.Opacity == 0)) continue;
                if (child is T) yield return (T)child;
                foreach (var item in Visible<T>(child)) yield return item;
            }
        }

        static Rect Bounds(UIElement element, Visual parent)
        {
            return element.TransformToAncestor(parent).TransformBounds(new Rect(element.RenderSize));
        }

        static void Centered(Rect rect, UIElement owner, string name, bool checkX)
        {
            double dx = rect.Left + rect.Width / 2 - owner.RenderSize.Width / 2;
            double dy = rect.Top + rect.Height / 2 - owner.RenderSize.Height / 2;
            if (rect.IsEmpty || Math.Abs(dy) > Tolerance || (checkX && Math.Abs(dx) > Tolerance))
                throw new Exception(name + " off center, dx=" + dx + ", dy=" + dy);
        }

        public static void Verify(Dashboard dash,int expected=20)
        {
            var boxes = new Dictionary<Button, Rect>();
            int count = 0;
            foreach (var button in Visible<Button>(dash.Desktop))
            {
                string name = AutomationProperties.GetName(button);
                var box = Bounds(button, dash.Desktop);
                foreach (var other in boxes)
                {
                    var overlap = Rect.Intersect(box, other.Value);
                    if (overlap.Width > Tolerance && overlap.Height > Tolerance)
                        throw new Exception(name + " overlaps " + AutomationProperties.GetName(other.Key));
                }
                boxes.Add(button, box);
                var path = Visible<Path>(button).SingleOrDefault();
                if (path == null && button.Content is string) continue;
                if (path == null || path.Stroke == null || path.StrokeThickness <= 0)
                    throw new Exception("Missing button glyph: " + name);
                var pen = new Pen(path.Stroke, path.StrokeThickness) {
                    LineJoin = path.StrokeLineJoin, StartLineCap = path.StrokeStartLineCap, EndLineCap = path.StrokeEndLineCap
                };
                var ink = path.RenderedGeometry.GetRenderBounds(pen);
                Centered(ink, path, name + " stroke", true);
                var inButton = path.TransformToAncestor(button).TransformBounds(ink);
                Centered(inButton, button, name + " glyph", button.Content == path);
                if (button.Content != path)
                {
                    var label = Visible<TextBlock>(button).Single();
                    var text = Bounds(label, button);
                    if (text.Left < inButton.Right - Tolerance && text.Right > inButton.Left + Tolerance)
                        throw new Exception("Icon overlaps label: " + name);
                    Centered(Rect.Union(inButton, text), button, name + " icon and label", true);
                }
                ++count;
            }
            // Four caption actions, four tabs, two profile actions, calibration,
            // reset, and eight signed step controls must all be present.
            if (count != expected) throw new Exception("Expected " + expected + " icons, found " + count);
            Console.WriteLine("PASS {0} centered button glyphs and non-overlapping buttons", count);
        }
    }
}
