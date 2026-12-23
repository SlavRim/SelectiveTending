namespace SelectiveTending;

/// <summary>
/// Hediffs the player told doctors to skip. The flag is stored per hediff and saved with it
/// (see <see cref="HarmonyPatches"/>), so it goes away together with the hediff.
/// </summary>
public static class IgnoredHediffs
{
    private static readonly ConditionalWeakTable<Hediff, object> Flags = new();
    private static readonly object Flag = new();

    /// <summary>Whether the player marked the hediff, whoever owns the pawn now.</summary>
    public static bool IsMarked(Hediff hediff) => hediff != null && Flags.TryGetValue(hediff, out _);

    public static void SetMarked(Hediff hediff, bool marked)
    {
        if (hediff == null)
            return;
        Flags.Remove(hediff);
        if (marked)
            Flags.Add(hediff, Flag);
    }

    /// <summary>
    /// Whether tending skips the hediff right now: it is marked and its pawn is under the player's
    /// control. Pawns of other factions (raiders, released prisoners) tend everything as usual.
    /// </summary>
    public static bool IsIgnored(Hediff hediff) => IsMarked(hediff) && IsUnderPlayerControl(hediff.pawn);

    /// <summary>Colonists, slaves, the player's mechs, and prisoners or guests the colony hosts.</summary>
    public static bool IsUnderPlayerControl(Pawn pawn) =>
        pawn != null && (pawn.Faction is { IsPlayer: true } || pawn.HostFaction is { IsPlayer: true });

    /// <summary>Whether the player can mark the hediff: one that tending could treat, or one already marked.</summary>
    public static bool CanToggle(Hediff hediff) =>
        hediff != null
        && IsUnderPlayerControl(hediff.pawn)
        && (IsMarked(hediff) || (hediff.def.tendable && !hediff.IsPermanent()));
}
