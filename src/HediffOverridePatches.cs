namespace SelectiveTending;

/// <summary>
/// Postfixes applied by <see cref="HarmonyPatcher"/> to <see cref="Hediff.TendableNow"/>,
/// <see cref="Hediff.StateIcon"/> and <see cref="Hediff.GetTooltip"/> and all their overrides.
/// </summary>
public static class HediffOverridePatches
{
    public static void TendableNowPostfix(Hediff __instance, ref bool __result)
    {
        if (__result && PatientStability.SkipsTending(__instance))
            __result = false;
    }

    public static void StateIconPostfix(Hediff __instance, ref TextureAndColor __result)
    {
        if (IgnoredHediffs.IsIgnored(__instance))
            __result = new TextureAndColor(Widgets.CheckboxOffTex, Color.white);
    }

    public static void GetTooltipPostfix(Hediff __instance, ref string __result)
    {
        TaggedString note;
        if (IgnoredHediffs.IsIgnored(__instance))
            note = Translations.SelectiveTending_Tooltip;
        else if (IgnoredHediffs.IsStableOnly(__instance))
            note = Translations.SelectiveTending_StableTooltip;
        else
            return;
        // An override that calls base gets the note from both postfixes.
        if (__result == null || !__result.EndsWith(note))
            __result = __result.NullOrEmpty() ? note : $"{__result}\n\n{note}";
    }
}
