namespace SelectiveTending;

/// <summary>What the player chose for a condition. A condition has one mode at a time.</summary>
public enum TendingMode
{
    /// <summary>Doctors tend it as usual.</summary>
    Normal,

    /// <summary>Doctors skip it.</summary>
    Ignore,

    /// <summary>Operations on its body part wait for a stable patient, and it is not tended meanwhile.</summary>
    WhenStable,
}
