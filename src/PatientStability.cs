namespace SelectiveTending;

/// <summary>
/// What "stable" means for conditions set to be treated when stable, and which operations that holds back.
/// A condition set to be treated when stable is not tended while an operation on its part is queued (the
/// operation removes or replaces what would be tended), and its bleeding does not count against stability.
/// </summary>
public static class PatientStability
{
    private const float BleedingEpsilon = 0.001f;

    /// <summary>
    /// A patient is stable with no untended bleeding, no blood loss, no (non-chronic) illness and no
    /// temporary condition in a life-threatening stage: things that make an operation riskier or the patient less likely to survive it.
    /// </summary>
    public static bool IsStable(Pawn? pawn)
    {
        var set = pawn?.health?.hediffSet;
        if (set == null)
            return true;
        var bleedingIgnored = false;
        var bleeding = 0f;
        var bloodLoss = false;
        foreach (var hediff in set.hediffs)
        {
            // Conditions left untended on purpose are not waited for.
            if (SkipsTending(hediff))
            {
                bleedingIgnored |= hediff.BleedRate > BleedingEpsilon;
                continue;
            }
            bleeding += hediff.BleedRate;
            // Scars, chronic illnesses and the like are not going to change before the operation.
            if (hediff.IsPermanent() || hediff.def.chronic)
                continue;
            if (hediff.def == HediffDefOf.BloodLoss)
                bloodLoss = true;
            else if (hediff.def.makesSickThought || hediff.CurStage?.lifeThreatening == true)
                return false;
        }
        // Blood loss that comes from bleeding left untended on purpose is not waited for either.
        return bleeding <= BleedingEpsilon && (!bloodLoss || bleedingIgnored);
    }

    /// <summary>Whether tending skips the condition: it is ignored, or an operation on its part is queued and waits for a stable patient.</summary>
    public static bool SkipsTending(Hediff hediff) =>
        IgnoredHediffs.IsIgnored(hediff) || (IgnoredHediffs.IsStableOnly(hediff) && HasQueuedOperation(hediff));

    private static bool HasQueuedOperation(Hediff hediff)
    {
        if (hediff.Part == null || hediff.pawn?.BillStack?.Bills is not { } bills)
            return false;
        foreach (var bill in bills)
            if (bill is Bill_Medical { suspended: false, Part: { } part } && AreRelated(hediff.Part, part))
                return true;
        return false;
    }

    /// <summary>Body parts of the pawn's queued (not suspended) operations.</summary>
    public static IEnumerable<BodyPartRecord> QueuedOperationParts(Pawn pawn)
    {
        if (pawn.BillStack?.Bills is not { } bills)
            yield break;
        foreach (var bill in bills)
            if (bill is Bill_Medical { suspended: false, Part: { } part })
                yield return part;
    }

    /// <summary>Whether the player set the operation to wait for a stable patient.</summary>
    public static bool OperatesWhenStable(Bill_Medical bill) => bill.SelectiveTending?.OperateWhenStable == true;

    public static void SetOperateWhenStable(Bill_Medical bill, bool value)
    {
        if (!value && bill.SelectiveTending is null)
            return;
        (bill.SelectiveTending ??= new()).OperateWhenStable = value;
    }

    /// <summary>Whether the player can set the operation to wait for a stable patient: the patient is under their control.</summary>
    public static bool CanSetOperateWhenStable(Bill_Medical bill) =>
        IgnoredHediffs.IsUnderPlayerControl(bill.billStack?.billGiver as Pawn ?? (bill.billStack?.billGiver as Corpse)?.InnerPawn);

    /// <summary>Whether the operation has to wait: it is set to wait for a stable patient, or a condition on its body part is set to be treated when stable, and the patient is not stable.</summary>
    public static bool MustWait(Bill_Medical bill)
    {
        if ((bill.billStack?.billGiver as Pawn ?? (bill.billStack?.billGiver as Corpse)?.InnerPawn) is not { } pawn)
            return false;
        if (OperatesWhenStable(bill))
            return IgnoredHediffs.IsUnderPlayerControl(pawn) && !IsStable(pawn);
        var part = bill.Part;
        if (part == null)
            return false;
        var hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs == null || !hediffs.Any(hediff => hediff.Part != null && IgnoredHediffs.IsStableOnly(hediff) && AreRelated(hediff.Part, part)))
            return false;
        return !IsStable(pawn);
    }

    /// <summary>Whether one part is the other or inside it, e.g. a hand and the arm that is amputated.</summary>
    private static bool AreRelated(BodyPartRecord a, BodyPartRecord b) => IsSelfOrAncestor(a, b) || IsSelfOrAncestor(b, a);

    private static bool IsSelfOrAncestor(BodyPartRecord ancestor, BodyPartRecord part)
    {
        for (var current = part; current != null; current = current.parent)
            if (current == ancestor)
                return true;
        return false;
    }
}
