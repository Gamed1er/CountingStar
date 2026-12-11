using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CountingStar.Sky.Stars
{
    /// <summary>
    /// Star names keyed by Hipparcos number, loaded from the tab-separated file built by
    /// StarNameImporter (Editor). Decides what a star is called on screen: see <see cref="TitleOf"/>.
    /// </summary>
    public class StarNames
    {
        /// <summary>Lines starting with this are comments in the names file.</summary>
        public const char CommentMark = '#';
        const string Separator = "／";

        struct Entry
        {
            public string Chinese, English, Designation;
            public bool HasName => Chinese.Length > 0 || English.Length > 0;
        }

        readonly Dictionary<int, Entry> entries = new();

        /// <summary>Columns: HIP, Chinese name, English name, Bayer/Flamsteed designation. All but HIP may be empty.</summary>
        public static StarNames Load(TextAsset asset)
        {
            var names = new StarNames();
            using var reader = new StringReader(asset.text);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0 || line[0] == CommentMark) continue;
                string[] f = line.Split('\t');
                if (f.Length != 4) throw new InvalidDataException($"Bad star name line: '{line}'");
                names.entries[int.Parse(f[0], CultureInfo.InvariantCulture)] =
                    new Entry { Chinese = f[1], English = f[2], Designation = f[3] };
            }
            return names;
        }

        /// <summary>
        /// Main text: "Chinese／English" (or whichever exists), else the Bayer/Flamsteed designation,
        /// else the HIP number.
        /// </summary>
        public string TitleOf(int hip)
        {
            if (!entries.TryGetValue(hip, out Entry e)) return $"HIP {hip}";
            if (!e.HasName) return e.Designation;
            if (e.Chinese.Length == 0) return e.English;
            return e.English.Length == 0 ? e.Chinese : e.Chinese + Separator + e.English;
        }

        /// <summary>Small text: the Bayer/Flamsteed designation, or empty if there is none or it is already the title.</summary>
        public string SubtitleOf(int hip) =>
            entries.TryGetValue(hip, out Entry e) && e.HasName ? e.Designation : "";
    }
}
