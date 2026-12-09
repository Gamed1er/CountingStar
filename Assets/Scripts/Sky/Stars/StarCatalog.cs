using System.IO;
using UnityEngine;

namespace CountingStar.Sky.Stars
{
    /// <summary>
    /// Star catalog loaded from the binary file built by HygImporter (Editor).
    /// Stars are sorted brightest first, so "all stars down to magnitude m" is a prefix of the arrays.
    /// Index = position in this sorted order; it is not stable across catalog versions, so save
    /// files use <see cref="Hip"/> instead.
    /// </summary>
    public class StarCatalog
    {
        public const int Magic = 0x52545343; // "CSTR"
        public const int FormatVersion = 1;

        public int Count { get; private set; }
        /// <summary>Hipparcos number, 0 if the star has none.</summary>
        public int[] Hip { get; private set; }
        /// <summary>Unit direction in the sky frame (see <see cref="SkyOrientation"/>).</summary>
        public Vector3[] Direction { get; private set; }
        public float[] Magnitude { get; private set; }
        /// <summary>B−V colour index.</summary>
        public float[] ColorIndex { get; private set; }
        public string[] ProperName { get; private set; }

        public static StarCatalog Load(TextAsset asset)
        {
            using var reader = new BinaryReader(new MemoryStream(asset.bytes));
            if (reader.ReadInt32() != Magic) throw new InvalidDataException("Not a CountingStar star catalog");
            int version = reader.ReadInt32();
            if (version != FormatVersion) throw new InvalidDataException($"Star catalog version {version}, expected {FormatVersion}. Re-run the HYG import.");

            int count = reader.ReadInt32();
            var c = new StarCatalog
            {
                Count = count,
                Hip = new int[count],
                Direction = new Vector3[count],
                Magnitude = new float[count],
                ColorIndex = new float[count],
                ProperName = new string[count],
            };
            for (int i = 0; i < count; i++)
            {
                c.Hip[i] = reader.ReadInt32();
                float ra = reader.ReadSingle();
                float dec = reader.ReadSingle();
                c.Direction[i] = SkyOrientation.EquatorialToSky(ra, dec);
                c.Magnitude[i] = reader.ReadSingle();
                c.ColorIndex[i] = reader.ReadSingle();
                c.ProperName[i] = reader.ReadString();
            }
            return c;
        }

        /// <summary>Number of stars with magnitude ≤ <paramref name="limit"/> (binary search on the sorted array).</summary>
        public int CountBrighterThan(float limit)
        {
            int lo = 0, hi = Count;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Magnitude[mid] <= limit) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        public string DisplayName(int index) =>
            !string.IsNullOrEmpty(ProperName[index]) ? ProperName[index]
            : Hip[index] != 0 ? $"HIP {Hip[index]}" : $"#{index}";

        /// <summary>Approximate star colour from the B−V index (blue-white → white → yellow → orange-red).</summary>
        public static Color ColorFromBv(float bv)
        {
            float[] keys = { -0.4f, 0.0f, 0.4f, 0.8f, 1.2f, 1.6f, 2.0f };
            Color[] colors =
            {
                new(0.62f, 0.72f, 1.00f),
                new(0.80f, 0.86f, 1.00f),
                new(1.00f, 0.98f, 0.95f),
                new(1.00f, 0.92f, 0.78f),
                new(1.00f, 0.82f, 0.60f),
                new(1.00f, 0.70f, 0.45f),
                new(1.00f, 0.60f, 0.35f),
            };
            if (bv <= keys[0]) return colors[0];
            for (int i = 1; i < keys.Length; i++)
            {
                if (bv <= keys[i]) return Color.Lerp(colors[i - 1], colors[i], (bv - keys[i - 1]) / (keys[i] - keys[i - 1]));
            }
            return colors[colors.Length - 1];
        }
    }
}
