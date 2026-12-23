global using HarmonyLib;
global using Mod = SelectiveTending.Mod;

namespace SelectiveTending;

public sealed class Mod : Verse.Mod
{
    public const string HarmonyId = "Sl4vP0weR.SelectiveTending";

    public static Mod Instance { get; private set; }

    public Mod(ModContentPack content) : base(content)
    {
        Instance = this;
        var harmony = new Harmony(HarmonyId);
        HarmonyPatches.Apply(harmony);
        Compatibility.NiceHealthTab.Apply(harmony);
        Log.Message($"[{BuildMetadata.ModName}] {BuildMetadata.Summary}");
    }
}
