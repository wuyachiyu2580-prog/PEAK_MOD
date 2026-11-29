using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WhereIsThing
{
    internal sealed class PaletteEdit
    {
        internal int Color { get; private set; }
        private int category;
        private int[] targets;
        private bool inherit;

        internal void Begin(LabelPalette palette, int categoryIndex, int[] targetIds)
        {
            category = categoryIndex;
            targets = targetIds;
            Choose(targets == null ? palette.CategoryColor(category) : palette.Resolve(targets[0], category));
        }

        internal void Choose(int color)
        {
            Color = color;
            inherit = false;
        }

        internal void UseInherited(LabelPalette palette)
        {
            Color = palette.Inherited(targets == null, category);
            inherit = true;
        }

        internal void Apply(LabelPalette palette)
        {
            int? color = inherit ? (int?)null : Color;
            if (targets == null) palette.Set(true, 0, category, color);
            else foreach (int id in targets) palette.Set(false, id, category, color);
        }
    }

    internal sealed class LabelPalette
    {
        internal static readonly string[] Categories = { "Food", "Medicine", "Climbing Gear", "Mobility", "Survival Tools", "Containers", "Luggage", "Lighting", "Navigation", "Special", "Mystical", "Weapons and Explosives", "Creatures", "Hostile Creatures", "Natural Hazards", "Mechanical Traps", "Landmarks", "Player Placed", "Toys and Sports", "Misc" };
        internal static readonly int[] Swatches = CreateSwatches();
        private static readonly int[][] LegacySchemes =
        {
            Enumerable.Repeat(0xFFFFFF, Categories.Length).ToArray(),
            Colors("A8DB71 58E1BC 69B8FF 7CE0F2 D5B982 CDA27F E9BE68 FFF29A 61D2DA FFD05A C391FF F58B69 AACE8F FF8178 FFAB56 EFA0D1 EEE5C9 81A5F4 F3A8BA C8CED2"),
            Colors("B9C990 91C7B1 93B4CF A1C5CC C1AC88 BDA18F CBB483 E6D8A6 8EBABE DEC17E B8A3CE D39B83 A4B99A DF998B DAAF80 C49BAC D9CFB8 99A9C1 D0ACB2 C3BFB3"),
            Colors("C8D2C2 54EAC3 75BDFF BCD4DE D4CEBE CEC3B3 E3C78B DAD6BC BAD0D2 FFD35F D2A4FF CFAF9F BDCCBC FF828B FFAA45 EF9FFF F4EACD B5C3D6 D2C3C8 C6C8C8"),
            Colors("B7EB62 48EAC1 72ACFF 63E2FF E7B77B CD9978 FFC24E FFF18B 51D0C8 FFD43A B990FF FF9A62 83D99C FF859C FFAC3E E68CFA FFF2D2 8299EE FFA7CE CED8DA"),
            Colors("B7C980 8CC6A8 9DBBCD 9DCDC6 C4AB83 C49D7F D1B478 E8D59C 90B7BA DBBE72 BB9BCB D79B78 A7B88A DC927F DCAD71 BE9EA8 DED0AE 98A6BF D0ABB0 C4BFB3"),
            Colors("A6DDB4 60F0BD 8BBEFF B6D7FF B9C8BD C5B9CB D5CE91 E8F3D2 91D6DF F2E68E DE9FEA EDB5CA A8D3C8 68F4F1 D5ACFF 69ADFF E5EBF4 A9ACE1 D8BAD7 BEC8CE"),
            Colors("ADB9A1 8ED9BF 99B0C7 AAC1CB BFB6A3 B6A99C F8AB62 D3C7A4 83C5DF FFDB48 DA9BFF C8A69B ACBBAE EC939F DFAD82 BCA6D9 FFF2CE 99A8BE C5B3BB BDBDB6"),
            Colors("92C9D7 68E4DB 71AFFF 9BD3FF A9BDC9 ADBAC8 D2E1E8 E6F4EF 7BC8EB EEE8AE BBADEC E7AE75 ADCDCA FF995F F7CF65 FFC0A5 EAEDF0 9AAEDC BFC2DD C3C9CC")
        };
        internal readonly List<int> Recent = new List<int>(6);
        private readonly Dictionary<int, int> items = new Dictionary<int, int>();
        private readonly Dictionary<int, int> categories = new Dictionary<int, int>();

        internal static int Category(string name)
        {
            int index = Array.IndexOf(Categories, name);
            return index < 0 ? Categories.Length - 1 : index;
        }

        private static int[] Colors(string values) => values.Split(' ').Select(value => Convert.ToInt32(value, 16)).ToArray();

        internal int Resolve(int target, int category) => items.TryGetValue(target, out int color) ? color : CategoryColor(category);
        internal int CategoryColor(int category) => categories.TryGetValue(category, out int value) ? value : 0xFFFFFF;
        internal int Inherited(bool categoryEdit, int category) => categoryEdit ? 0xFFFFFF : CategoryColor(category);

        internal void Set(bool categoryEdit, int target, int category, int? color)
        {
            var map = categoryEdit ? categories : items;
            int key = categoryEdit ? category : target;
            if (!color.HasValue)
            {
                map.Remove(key);
                return;
            }

            map[key] = color.Value & 0xFFFFFF;
            Recent.Remove(color.Value & 0xFFFFFF);
            Recent.Insert(0, color.Value & 0xFFFFFF);
            if (Recent.Count > 6) Recent.RemoveAt(6);
        }

        internal static bool TryRgb(string text, out int color)
        {
            color = 0;
            if (text != null && text.StartsWith("#", StringComparison.Ordinal)) text = text.Substring(1);
            return text != null && text.Length == 6 && int.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out color);
        }

        private static string Pack(Dictionary<int, int> map) => string.Join(",", map.OrderBy(entry => entry.Key).Select(entry => entry.Key.ToString(CultureInfo.InvariantCulture) + "=" + entry.Value.ToString("X6", CultureInfo.InvariantCulture)));
        internal string Save() => string.Join("|", new[] { "v2", Pack(categories), Pack(items), string.Join(",", Recent.Select(color => color.ToString("X6", CultureInfo.InvariantCulture))) });

        internal void Load(string text)
        {
            items.Clear();
            categories.Clear();
            Recent.Clear();
            string[] parts = (text ?? string.Empty).Split('|');
            if (parts.Length == 4 && parts[0] == "v2")
            {
                LoadMap(parts[1], categories, Categories.Length);
                LoadMap(parts[2], items, int.MaxValue);
                LoadRecent(parts[3]);
                return;
            }

            // Flatten the selected legacy scheme into per-category colors.
            if (parts.Length == 4 && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int scheme))
            {
                int selected = Math.Max(0, Math.Min(LegacySchemes.Length - 1, scheme));
                for (int category = 0; category < Categories.Length; category++) categories[category] = LegacySchemes[selected][category];
                var legacyOverrides = new Dictionary<int, int>();
                LoadMap(parts[1], legacyOverrides, int.MaxValue);
                int offset = selected * Categories.Length;
                foreach (var entry in legacyOverrides)
                {
                    if (entry.Key >= offset && entry.Key < offset + Categories.Length)
                        categories[entry.Key - offset] = entry.Value;
                }
                LoadMap(parts[2], items, int.MaxValue);
                LoadRecent(parts[3]);
            }
        }

        private static void LoadMap(string text, Dictionary<int, int> map, int keyLimit)
        {
            foreach (string entry in (text ?? string.Empty).Split(','))
            {
                string[] pair = entry.Split('=');
                if (pair.Length == 2 && int.TryParse(pair[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int key) &&
                    key >= 0 && key < keyLimit && TryRgb(pair[1], out int color)) map[key] = color;
            }
        }

        private void LoadRecent(string text)
        {
            foreach (string token in (text ?? string.Empty).Split(','))
                if (Recent.Count < 6 && TryRgb(token, out int color) && !Recent.Contains(color)) Recent.Add(color);
        }

        private static int[] CreateSwatches()
        {
            var result = new List<int>(72);
            float[] values = { 1f, .88f, .76f, .64f, .52f };
            for (int hueIndex = 0; hueIndex < 12; hueIndex++)
            {
                float hue = hueIndex / 12f;
                foreach (float value in values) result.Add(HsvToRgb(hue, .72f, value));
            }
            result.AddRange(new[] { 0xFFFFFF, 0xF2F2F2, 0xD9D9D9, 0xBFBFBF, 0xA6A6A6, 0x8C8C8C, 0x737373, 0x595959, 0x404040, 0x262626, 0xF3EAD3, 0xAFA58E });
            return result.ToArray();
        }

        private static int HsvToRgb(float hue, float saturation, float value)
        {
            float scaled = hue * 6f;
            int sector = (int)Math.Floor(scaled);
            float fraction = scaled - sector;
            float low = value * (1f - saturation);
            float falling = value * (1f - fraction * saturation);
            float rising = value * (1f - (1f - fraction) * saturation);
            float red, green, blue;
            switch (sector % 6)
            {
                case 0: red = value; green = rising; blue = low; break;
                case 1: red = falling; green = value; blue = low; break;
                case 2: red = low; green = value; blue = rising; break;
                case 3: red = low; green = falling; blue = value; break;
                case 4: red = rising; green = low; blue = value; break;
                default: red = value; green = low; blue = falling; break;
            }
            return ((int)(red * 255f) << 16) | ((int)(green * 255f) << 8) | (int)(blue * 255f);
        }
    }
}
