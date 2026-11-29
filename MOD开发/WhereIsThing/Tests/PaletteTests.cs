using System;
using System.Collections.Generic;
using System.Linq;
using WhereIsThing;

internal static class PaletteTests
{
    internal static void Run(Action<string, bool> check, List<ThingTargetDefinition> catalog)
    {
        var palette = new LabelPalette();
        int food = LabelPalette.Category("Food");
        check("default colors are white", Enumerable.Range(0, 20).All(index => palette.CategoryColor(index) == 0xFFFFFF));
        check("expanded quick palette contains more than 24 distinct colors", LabelPalette.Swatches.Length > 24 && LabelPalette.Swatches.Distinct().Count() == LabelPalette.Swatches.Length);
        var skyDirection = new UnityEngine.Vector3(0.2f, 0.3f, 1f);
        var skyViewport = SkyDirectionProjection.Project(skyDirection, 60f, 16f / 9f);
        check("sky projection is based on direction angles only", skyViewport.y > 0.5f && skyViewport.x > 0.5f);
        var commonSunPosition = new UnityEngine.Vector3(960f, 540f, 0f);
        bool tagsSeparated = SkyLabelLayout.TryComputeOffsets(commonSunPosition, commonSunPosition, 150f,
            out var sunOffset, out var moonOffset);
        float separatedX = moonOffset.x - sunOffset.x;
        float separatedY = moonOffset.y - sunOffset.y;
        check("overlapping celestial tags receive equal and opposite screen offsets", tagsSeparated &&
            Math.Abs((float)Math.Sqrt(separatedX * separatedX + separatedY * separatedY) - 150f) < 0.001f &&
            Math.Abs(sunOffset.x + moonOffset.x) < 0.001f && Math.Abs(sunOffset.y + moonOffset.y) < 0.001f);
        bool spacedTagsMoved = SkyLabelLayout.TryComputeOffsets(commonSunPosition,
            new UnityEngine.Vector3(1200f, 540f, 0f), 150f, out _, out _);
        check("well-separated celestial tags keep their projected positions", !spacedTagsMoved);

        palette.Set(true, 0, food, 0x008800);
        palette.Set(false, 123, food, 0x9900FF);
        check("item color overrides its category", palette.Resolve(123, food) == 0x9900FF && palette.Resolve(124, food) == 0x008800);
        var restarted = new LabelPalette();
        restarted.Load(palette.Save());
        check("category and item colors survive restart", palette.Save() == restarted.Save());
        palette.Set(false, 123, food, null);
        check("item inheritance follows the category", palette.Resolve(123, food) == 0x008800);
        palette.Set(true, 0, food, null);
        check("reset category returns to white without clearing item override", palette.CategoryColor(food) == 0xFFFFFF);

        var legacy = new LabelPalette();
        legacy.Load("1|20=A8DB71,21=58E1BC|123=9900FF|ABCDEF");
        check("legacy palette migrates selected scheme and item overrides", legacy.CategoryColor(0) == 0xA8DB71 && legacy.CategoryColor(1) == 0x58E1BC && legacy.Resolve(123, food) == 0x9900FF);

        for (int color = 0; color < 9; color++) palette.Set(false, 123, food, color);
        palette.Set(false, 123, food, 6);
        check("recent colors deduplicate and cap at six", palette.Recent.Count == 6 && palette.Recent[0] == 6 && palette.Recent.Distinct().Count() == 6);
        check("six-digit hex only", LabelPalette.TryRgb("#b0Cdef", out int rgb) && rgb == 0xb0cdef && !LabelPalette.TryRgb("1122XX", out _) && !LabelPalette.TryRgb("FFFF", out _));
        restarted.Load("bad");
        check("malformed local data falls back to white", restarted.Resolve(123, food) == 0xffffff);

        var draft = new PaletteEdit();
        string before = palette.Save();
        draft.Begin(palette, food, new[] { 123 });
        draft.Choose(0xABCDEF);
        draft.UseInherited(palette);
        draft.Begin(palette, food, new[] { 123 });
        check("discarded previews do not mutate preferences", palette.Save() == before);
        draft.Choose(0xABCDEF);
        draft.Apply(palette);
        check("apply commits the item override", palette.Resolve(123, food) == 0xABCDEF && palette.Recent[0] == 0xABCDEF);
        draft.UseInherited(palette);
        draft.Apply(palette);
        check("follow category clears the item override", palette.Resolve(123, food) == palette.CategoryColor(food));

        var builtIns = new[] { ThingPresetFactory.CreateAchievementPreset(), ThingPresetFactory.CreateSurvivalPreset(),
            ThingPresetFactory.CreateAscentEightPreset(), ThingPresetFactory.CreatePlayerPlacedPreset() };
        check("built-in presets leave both celestial targets unselected", builtIns.All(def => !def.SelectedSceneTargetTypes.Contains(ThingSceneTargetType.Sun) && !def.SelectedSceneTargetTypes.Contains(ThingSceneTargetType.Moon)));
        foreach (var sky in new[] { ThingSceneTargetType.Sun, ThingSceneTargetType.Moon })
        {
            var def = catalog.Single(target => target.IsSceneTarget && target.SceneTargetType == sky);
            check("optional navigation target " + sky, def.Category == "Navigation" && def.GetDisplayName(ThingNameLanguage.English) == sky.ToString());
        }
    }
}
