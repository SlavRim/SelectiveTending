namespace SelectiveTending;

/// <summary>The health tab menu to ignore conditions, treat them when stable, or undo that.</summary>
public static class ToggleMenu
{
    /// <summary>The menu options to ignore the hediffs or tend them again, one per UI group.</summary>
    /// <param name="diffs">Conditions to offer, grouped like the health tab groups them.</param>
    /// <param name="clickedPart">When set, conditions on other parts (e.g. organs inside it) get their part in the label.</param>
    /// <param name="submenuLabel">When set, several options are folded into one entry with this name that opens them as a submenu (for a click on a body part rather than on a condition).</param>
    public static List<FloatMenuOption> Options(IEnumerable<Hediff>? diffs, BodyPartRecord? clickedPart = null, string? submenuLabel = null)
    {
        var options = new List<FloatMenuOption>();
        if (diffs is null)
            return options;
        // Usually one group, but a caller may pass a whole body part.
        foreach (var group in diffs.GroupBy(hediff => hediff.UIGroupKey))
        {
            var hediffs = group.ToList();
            var label = hediffs[0].LabelCap;
            if (clickedPart != null && hediffs[0].Part is { } part && part != clickedPart)
                label += $" ({part.LabelCap})";

            var ignorable = hediffs.Where(IgnoredHediffs.CanToggle).ToList();
            var stoppable = hediffs.Where(IgnoredHediffs.CanSetStable).ToList();
            var allIgnored = ignorable.Count > 0 && ignorable.All(IgnoredHediffs.IsMarked);
            var allStable = stoppable.Count > 0 && stoppable.All(IgnoredHediffs.IsStableMarked);

            if (ignorable.Count > 0 && !allIgnored)
                options.Add(new FloatMenuOption(
                    Translations.SelectiveTending_DontTend.Translate(label),
                    () => ignorable.ForEach(hediff => IgnoredHediffs.SetMode(hediff, TendingMode.Ignore)),
                    Widgets.CheckboxOffTex,
                    Color.white));
            if (stoppable.Count > 0 && !allStable)
                options.Add(new FloatMenuOption(
                    Translations.SelectiveTending_TreatWhenStable.Translate(label),
                    () => stoppable.ForEach(hediff => IgnoredHediffs.SetMode(hediff, TendingMode.WhenStable)),
                    Widgets.CheckboxPartialTex,
                    Color.white));
            if (allIgnored)
                options.Add(new FloatMenuOption(
                    Translations.SelectiveTending_TendAgain.Translate(label),
                    () => ignorable.ForEach(hediff => IgnoredHediffs.SetMode(hediff, TendingMode.Normal)),
                    Widgets.CheckboxOnTex,
                    Color.white));
            if (allStable)
                options.Add(new FloatMenuOption(
                    Translations.SelectiveTending_TreatAnytime.Translate(label),
                    () => stoppable.ForEach(hediff => IgnoredHediffs.SetMode(hediff, TendingMode.Normal)),
                    Widgets.CheckboxOnTex,
                    Color.white));
        }
        if (submenuLabel != null && options.Count > 1)
        {
            var choices = options;
            options = [new FloatMenuOption(
                Translations.SelectiveTending_TendingMenu.Translate(submenuLabel),
                () => Find.WindowStack.Add(new FloatMenu(choices)))];
        }
        return options;
    }

    public static bool TryOpen(IEnumerable<Hediff> diffs)
    {
        var options = Options(diffs);
        if (options.Count == 0)
            return false;
        Find.WindowStack.Add(new FloatMenu(options));
        return true;
    }

    /// <summary>The menu option to make a queued operation wait for a stable patient, or to stop it waiting.</summary>
    public static List<FloatMenuOption> OperationOptions(Bill_Medical bill)
    {
        var label = bill.recipe.Worker.GetLabelWhenUsedOn(bill.GiverPawn, bill.Part).CapitalizeFirst();
        var wait = PatientStability.OperatesWhenStable(bill);
        return
        [
            wait
                ? new FloatMenuOption(
                    Translations.SelectiveTending_OperateAnytime.Translate(label),
                    () => PatientStability.SetOperateWhenStable(bill, false),
                    Widgets.CheckboxOnTex,
                    Color.white)
                : new FloatMenuOption(
                    Translations.SelectiveTending_OperateWhenStableOption.Translate(label),
                    () => PatientStability.SetOperateWhenStable(bill, true),
                    Widgets.CheckboxPartialTex,
                    Color.white)
        ];
    }

    /// <summary>The cross shown on ignored hediffs, for UIs that draw their own icons.</summary>
    public static void DrawIgnoredIcon(Rect rect)
    {
        GUI.color = Color.white;
        Widgets.DrawTextureFitted(rect, Widgets.CheckboxOffTex, 1f);
    }
}
