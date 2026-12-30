using System.Diagnostics.CodeAnalysis;

namespace SelectiveTending;

// The members are named after their keys, so that nameof gives the key.
[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class Translations
{
    public const string SelectiveTending_DontTend = nameof(SelectiveTending_DontTend);
    public const string SelectiveTending_TendingMenu = nameof(SelectiveTending_TendingMenu);
    public const string SelectiveTending_TendAgain = nameof(SelectiveTending_TendAgain);
    public const string SelectiveTending_TreatWhenStable = nameof(SelectiveTending_TreatWhenStable);
    public const string SelectiveTending_TreatAnytime = nameof(SelectiveTending_TreatAnytime);
    public const string SelectiveTending_OperateWhenStableOption = nameof(SelectiveTending_OperateWhenStableOption);
    public const string SelectiveTending_OperateAnytime = nameof(SelectiveTending_OperateAnytime);

    public static TaggedString SelectiveTending_OperateWhenStable => nameof(SelectiveTending_OperateWhenStable).Translate();
    public static TaggedString SelectiveTending_OperateWhenStableTip => nameof(SelectiveTending_OperateWhenStableTip).Translate();
    public static TaggedString SelectiveTending_Tooltip => nameof(SelectiveTending_Tooltip).Translate();
    public static TaggedString SelectiveTending_StableTooltip => nameof(SelectiveTending_StableTooltip).Translate();
}
