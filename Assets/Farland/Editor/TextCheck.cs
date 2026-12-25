using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

/// Every captured view keeps its text readable, whole and apart.
public static partial class BattleCheck
{
    const float SmallestText = 24;
    static readonly HashSet<string> textFaults = new();

    static bool Shown(VisualElement e)
    {
        for (; e != null; e = e.parent)
            if (
                e.resolvedStyle.display == DisplayStyle.None
                || e.resolvedStyle.visibility == Visibility.Hidden
                || e.resolvedStyle.opacity < .05f
            )
                return false;
        return true;
    }

    /// The glyph area, not the box: a wide label may share its box with a neighbour.
    static Rect Glyphs(TextElement t)
    {
        var box = t.contentRect;
        bool wraps = t.resolvedStyle.whiteSpace == WhiteSpace.Normal;
        var size = t.MeasureTextSize(
            t.text,
            box.width + 1,
            wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined,
            0,
            VisualElement.MeasureMode.Undefined
        );
        string align = t.resolvedStyle.unityTextAlign.ToString();
        float x =
            align.EndsWith("Left") ? box.xMin
            : align.EndsWith("Right") ? box.xMax - size.x
            : box.center.x - size.x / 2;
        float y =
            align.StartsWith("Upper") ? box.yMin
            : align.StartsWith("Lower") ? box.yMax - size.y
            : box.center.y - size.y / 2;
        return t.LocalToWorld(new Rect(x, y, size.x, size.y));
    }

    static void InspectText(string view)
    {
        var root = doc.rootVisualElement;
        var found = new List<(TextElement text, Rect area)>();
        foreach (var t in root.Query<TextElement>().ToList())
        {
            if (string.IsNullOrWhiteSpace(t.text) || !Shown(t) || t.contentRect.width <= 0)
                continue;
            string id = $"{t.parent?.name}/{t.name}.{string.Join(".", t.GetClasses().Where(c => !c.StartsWith("unity")))}";
            void Fault(string kind, string detail = "")
            {
                if (textFaults.Add(kind + id + detail.Split('|')[0]))
                    File.AppendAllText(
                        "Logs/text.tsv",
                        $"{kind}\t{id}\t{t.text.Replace("\n", "⏎")}\t{detail}\t{view} {target.width}x{target.height}\n"
                    );
            }
            float least = t.resolvedStyle.fontSize;
            foreach (Match m in Regex.Matches(t.text, @"<size=(\d+)>"))
                least = Mathf.Min(least, float.Parse(m.Groups[1].Value));
            if (least < SmallestText)
                throw new Exception($"Text below {SmallestText} in {view}: {id} {least} {t.text}");
            var area = Glyphs(t);
            var own = t.worldBound;
            if (t.isElided || area.width > own.width + 2)
                Fault("wide", $"|{area.width:0}>{own.width:0}");
            // Line boxes hold spare leading, so only a real vertical squeeze is a fault.
            if (area.height * .8f > own.height + 1)
                Fault("tall", $"|{area.height:0}>{own.height:0}");
            // Scrolled content may legitimately run past its viewport.
            if (t.GetFirstAncestorOfType<ScrollView>() == null)
            {
                if (area.xMin < root.worldBound.xMin - 1 || area.xMax > root.worldBound.xMax + 1)
                    Fault("outside", $"|{area}");
                for (var p = t.parent; p != null && p != root; p = p.parent)
                    if (p is Button && p.name != "place" && (area.xMin < p.worldBound.xMin || area.xMax > p.worldBound.xMax))
                        Fault("button", $"|{area.width:0} in {p.worldBound.width:0}");
            }
            area = Rect.MinMaxRect(
                area.xMin + 1,
                area.yMin + area.height * .22f,
                area.xMax - 1,
                area.yMax - area.height * .22f
            );
            foreach (var other in found)
                if (
                    other.text.parent == t.parent
                    || other.text.parent?.parent == t.parent?.parent
                    || t.GetFirstAncestorOfType<Button>() is { } button && button.Contains(other.text)
                )
                    if (other.area.Overlaps(area))
                        Fault("overlap", $"{other.text.name}|{other.text.text}");
            found.Add((t, area));
        }
    }
}
