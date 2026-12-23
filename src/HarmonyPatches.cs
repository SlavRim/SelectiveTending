namespace SelectiveTending;

/// <summary>
/// The patches are applied by hand rather than with attributes: <see cref="Hediff.TendableNow"/>,
/// <see cref="Hediff.StateIcon"/> and <see cref="Hediff.GetTooltip"/> are virtual, so every
/// override, including those in other mods, is patched as well.
/// </summary>
public static class HarmonyPatches
{
    private const string SaveKey = "SelectiveTending_ignoreTending";

    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.DeclaredMethod(typeof(Hediff), nameof(Hediff.ExposeData)),
            postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(ExposeDataPostfix)));

        harmony.Patch(
            AccessTools.DeclaredMethod(typeof(HealthCardUtility), nameof(HealthCardUtility.EntryClicked)),
            prefix: new HarmonyMethod(typeof(HarmonyPatches), nameof(EntryClickedPrefix)));

        PatchOverrides(harmony, type => AccessTools.DeclaredMethod(type, nameof(Hediff.TendableNow), [typeof(bool)]),
            nameof(TendableNowPostfix));
        PatchOverrides(harmony, type => AccessTools.DeclaredPropertyGetter(type, nameof(Hediff.StateIcon)),
            nameof(StateIconPostfix));
        PatchOverrides(harmony, type => AccessTools.DeclaredMethod(type, nameof(Hediff.GetTooltip), [typeof(Pawn), typeof(bool)]),
            nameof(GetTooltipPostfix));
    }

    private static void PatchOverrides(Harmony harmony, Func<Type, MethodInfo> find, string postfix)
    {
        var patch = new HarmonyMethod(typeof(HarmonyPatches), postfix);
        foreach (var type in typeof(Hediff).AllSubclasses().Prepend(typeof(Hediff)))
        {
            if (type.ContainsGenericParameters)
                continue;
            var method = find(type);
            if (method == null || method.IsAbstract)
                continue;
            try
            {
                harmony.Patch(method, postfix: patch);
            }
            catch (Exception e)
            {
                Log.Warning($"[{BuildMetadata.ModName}] Could not patch {type.FullDescription()}.{method.Name}: {e.Message}");
            }
        }
    }

    private static void ExposeDataPostfix(Hediff __instance)
    {
        var marked = IgnoredHediffs.IsMarked(__instance);
        Scribe_Values.Look(ref marked, SaveKey, false);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            IgnoredHediffs.SetMarked(__instance, marked);
    }

    private static void TendableNowPostfix(Hediff __instance, ref bool __result)
    {
        if (__result && IgnoredHediffs.IsIgnored(__instance))
            __result = false;
    }

    private static void StateIconPostfix(Hediff __instance, ref TextureAndColor __result)
    {
        if (IgnoredHediffs.IsIgnored(__instance))
            __result = new TextureAndColor(Widgets.CheckboxOffTex, Color.white);
    }

    private static void GetTooltipPostfix(Hediff __instance, ref string __result)
    {
        if (!IgnoredHediffs.IsIgnored(__instance))
            return;
        var note = (string)"SelectiveTending_Tooltip".Translate();
        // An override that calls base gets the note from both postfixes.
        if (__result == null || !__result.EndsWith(note))
            __result = __result.NullOrEmpty() ? note : $"{__result}\n\n{note}";
    }

    /// <summary>Right-clicking a hediff in the health tab opens the menu to ignore it or tend it again.</summary>
    private static bool EntryClickedPrefix(IEnumerable<Hediff> diffs)
    {
        if (Event.current.button != 1)
            return true;
        return !TryOpenToggleMenu(diffs);
    }

    /// <summary>The menu options to ignore the hediffs or tend them again, one per UI group.</summary>
    /// <param name="diffs">Conditions to offer, grouped like the health tab groups them.</param>
    /// <param name="clickedPart">When set, conditions on other parts (e.g. organs inside it) get their part in the label.</param>
    public static List<FloatMenuOption> ToggleOptions(IEnumerable<Hediff> diffs, BodyPartRecord clickedPart = null)
    {
        var options = new List<FloatMenuOption>();
        if (diffs == null)
            return options;
        // Usually one group, but a caller may pass a whole body part.
        foreach (var group in diffs.Where(IgnoredHediffs.CanToggle).GroupBy(hediff => hediff.UIGroupKey))
        {
            var hediffs = group.ToList();
            var ignore = !hediffs.All(IgnoredHediffs.IsMarked);
            string label = hediffs[0].LabelCap;
            if (clickedPart != null && hediffs[0].Part is { } part && part != clickedPart)
                label += $" ({part.LabelCap})";
            options.Add(new FloatMenuOption(
                (ignore ? "SelectiveTending_DontTend" : "SelectiveTending_TendAgain").Translate(label),
                () => hediffs.ForEach(hediff => IgnoredHediffs.SetMarked(hediff, ignore)),
                ignore ? Widgets.CheckboxOffTex : Widgets.CheckboxOnTex,
                Color.white));
        }
        return options;
    }

    public static bool TryOpenToggleMenu(IEnumerable<Hediff> diffs)
    {
        var options = ToggleOptions(diffs);
        if (options.Count == 0)
            return false;
        Find.WindowStack.Add(new FloatMenu(options));
        return true;
    }

    /// <summary>The cross shown on ignored hediffs, for UIs that draw their own icons.</summary>
    public static void DrawIgnoredIcon(Rect rect)
    {
        GUI.color = Color.white;
        Widgets.DrawTextureFitted(rect, Widgets.CheckboxOffTex, 1f);
    }
}
