using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PopupLib.UI.RichText
{
    /// <summary>One clickable range in a parsed string.</summary>
    public sealed class LinkSpan
    {
        public string Id;
        // Indices into the final Unity string, and into the same string with its tags removed.
        public int RawStart, RawEnd;
        public int VisibleStart, VisibleEnd;
    }

    public sealed class ParsedText
    {
        /// <summary>The string handed to the Unity Text component. Contains no link tags, only colour tags around links.</summary>
        public string UnityText = string.Empty;
        public readonly List<LinkSpan> Links = new();
        /// <summary>Length of <see cref="UnityText"/> once Unity's own tags are removed.</summary>
        public int VisibleLength;
    }

    /// <summary>
    /// PopupLib markup is Unity's rich text (b, i, size, color, material, quad) plus
    /// <c>&lt;link=id&gt;text&lt;/link&gt;</c>. Links are turned into a coloured range here and
    /// into clickable areas by the label that displays the text.
    /// </summary>
    public static class Markup
    {
        private const char OpenMark = '\uE000';
        private const char CloseMark = '\uE001';

        private static readonly string[] UnityTags = { "b", "i", "size", "color", "material", "quad" };

        public static string Link(string id, string text) => "<link=" + id + ">" + text + "</link>";

        /// <summary>Makes user-supplied text safe to embed: nothing in it will be read as a tag.</summary>
        public static string Escape(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return string.Empty;
            return plain.Replace("<", "<\u200B");
        }

        public static ParsedText Parse(string markup, Color linkColor)
        {
            var result = new ParsedText();
            if (string.IsNullOrEmpty(markup)) return result;

            // Pass 1: swap link tags for private-use marks and remember the ids.
            var ids = new List<string>();
            var tmp = new StringBuilder(markup.Length);
            bool open = false;
            int i = 0;
            while (i < markup.Length)
            {
                if (markup[i] == '<')
                {
                    if (!open && StartsWithIgnoreCase(markup, i, "<link="))
                    {
                        int end = markup.IndexOf('>', i);
                        if (end > 0)
                        {
                            ids.Add(markup.Substring(i + 6, end - i - 6).Trim().Trim('"', '\''));
                            tmp.Append(OpenMark);
                            open = true;
                            i = end + 1;
                            continue;
                        }
                    }
                    else if (open && StartsWithIgnoreCase(markup, i, "</link>"))
                    {
                        tmp.Append(CloseMark);
                        open = false;
                        i += 7;
                        continue;
                    }
                }
                tmp.Append(markup[i]);
                i++;
            }
            if (open) tmp.Append(CloseMark);

            // Pass 2: build the Unity string, counting characters with and without tags.
            string colorTag = "<color=#" + Hex(linkColor) + ">";
            var final = new StringBuilder(tmp.Length + ids.Count * 24);
            int visible = 0;
            int linkIndex = 0;
            LinkSpan active = null;
            string s = tmp.ToString();
            i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == OpenMark)
                {
                    final.Append(colorTag);
                    active = new LinkSpan { Id = ids[linkIndex++], RawStart = final.Length, VisibleStart = visible };
                    i++;
                    continue;
                }
                if (c == CloseMark)
                {
                    if (active != null)
                    {
                        active.RawEnd = final.Length;
                        active.VisibleEnd = visible;
                        result.Links.Add(active);
                        active = null;
                    }
                    final.Append("</color>");
                    i++;
                    continue;
                }
                if (c == '<' && TryMatchTag(s, i, out int length, out bool isQuad))
                {
                    final.Append(s, i, length);
                    if (isQuad) visible++;
                    i += length;
                    continue;
                }
                final.Append(c);
                visible++;
                i++;
            }

            result.UnityText = final.ToString();
            result.VisibleLength = visible;
            return result;
        }

        private static string Hex(Color c)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255);
            int a = Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255);
            return r.ToString("X2") + g.ToString("X2") + b.ToString("X2") + a.ToString("X2");
        }

        private static bool StartsWithIgnoreCase(string s, int index, string prefix)
        {
            return string.Compare(s, index, prefix, 0, prefix.Length, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private static bool TryMatchTag(string s, int start, out int length, out bool isQuad)
        {
            length = 0;
            isQuad = false;
            int end = s.IndexOf('>', start + 1);
            if (end < 0 || end - start > 80) return false;

            int nameStart = start + 1;
            if (nameStart < end && s[nameStart] == '/') nameStart++;
            int nameEnd = nameStart;
            while (nameEnd < end && s[nameEnd] != '=' && s[nameEnd] != ' ') nameEnd++;
            if (nameEnd == nameStart) return false;

            string name = s[nameStart..nameEnd];
            foreach (string known in UnityTags)
            {
                if (string.Equals(known, name, StringComparison.OrdinalIgnoreCase))
                {
                    length = end - start + 1;
                    isQuad = known == "quad" && nameStart == start + 1;
                    return true;
                }
            }
            return false;
        }
    }
}
