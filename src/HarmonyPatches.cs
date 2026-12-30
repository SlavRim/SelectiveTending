using JetBrains.Annotations;

namespace SelectiveTending;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Hediff), nameof(Hediff.ExposeData))]
public static class HediffExposeDataPatch
{
    private const string ModeSaveKey = "SelectiveTending_mode";

    // Saves from before the modes stored whether the condition was ignored.
    private const string LegacyIgnoredSaveKey = "SelectiveTending_ignoreTending";

    public static void Postfix(Hediff __instance)
    {
        var mode = IgnoredHediffs.GetMode(__instance);
        Scribe_Values.Look(ref mode, ModeSaveKey);
        if (Scribe.mode != LoadSaveMode.LoadingVars)
            return;
        if (mode == TendingMode.Normal)
        {
            var legacyIgnored = false;
            Scribe_Values.Look(ref legacyIgnored, LegacyIgnoredSaveKey, false);
            if (legacyIgnored)
                mode = TendingMode.Ignore;
        }
        IgnoredHediffs.SetMode(__instance, mode);
    }
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Bill_Medical), nameof(Bill_Medical.ExposeData))]
public static class BillMedicalExposeDataPatch
{
    private const string OperateWhenStableSaveKey = "SelectiveTending_operateWhenStable";

    public static void Postfix(Bill_Medical __instance)
    {
        var value = PatientStability.OperatesWhenStable(__instance);
        Scribe_Values.Look(ref value, OperateWhenStableSaveKey);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            PatientStability.SetOperateWhenStable(__instance, value);
    }
}

/// <summary>Adds the "operate when stable" checkbox to operations in the bills tab.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Bill), nameof(Bill.DoConfigInterface))]
public static class BillConfigInterfacePatch
{
    private const float CheckboxSize = 24f;

    public static void Postfix(Bill __instance, Rect rect)
    {
        if (__instance is not Bill_Medical bill || !PatientStability.CanSetOperateWhenStable(bill))
            return;
        var label = Translations.SelectiveTending_OperateWhenStable;
        // The lower half of the row, left of the info card button.
        var line = new Rect(28f, rect.yMin + 29f, rect.width - 28f - 40f, CheckboxSize);
        line.width = Mathf.Min(line.width, Text.CalcSize(label).x + CheckboxSize + 10f);
        var value = PatientStability.OperatesWhenStable(bill);
        var previous = value;
        Widgets.CheckboxLabeled(line, label, ref value, placeCheckboxNearText: true);
        TooltipHandler.TipRegion(line, Translations.SelectiveTending_OperateWhenStableTip);
        if (value != previous)
            PatientStability.SetOperateWhenStable(bill, value);
    }
}

/// <summary>Operations on a part with a condition set to be treated when stable wait until the patient is stable.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(Bill_Medical), nameof(Bill_Medical.ShouldDoNow))]
public static class BillMedicalShouldDoNowPatch
{
    public static void Postfix(Bill_Medical __instance, ref bool __result)
    {
        if (__result && PatientStability.MustWait(__instance))
            __result = false;
    }
}

/// <summary>Right-clicking a hediff in the health tab opens the menu to ignore it or tend it again.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
[HarmonyPatch(typeof(HealthCardUtility), nameof(HealthCardUtility.EntryClicked))]
public static class HealthCardEntryClickedPatch
{
    public static bool Prefix(IEnumerable<Hediff> diffs)
    {
        if (Event.current.button != 1)
            return true;
        return !ToggleMenu.TryOpen(diffs);
    }
}
