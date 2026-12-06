using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace TotalWarModLauncher.Core.Localization
{
    /// <summary>A language file found in the Languages folder.</summary>
    public sealed class LanguageInfo
    {
        /// <summary>File name without ".json": "en", "it", "pt-BR"...</summary>
        public string Code { get; set; }

        /// <summary>What the language calls itself ("Italiano"), from the "_language" entry of the file.</summary>
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// The texts of the launcher in the language the user picked.
    ///
    /// Everything in the code and in the designer is written in English, and the English text is also the key:
    /// a language file is a flat JSON object, "English text": "translated text". Whatever a file doesn't have
    /// stays in English, so a half finished translation still works.
    ///
    /// The languages we ship are inside the exe, so the launcher is one file. On top of those, every *.json in a
    /// "Languages" folder next to the exe is a language too: drop a new file there and it shows up in the list.
    /// A file with the code of a built-in language ("it.json") changes only the texts it has.
    /// </summary>
    public static class Lang
    {
        public const string DefaultCode = "en";

        /// <summary>Entry of a language file with the name of the language itself.</summary>
        public const string NameKey = "_language";

        private static Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.Ordinal);

        // Where the built-in languages are: resources called "Languages.<code>.json" in this assembly.
        private const string EmbeddedPrefix = "Languages.";
        private static Assembly embedded;

        /// <summary>Code of the language in use.</summary>
        public static string Code { get; private set; }

        /// <summary>Where the language files are.</summary>
        public static string Folder { get; private set; }

        /// <summary>Raised after the language changed, so open windows can rewrite their texts.</summary>
        public static event EventHandler Changed;

        static Lang()
        {
            Code = DefaultCode;
            Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Languages");
        }

        /// <summary>The built-in languages are the "Languages.*.json" resources of this assembly (the exe).</summary>
        public static void UseEmbedded(Assembly assembly)
        {
            embedded = assembly;
        }

        /// <summary>Every language, built in or from the folder, English first. English is always there.</summary>
        public static List<LanguageInfo> Available()
        {
            var found = new List<LanguageInfo>();
            foreach (string code in EmbeddedCodes())
            {
                AddLanguage(found, code, ReadEmbedded(code));
            }

            if (Directory.Exists(Folder))
            {
                foreach (string path in Directory.GetFiles(Folder, "*.json"))
                {
                    AddLanguage(found, Path.GetFileNameWithoutExtension(path), Read(path));
                }
            }

            if (!found.Any(language => string.Equals(language.Code, DefaultCode, StringComparison.OrdinalIgnoreCase)))
            {
                found.Add(new LanguageInfo { Code = DefaultCode, Name = "English" });
            }

            return found
                .OrderBy(language => string.Equals(language.Code, DefaultCode, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(language => language.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        // A file in the folder with the code of a language we already have only renames it, if it says how.
        private static void AddLanguage(List<LanguageInfo> found, string code, Dictionary<string, string> texts)
        {
            if (texts == null)
            {
                return;
            }

            string name;
            bool named = texts.TryGetValue(NameKey, out name) && name.Trim().Length > 0;
            LanguageInfo known = found.FirstOrDefault(language => string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase));
            if (known == null)
            {
                found.Add(new LanguageInfo { Code = code, Name = named ? name.Trim() : DefaultName(code) });
            }
            else if (named)
            {
                known.Name = name.Trim();
            }
        }

        /// <summary>
        /// Writes the built-in languages as files into the Languages folder (the ones that aren't there yet), so there's
        /// something to copy and translate. Returns the folder.
        /// </summary>
        public static string ExportBuiltIn()
        {
            Directory.CreateDirectory(Folder);
            foreach (string code in EmbeddedCodes())
            {
                string path = Path.Combine(Folder, code + ".json");
                if (File.Exists(path))
                {
                    continue;
                }

                using (Stream stream = embedded.GetManifestResourceStream(EmbeddedPrefix + code + ".json"))
                using (FileStream file = File.Create(path))
                {
                    stream.CopyTo(file);
                }
            }

            return Folder;
        }

        /// <summary>Looks for the language files in another folder (the tests do).</summary>
        public static void UseFolder(string folder)
        {
            Folder = folder;
        }

        /// <summary>
        /// Switches language. A code without a file (or with a broken one) gives English.
        /// Null picks the language of Windows if there's a file for it.
        /// </summary>
        public static void Set(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                code = SystemLanguage();
            }

            Dictionary<string, string> loaded = Load(code);
            if (loaded == null)
            {
                code = DefaultCode;
                loaded = Load(DefaultCode) ?? new Dictionary<string, string>(StringComparer.Ordinal);
            }

            texts = loaded;
            Code = code;

            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }

        /// <summary>The text in the current language; the English one if the language doesn't have it.</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english))
            {
                return english;
            }

            string translated;
            return texts.TryGetValue(english, out translated) && translated.Length > 0 ? translated : english;
        }

        /// <summary>Same, for texts with {0} {1} placeholders.</summary>
        public static string T(string english, params object[] values)
        {
            try
            {
                return string.Format(CultureInfo.CurrentCulture, T(english), values);
            }
            catch (FormatException)
            {
                // A translation with a wrong placeholder must not take the launcher down.
                return string.Format(CultureInfo.CurrentCulture, english, values);
            }
        }

        /// <summary>The language of Windows, if we have it ("pt-BR" first, then "pt").</summary>
        private static string SystemLanguage()
        {
            CultureInfo culture = CultureInfo.CurrentUICulture;
            foreach (string candidate in new[] { culture.Name, culture.TwoLetterISOLanguageName })
            {
                if (!string.IsNullOrEmpty(candidate)
                    && (File.Exists(Path.Combine(Folder, candidate + ".json")) || EmbeddedCodes().Contains(candidate, StringComparer.OrdinalIgnoreCase)))
                {
                    return candidate;
                }
            }

            return DefaultCode;
        }

        /// <summary>The texts of a language: the built-in ones, with whatever its file in the folder says on top. Null if there's neither.</summary>
        private static Dictionary<string, string> Load(string code)
        {
            if (code.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return null;
            }

            Dictionary<string, string> builtIn = ReadEmbedded(code);
            Dictionary<string, string> file = Read(Path.Combine(Folder, code + ".json"));
            if (builtIn == null || file == null)
            {
                return builtIn ?? file;
            }

            foreach (KeyValuePair<string, string> pair in file)
            {
                if (pair.Value.Length > 0)
                {
                    builtIn[pair.Key] = pair.Value;
                }
            }

            return builtIn;
        }

        private static List<string> EmbeddedCodes()
        {
            if (embedded == null)
            {
                return new List<string>();
            }

            return embedded.GetManifestResourceNames()
                .Where(name => name.StartsWith(EmbeddedPrefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .Select(name => name.Substring(EmbeddedPrefix.Length, name.Length - EmbeddedPrefix.Length - ".json".Length))
                .ToList();
        }

        private static Dictionary<string, string> ReadEmbedded(string code)
        {
            string resource = EmbeddedCodes().FirstOrDefault(known => string.Equals(known, code, StringComparison.OrdinalIgnoreCase));
            if (resource == null)
            {
                return null;
            }

            using (Stream stream = embedded.GetManifestResourceStream(EmbeddedPrefix + resource + ".json"))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                return Parse(reader.ReadToEnd());
            }
        }

        private static string DefaultName(string code)
        {
            try
            {
                string name = CultureInfo.GetCultureInfo(code).NativeName;
                return name.Length > 0 ? char.ToUpper(name[0], CultureInfo.CurrentCulture) + name.Substring(1) : code;
            }
            catch (CultureNotFoundException)
            {
                return code;
            }
        }

        private static Dictionary<string, string> Parse(string json)
        {
            var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var raw = serializer.Deserialize<Dictionary<string, object>>(json);
            if (raw == null)
            {
                return null;
            }

            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object> pair in raw)
            {
                string value = pair.Value as string;
                if (value != null)
                {
                    result[pair.Key] = value;
                }
            }

            return result;
        }

        /// <summary>A language file as a dictionary, null if it can't be read. Entries that aren't text are skipped.</summary>
        private static Dictionary<string, string> Read(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }

                return Parse(File.ReadAllText(path, Encoding.UTF8));
            }
            catch (Exception error)
            {
                if (error is IOException || error is UnauthorizedAccessException || error is ArgumentException || error is InvalidOperationException)
                {
                    return null;
                }

                throw;
            }
        }
    }
}
