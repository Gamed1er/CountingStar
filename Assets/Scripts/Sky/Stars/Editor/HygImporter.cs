using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CountingStar.Sky.Stars.Editor
{
    /// <summary>
    /// Converts the HYG CSV (git-ignored, in RawData/HYG/) into the compact binary catalog read by
    /// <see cref="StarCatalog"/>. Run from the menu: CountingStar > Import HYG Catalog.
    /// HYG is CC BY-SA 4.0 (astronexus/HYG-Database).
    /// </summary>
    public static class HygImporter
    {
        const string SourcePath = "RawData/HYG/hygdata_v41.csv";
        const string OutputPath = "Assets/Data/Stars/hyg_v41.bytes";

        struct Row
        {
            public int Hip;
            public float RaRad, DecRad, Mag, Ci;
            public string Name;
        }

        [MenuItem("CountingStar/Import HYG Catalog")]
        public static void Import()
        {
            if (!File.Exists(SourcePath))
            {
                Debug.LogError($"HYG source not found at {Path.GetFullPath(SourcePath)}. Download hygdata_v41.csv from github.com/astronexus/HYG-Database.");
                return;
            }

            var rows = new List<Row>(120000);
            using (var reader = new StreamReader(SourcePath))
            {
                string[] header = SplitCsv(reader.ReadLine());
                int iId = Column(header, "id"), iHip = Column(header, "hip"), iProper = Column(header, "proper");
                int iRa = Column(header, "rarad"), iDec = Column(header, "decrad");
                int iMag = Column(header, "mag"), iCi = Column(header, "ci");

                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] f = SplitCsv(line);
                    if (f[iId] == "0") continue; // Sol
                    if (!TryFloat(f[iMag], out float mag)) continue;
                    if (!TryFloat(f[iRa], out float ra) || !TryFloat(f[iDec], out float dec)) continue;

                    rows.Add(new Row
                    {
                        Hip = int.TryParse(f[iHip], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hip) ? hip : 0,
                        RaRad = ra,
                        DecRad = dec,
                        Mag = mag,
                        Ci = TryFloat(f[iCi], out float ci) ? ci : 0.65f, // missing colour → Sun-like
                        Name = f[iProper],
                    });
                }
            }

            // Brightest first: the runtime draws a prefix of the array up to the magnitude limit.
            rows.Sort((a, b) => a.Mag.CompareTo(b.Mag));

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            using (var writer = new BinaryWriter(File.Create(OutputPath)))
            {
                writer.Write(StarCatalog.Magic);
                writer.Write(StarCatalog.FormatVersion);
                writer.Write(rows.Count);
                foreach (Row r in rows)
                {
                    writer.Write(r.Hip);
                    writer.Write(r.RaRad);
                    writer.Write(r.DecRad);
                    writer.Write(r.Mag);
                    writer.Write(r.Ci);
                    writer.Write(r.Name ?? "");
                }
            }
            AssetDatabase.ImportAsset(OutputPath);
            Debug.Log($"HYG import: {rows.Count} stars written to {OutputPath}");
        }

        internal static int Column(string[] header, string name)
        {
            int i = System.Array.IndexOf(header, name);
            if (i < 0) throw new System.Exception($"HYG column '{name}' not found");
            return i;
        }

        static bool TryFloat(string s, out float value) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        /// <summary>Splits one CSV line, honouring double-quoted fields.</summary>
        internal static string[] SplitCsv(string line)
        {
            var fields = new List<string>(40);
            var sb = new System.Text.StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else sb.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { fields.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            fields.Add(sb.ToString());
            return fields.ToArray();
        }
    }
}
