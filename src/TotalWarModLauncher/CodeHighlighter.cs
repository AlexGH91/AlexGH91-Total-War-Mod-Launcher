using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace TotalWarModLauncher
{
    /// <summary>
    /// Colours for scripts and xml in the file compare window: comments, strings, numbers, keywords, tags, attributes.
    /// The text is turned straight into RTF, because colouring a RichTextBox selection by selection takes ages on a
    /// big script. Not a real parser, just enough to make a file readable.
    /// </summary>
    internal static class CodeHighlighter
    {
        private const byte Plain = 0, Comment = 1, Text = 2, Number = 3, Keyword = 4, Tag = 5, Attribute = 6, Punctuation = 7;

        private static readonly HashSet<string> LuaKeywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "and", "break", "do", "else", "elseif", "end", "false", "for", "function", "goto", "if", "in", "local",
            "nil", "not", "or", "repeat", "return", "then", "true", "until", "while",
        };

        /// <summary>RTF for the text, coloured by file type; lines listed in markedLines get a background.</summary>
        public static string ToRtf(string text, string path, ICollection<int> markedLines, Color markColour, Color foreColour, bool dark, string fontName, float fontSize)
        {
            byte[] kinds = Classify(text, path);

            // Editor-like colours, one set for dark themes and one for light ones.
            Color[] colours = dark
                ? new[] { foreColour, Color.FromArgb(106, 153, 85), Color.FromArgb(206, 145, 120), Color.FromArgb(181, 206, 168), Color.FromArgb(86, 156, 214), Color.FromArgb(86, 156, 214), Color.FromArgb(156, 220, 254), Color.FromArgb(128, 128, 128) }
                : new[] { foreColour, Color.FromArgb(0, 128, 0), Color.FromArgb(163, 21, 21), Color.FromArgb(9, 134, 88), Color.FromArgb(0, 0, 255), Color.FromArgb(128, 0, 0), Color.FromArgb(200, 0, 0), Color.FromArgb(110, 110, 110) };

            var rtf = new StringBuilder(text.Length * 2 + 512);
            rtf.Append(@"{\rtf1\ansi\deff0{\fonttbl{\f0\fmodern ").Append(fontName).Append(@";}}{\colortbl;");
            foreach (Color colour in colours)
            {
                rtf.Append(@"\red").Append(colour.R).Append(@"\green").Append(colour.G).Append(@"\blue").Append(colour.B).Append(';');
            }

            int markIndex = colours.Length + 1;
            rtf.Append(@"\red").Append(markColour.R).Append(@"\green").Append(markColour.G).Append(@"\blue").Append(markColour.B).Append(";}");
            rtf.Append(@"\f0\fs").Append((int)Math.Round(fontSize * 2)).Append(' ');

            int line = 0;
            int current = -1;
            bool marked = markedLines != null && markedLines.Contains(0);
            if (marked) rtf.Append(@"\highlight").Append(markIndex).Append(' ');
            for (int i = 0; i < text.Length; i++)
            {
                char character = text[i];
                if (character == '\n')
                {
                    if (marked) rtf.Append(@"\highlight0 ");
                    rtf.Append(@"\par").Append('\n');
                    line++;
                    marked = markedLines != null && markedLines.Contains(line);
                    if (marked) rtf.Append(@"\highlight").Append(markIndex).Append(' ');
                    continue;
                }

                if (kinds[i] != current)
                {
                    current = kinds[i];
                    rtf.Append(@"\cf").Append(current + 1).Append(' ');
                }

                switch (character)
                {
                    case '\\': rtf.Append(@"\\"); break;
                    case '{': rtf.Append(@"\{"); break;
                    case '}': rtf.Append(@"\}"); break;
                    case '\t': rtf.Append(@"\tab "); break;
                    default:
                        if (character < 128) rtf.Append(character);
                        else rtf.Append(@"\u").Append((short)character).Append('?');
                        break;
                }
            }

            rtf.Append('}');
            return rtf.ToString();
        }

        /// <summary>One kind per character.</summary>
        private static byte[] Classify(string text, string path)
        {
            var kinds = new byte[text.Length];
            string lower = path.ToLowerInvariant();
            if (lower.EndsWith(".lua", StringComparison.Ordinal))
            {
                Lua(text, kinds);
            }
            else if (lower.Contains(".xml") || text.TrimStart().StartsWith("<", StringComparison.Ordinal))
            {
                Xml(text, kinds);
            }

            return kinds;
        }

        private static void Fill(byte[] kinds, int from, int to, byte kind)
        {
            for (int i = from; i < to && i < kinds.Length; i++) kinds[i] = kind;
        }

        private static void Lua(string text, byte[] kinds)
        {
            int i = 0;
            int length = text.Length;
            while (i < length)
            {
                char character = text[i];
                if (character == '-' && i + 1 < length && text[i + 1] == '-')
                {
                    int level;
                    int end = i + 2 < length && LongBracket(text, i + 2, out level) ? LongBracketEnd(text, i + 2, level) : LineEnd(text, i);
                    Fill(kinds, i, end, Comment);
                    i = end;
                }
                else if (character == '"' || character == '\'')
                {
                    int end = i + 1;
                    while (end < length && text[end] != character && text[end] != '\n')
                    {
                        end += text[end] == '\\' ? 2 : 1;
                    }

                    end = Math.Min(length, end + 1);
                    Fill(kinds, i, end, Text);
                    i = end;
                }
                else if (character == '[')
                {
                    int level;
                    if (LongBracket(text, i, out level))
                    {
                        int end = LongBracketEnd(text, i, level);
                        Fill(kinds, i, end, Text);
                        i = end;
                    }
                    else
                    {
                        kinds[i++] = Punctuation;
                    }
                }
                else if (char.IsDigit(character))
                {
                    int end = i;
                    while (end < length && (char.IsLetterOrDigit(text[end]) || text[end] == '.')) end++;
                    Fill(kinds, i, end, Number);
                    i = end;
                }
                else if (char.IsLetter(character) || character == '_')
                {
                    int end = i;
                    while (end < length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
                    if (LuaKeywords.Contains(text.Substring(i, end - i))) Fill(kinds, i, end, Keyword);
                    i = end;
                }
                else
                {
                    if (!char.IsWhiteSpace(character)) kinds[i] = Punctuation;
                    i++;
                }
            }
        }

        /// <summary>Is there a [[ or [==[ here? Level is the number of = signs.</summary>
        private static bool LongBracket(string text, int at, out int level)
        {
            level = 0;
            if (at >= text.Length || text[at] != '[') return false;
            int i = at + 1;
            while (i < text.Length && text[i] == '=') { level++; i++; }
            return i < text.Length && text[i] == '[';
        }

        private static int LongBracketEnd(string text, int at, int level)
        {
            string close = "]" + new string('=', level) + "]";
            int end = text.IndexOf(close, at + level + 2, StringComparison.Ordinal);
            return end < 0 ? text.Length : end + close.Length;
        }

        private static int LineEnd(string text, int at)
        {
            int end = text.IndexOf('\n', at);
            return end < 0 ? text.Length : end;
        }

        private static void Xml(string text, byte[] kinds)
        {
            int i = 0;
            int length = text.Length;
            while (i < length)
            {
                if (text[i] != '<')
                {
                    i++;
                    continue;
                }

                if (string.CompareOrdinal(text, i, "<!--", 0, 4) == 0)
                {
                    int end = text.IndexOf("-->", i + 4, StringComparison.Ordinal);
                    end = end < 0 ? length : end + 3;
                    Fill(kinds, i, end, Comment);
                    i = end;
                    continue;
                }

                if (string.CompareOrdinal(text, i, "<![CDATA[", 0, 9) == 0)
                {
                    int end = text.IndexOf("]]>", i + 9, StringComparison.Ordinal);
                    end = end < 0 ? length : end + 3;
                    Fill(kinds, i, end, Text);
                    i = end;
                    continue;
                }

                // A tag: < name attribute="value" ... >
                kinds[i++] = Punctuation;
                while (i < length && (text[i] == '/' || text[i] == '?' || text[i] == '!')) kinds[i++] = Punctuation;
                while (i < length && !char.IsWhiteSpace(text[i]) && text[i] != '>' && text[i] != '/') kinds[i++] = Tag;

                while (i < length && text[i] != '>')
                {
                    char character = text[i];
                    if (character == '"' || character == '\'')
                    {
                        int end = text.IndexOf(character, i + 1);
                        end = end < 0 ? length : end + 1;
                        Fill(kinds, i, end, Text);
                        i = end;
                    }
                    else if (character == '=' || character == '/' || character == '?')
                    {
                        kinds[i++] = Punctuation;
                    }
                    else if (char.IsWhiteSpace(character))
                    {
                        i++;
                    }
                    else if (character == '<')
                    {
                        break;  // Broken tag, start over from here.
                    }
                    else
                    {
                        kinds[i++] = Attribute;
                    }
                }

                if (i < length && text[i] == '>') kinds[i++] = Punctuation;
            }
        }
    }
}
