namespace SelectiveTending;

/// <summary>
/// Hediffs the player told doctors to skip. The flag is stored per hediff and saved with it
/// (see <see cref="HediffExposeDataPatch"/>), so it goes away together with the hediff. From 1.7 on it lives in
/// fields injected into <see cref="Hediff"/> (see <c>InjectedFields</c>), before that in a weak table.
/// </summary>
public static class IgnoredHediffs
{
    public static TendingMode GetMode(Hediff? hediff) => hediff?.SelectiveTending?.Mode ?? TendingMode.Normal;

    public static void SetMode(Hediff? hediff, TendingMode mode)
    {
        if (hediff is null)
            return;
        if (mode == TendingMode.Normal && hediff.SelectiveTending is null)
            return;
        (hediff.SelectiveTending ??= new()).Mode = mode;
    }

    /// <summary>Whether the player marked the hediff to be skipped, whoever owns the pawn now.</summary>
    public static bool IsMarked(Hediff? hediff) => GetMode(hediff) == TendingMode.Ignore;

    /// <summary>Whether the player asked to operate on the hediff's body part only once the patient is stable.</summary>
    public static bool IsStableMarked(Hediff? hediff) => GetMode(hediff) == TendingMode.WhenStable;

    /// <summary>Whether operations on the hediff's part wait for a stable patient right now.</summary>
    public static bool IsStableOnly(Hediff hediff) => IsStableMarked(hediff) && IsUnderPlayerControl(hediff.pawn);

    /// <summary>
    /// Whether tending skips the hediff right now: it is marked and its pawn is under the player's
    /// control. Pawns of other factions (raiders, released prisoners) tend everything as usual.
    /// </summary>
    public static bool IsIgnored(Hediff hediff) => IsMarked(hediff) && IsUnderPlayerControl(hediff.pawn);

    /// <summary>Colonists, slaves, the player's mechs, and prisoners or guests the colony hosts.</summary>
    public static bool IsUnderPlayerControl(Pawn? pawn) =>
        pawn is not null && (pawn.Faction is { IsPlayer: true } || pawn.HostFaction is { IsPlayer: true });

    /// <summary>Whether the player can mark the hediff: one that tending could treat, or one already marked.</summary>
    public static bool CanToggle(Hediff? hediff) =>
        hediff is not null && 
        IsUnderPlayerControl(hediff.pawn) &&
        (IsMarked(hediff) || (hediff.def.tendable && !hediff.IsPermanent()));

    /// <summary>
    /// Whether the player can ask for operations on the hediff's body part to wait for a stable patient: one on a
    /// body part that tending could treat (not psylink, scars and the like), or one already marked.
    /// </summary>
    public static bool CanSetStable(Hediff? hediff) =>
        hediff is not null &&
        IsUnderPlayerControl(hediff.pawn) &&
        (IsStableMarked(hediff) || (hediff.Part is not null && hediff.def.tendable && !hediff.IsPermanent()));
}
