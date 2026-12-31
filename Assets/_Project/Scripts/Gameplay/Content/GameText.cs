using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Content
{
    /// <summary>Player-facing text merged from every Key,Text table.</summary>
    public sealed class GameText : IGameText
    {
        private readonly Dictionary<string, string> _texts = new();
        private readonly Dictionary<string, string> _formats = new();
        private static readonly Regex s_namedParameter = new(@"(?<!\{)\{(\p{L}[\p{L}\p{Nd}_]*)\}(?!\})");

        /// <param name="files">File name to csv text.</param>
        public GameText(IReadOnlyDictionary<string, string> files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }
            foreach (var file in files)
            {
                foreach (var row in CsvTable.Parse(file.Key, file.Value))
                {
                    var text = row.Text("Text");
                    if (text.Length == 0)
                    {
                        throw row.Invalid("Text", "is empty");
                    }
                    // Two features may list a shared line, but not with two wordings.
                    if (_texts.TryGetValue(row.Id, out var other) && other != text)
                    {
                        throw row.Invalid("Key", "another text file gives this key different wording");
                    }
                    _texts[row.Id] = text;
                    if (s_namedParameter.IsMatch(text))
                    {
                        _formats[row.Id] = PositionalFormat(text);
                    }
                }
            }
        }

        public string Get(string key, params object[] args)
        {
            if (key == null)
            {
                return string.Empty;
            }
            if (!_texts.TryGetValue(key, out var text))
            {
                return key;
            }
            if (args == null || args.Length == 0)
            {
                return text;
            }

            var values = new object[args.Length];
            for (var i = 0; i < args.Length; i++)
            {
                values[i] = args[i] is TextRef nested ? Get(nested) : args[i];
            }
            try
            {
                return string.Format(CultureInfo.InvariantCulture, _formats.TryGetValue(key, out var format) ? format : text, values);
            }
            catch (FormatException)
            {
                // A placeholder the caller did not fill: show the raw line so the gap is seen, not a crash.
                return text;
            }
        }

        public string Get(TextRef text)
        {
            return text.IsEmpty ? string.Empty : Get(text.Key, text.Args);
        }

        public bool Has(string key)
        {
            return key != null && _texts.ContainsKey(key);
        }

        private static string PositionalFormat(string text)
        {
            var positions = new Dictionary<string, int>(StringComparer.Ordinal);
            return s_namedParameter.Replace(text, match =>
            {
                var name = match.Groups[1].Value;
                if (!positions.TryGetValue(name, out var index))
                {
                    index = positions.Count;
                    positions.Add(name, index);
                }
                return "{" + index.ToString(CultureInfo.InvariantCulture) + "}";
            });
        }
    }
}
