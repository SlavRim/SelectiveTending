namespace SelectiveTending;

public static class HarmonyPatcher
{
    public static readonly Harmony Harmony = new(BuildMetadata.PackageId);

    public static void Apply()
    {
        Harmony.PatchAll(typeof(HarmonyPatcher).Assembly);

        // Hediff.TendableNow, StateIcon and GetTooltip are virtual: every override, including those in
        // other mods, is patched as well, which attributes cannot express.
        PatchOverrides(type => AccessTools.DeclaredMethod(type, nameof(Hediff.TendableNow), [typeof(bool)]),
            nameof(HediffOverridePatches.TendableNowPostfix));
        PatchOverrides(type => AccessTools.DeclaredPropertyGetter(type, nameof(Hediff.StateIcon)),
            nameof(HediffOverridePatches.StateIconPostfix));
        PatchOverrides(type => AccessTools.DeclaredMethod(type, nameof(Hediff.GetTooltip), [typeof(Pawn), typeof(bool)]),
            nameof(HediffOverridePatches.GetTooltipPostfix));

        try
        {
            Compatibility.NiceHealthTab.Apply(Harmony);
        }
        catch (Exception e)
        {
            Log.Error($"[{BuildMetadata.ModName}] Nice Health Tab compatibility failed: {e}");
        }
    }

    private static void PatchOverrides(Func<Type, MethodInfo?> find, string postfix)
    {
        var patch = new HarmonyMethod(typeof(HediffOverridePatches), postfix);
        foreach (var type in typeof(Hediff).AllSubclasses().Prepend(typeof(Hediff)))
        {
            if (type.ContainsGenericParameters)
                continue;
            var method = find(type);
            if (method == null || method.IsAbstract)
                continue;
            try
            {
                Harmony.Patch(method, postfix: patch);
            }
            catch (Exception e)
            {
                Log.Warning($"[{BuildMetadata.ModName}] Could not patch {type.FullDescription()}.{method.Name}: {e.Message}");
            }
        }
    }
}
