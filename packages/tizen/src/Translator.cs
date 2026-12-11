using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

using Tizen.Applications;

namespace Stremio.Translations
{
    public static partial class Translator
    {
        public const string DefaultLocale = "en-US";

        private const string DirectoryName = "translations";

        private static readonly Regex Placeholder = new(@"\$ ?\{(\d+)\}", RegexOptions.Compiled);
        private static readonly object Lock = new();
        private static Dictionary<string, string> _default;
        private static Dictionary<string, string> _current;

        public static string Locale { get; private set; }

        public static IReadOnlyList<(string Locale, string Name)> Locales => LocaleNames;

        public static event Action LocaleChanged;

        private static string Directory =>
            Path.Combine(Application.Current.DirectoryInfo.Resource, DirectoryName);

        public static void SetLocale(string locale)
        {
            var resolved = ResolveLocale(locale);
            lock (Lock)
            {
                if (resolved == Locale && _current != null)
                    return;

                Locale = resolved;
                _default ??= Load(DefaultLocale);
                _current = Locale == DefaultLocale ? _default : Load(Locale);
                Log($"[translations] using {Locale} (requested '{locale}')");
            }

            LocaleChanged?.Invoke();
        }

        public static string Get(string key) => TryGet(key, out var value) ? value : key ?? string.Empty;

        public static string Get(string key, params object[] args) =>
            Placeholder.Replace(Get(key), match =>
            {
                var index = int.Parse(match.Groups[1].Value) - 1;
                return index >= 0 && index < args.Length ? Convert.ToString(args[index]) : match.Value;
            });

        public static bool TryGet(string key, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(key))
                return false;

            if (_current == null)
                SetLocale(SystemLocale());

            if (_current.TryGetValue(key, out value) && !string.IsNullOrEmpty(value))
                return true;

            return _default.TryGetValue(key, out value) && !string.IsNullOrEmpty(value);
        }

        private static string SystemLocale()
        {
            try
            {
                return Tizen.System.SystemSettings.LocaleLanguage;
            }
            catch (Exception ex)
            {
                Log($"[translations] failed to read system locale: {ex.Message}");
                return DefaultLocale;
            }
        }

        public static string ResolveLocale(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale))
                return DefaultLocale;

            var tag = locale.Trim().Split('.', '@')[0].Replace('_', '-');
            var language = tag.Split('-')[0];

            var available = LocaleNames.Select(entry => entry.Locale).ToArray();
            return available.FirstOrDefault(name => string.Equals(name, tag, StringComparison.OrdinalIgnoreCase))
                ?? available.FirstOrDefault(name => name.StartsWith(language + "-", StringComparison.OrdinalIgnoreCase))
                ?? DefaultLocale;
        }

        private static void Log(string line) => Console.WriteLine(line);

        private static Dictionary<string, string> Load(string locale)
        {
            var path = Path.Combine(Directory, locale + ".json");
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
                    ?? new Dictionary<string, string>();
            }
            catch (Exception ex)
            {
                Log($"[translations] failed to load {path}: {ex.Message}");
                return new Dictionary<string, string>();
            }
        }
    }
}
