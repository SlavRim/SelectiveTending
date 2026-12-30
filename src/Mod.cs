global using HarmonyLib;
global using Mod = SelectiveTending.Mod;

namespace SelectiveTending;

public sealed class Mod : Verse.Mod
{
    public static Mod Instance { get; private set; }

    public Mod(ModContentPack content) : base(content)
    {
        Instance = this;
        HarmonyPatcher.Apply();
        Log.Message($"[{BuildMetadata.ModName}] {BuildMetadata.Summary}");
    }
}
