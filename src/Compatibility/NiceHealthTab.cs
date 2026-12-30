namespace SelectiveTending.Compatibility;

/// <summary>
/// Nice Health Tab (Andromeda) replaces the health tab with its own widgets. They already read
/// <see cref="Hediff.TendableNow"/> and <see cref="Hediff.GetTooltip"/>, so tending and tooltips
/// work as is, but they draw their own icons instead of <see cref="Hediff.StateIcon"/> and only
/// open surgery menus on right-click. This adds the cross and the toggle to its rows, and the
/// "operate when stable" checkbox to its operation rows.
/// Everything is found by name, so the mod is not needed to build or run, and a part of it that
/// is renamed in an update is skipped rather than failing.
/// </summary>
public static class NiceHealthTab
{
    private const string Ns = "NiceHealthTab.";
    private const float IconSize = 16f;

    public static void Apply(Harmony harmony)
    {
        var dollDrawer = AccessTools.TypeByName(Ns + "DollDrawer");
        if (dollDrawer == null)
            return;

        var patched = 0;
        // New view (1.6+): hediff rows are widgets that know their hediffs.
        patched += PatchRow(harmony, Ns + "BodyPartTableWidget+TraumaRow", shiftLabel: true);
        patched += PatchRow(harmony, Ns + "HediffListWidget+TraumaRow", shiftLabel: true);
        patched += PatchRow(harmony, Ns + "BodyPartTableWidget+StatusRow", shiftLabel: false);

        // Legacy view: rows are drawn by static methods that only get the label.
        patched += Patch(harmony, AccessTools.DeclaredMethod(dollDrawer, "ListAllHediffs"),
            prefix: nameof(ListAllHediffsPrefix), finalizer: nameof(ListAllHediffsFinalizer));
        patched += Patch(harmony, AccessTools.DeclaredMethod(dollDrawer, "CalcBloodLoss",
                [typeof(IGrouping<int, Hediff>), typeof(TextureAndColor).MakeByRefType(), typeof(float).MakeByRefType()]),
            postfix: nameof(CalcBloodLossPostfix));
        patched += Patch(harmony, AccessTools.DeclaredMethod(dollDrawer, "DrawAffectHediffGroupedRow"),
            postfix: nameof(LegacyGroupedRowPostfix));
        patched += Patch(harmony, AccessTools.DeclaredMethod(dollDrawer, "DrawAffectWholeBodyRowIcon"),
            prefix: nameof(LegacyWholeBodyRowPrefix), postfix: nameof(LegacyWholeBodyRowPostfix));
        patched += Patch(harmony, AccessTools.DeclaredMethod(dollDrawer, "DrawAffectWholeBodyRowIconDisease"),
            prefix: nameof(LegacyWholeBodyRowPrefix), postfix: nameof(LegacyWholeBodyRowPostfix));
        // Doll and body part menus: the legacy doll, the new doll and the new view's part headers.
        patched += Patch(harmony, AccessTools.DeclaredMethod(dollDrawer, "MakeMedOperationsFloatMenuForPart"),
            prefix: nameof(PartMenuPrefix), finalizer: nameof(PartMenuFinalizer));
        if (AccessTools.TypeByName(Ns + "DollOperations") is { } dollOperations)
            patched += Patch(harmony, AccessTools.DeclaredMethod(dollOperations, "OpenFloatMenuForPart"),
                prefix: nameof(PartMenuPrefix), finalizer: nameof(PartMenuFinalizer));
        patched += Patch(harmony, AccessTools.DeclaredConstructor(typeof(FloatMenu), [typeof(List<FloatMenuOption>)]),
            prefix: nameof(FloatMenuPrefix));

        // Operations tab: its rows are widgets instead of vanilla bill rows.
        patched += PatchTaskRow(harmony);

        Log.Message($"[{BuildMetadata.ModName}] Nice Health Tab compatibility: {patched} patches.");
    }

    private static int Patch(Harmony harmony, MethodBase method, string prefix = null, string postfix = null, string finalizer = null)
    {
        if (method == null)
            return 0;
        HarmonyMethod Get(string? name) => name == null ? null : new HarmonyMethod(typeof(NiceHealthTab), name);
        try
        {
            harmony.Patch(method, Get(prefix), Get(postfix), finalizer: Get(finalizer));
            return 1;
        }
        catch (Exception e)
        {
            Log.Warning($"[{BuildMetadata.ModName}] Nice Health Tab: could not patch {method.FullDescription()}: {e.Message}");
            return 0;
        }
    }

    #region New view

    private sealed class RowAccess
    {
        public Func<object, List<Hediff>> Hediffs;
        public AccessTools.FieldRef<object, Rect> Geometry;
        public AccessTools.FieldRef<object, float> MarginLeft;
        public bool ShiftLabel;
    }

    private static readonly Dictionary<Type, RowAccess> Rows = new();

    private static int PatchRow(Harmony harmony, string typeName, bool shiftLabel)
    {
        var type = AccessTools.TypeByName(typeName);
        if (type == null)
            return 0;
        var access = new RowAccess { ShiftLabel = shiftLabel };
        try
        {
            access.Geometry = AccessTools.FieldRefAccess<Rect>(type, "Geometry");
            access.MarginLeft = AccessTools.FieldRefAccess<float>(type, "MarginLeft");
            if (AccessTools.Field(type, "Group") is { } group)
                access.Hediffs = row => group.GetValue(row) as List<Hediff>;
            else if (AccessTools.Field(type, "Hediff") is { } single)
                access.Hediffs = row => single.GetValue(row) is Hediff hediff ? [hediff] : null;
            else if (AccessTools.Method(type, "GatherGroup", []) is { } gather)
                access.Hediffs = row => gather.Invoke(row, null) as List<Hediff>;
        }
        catch (Exception e)
        {
            Log.Warning($"[{BuildMetadata.ModName}] Nice Health Tab: unsupported {typeName}: {e.Message}");
            return 0;
        }
        if (access.Hediffs == null)
            return 0;
        Rows[type] = access;
        return Patch(harmony, AccessTools.DeclaredMethod(type, "Draw", []),
            prefix: nameof(RowPrefix), postfix: nameof(RowPostfix));
    }

    /// <summary>Makes room for the cross left of the label, by widening the row's left margin while it draws.</summary>
    private static void RowPrefix(object __instance, out float __state)
    {
        __state = float.NaN;
        if (!Rows.TryGetValue(__instance.GetType(), out var access) || !access.ShiftLabel)
            return;
        if (access.Hediffs(__instance)?.Any(IgnoredHediffs.IsIgnored) != true)
            return;
        ref var margin = ref access.MarginLeft(__instance);
        __state = margin;
        margin += IconSize + 2f;
    }

    private static void RowPostfix(object __instance, float __state)
    {
        if (!Rows.TryGetValue(__instance.GetType(), out var access))
            return;
        var geometry = access.Geometry(__instance);
        if (!float.IsNaN(__state))
        {
            access.MarginLeft(__instance) = __state;
            var size = Mathf.Min(IconSize, geometry.height);
            ToggleMenu.DrawIgnoredIcon(new Rect(geometry.x + __state, geometry.y + (geometry.height - size) / 2f, size, size));
        }

        if (geometry.width <= 0f || geometry.height <= 0f)
            return;
        var hediffs = access.Hediffs(__instance);
        if (!access.ShiftLabel && hediffs?.Any(IgnoredHediffs.IsIgnored) == true)
        {
            // Status rows: where the row shows its "needs tending" icon.
            const float size = 22f;
            ToggleMenu.DrawIgnoredIcon(new Rect(geometry.xMax - size - 3f, geometry.y + (geometry.height - size) / 2f, size, size));
        }

        var current = Event.current;
        if (current.type == EventType.MouseDown && current.button == 1 && Mouse.IsOver(geometry)
            && ToggleMenu.TryOpen(hediffs))
            current.Use();
    }

    #endregion

    #region Operations

    private const float TaskCheckboxSize = 20f;

    private static FieldInfo taskBill;
    private static FieldInfo taskVisible;
    private static MethodInfo taskInnerRect;

    private static int PatchTaskRow(Harmony harmony)
    {
        var type = AccessTools.TypeByName(Ns + "SurgeryTaskRow");
        if (type == null)
            return 0;
        taskBill = AccessTools.Field(type, "Bill");
        taskVisible = AccessTools.Field(type, "Visible");
        taskInnerRect = AccessTools.PropertyGetter(type, "InnerRect");
        if (taskBill == null || taskVisible == null || taskInnerRect == null)
            return 0;
        return Patch(harmony, AccessTools.DeclaredMethod(type, "Draw", []),
            prefix: nameof(TaskRowPrefix), postfix: nameof(TaskRowPostfix));
    }

    /// <summary>The row's operation and area, when the player can set it to operate when stable and the row is shown.</summary>
    private static Bill_Medical? TaskBillOf(object row, out Rect inner)
    {
        inner = default;
        if (taskBill.GetValue(row) is not Bill_Medical bill || taskVisible.GetValue(row) is false
            || !PatientStability.CanSetOperateWhenStable(bill))
            return null;
        inner = (Rect)taskInnerRect.Invoke(row, null);
        return inner.width <= 0f || inner.height <= 0f ? null : bill;
    }

    /// <summary>Where the "operate when stable" checkbox goes: left of the row's delete button.</summary>
    private static Rect TaskCheckbox(Rect inner) =>
        new(inner.xMax - 20f - 4f - TaskCheckboxSize, inner.y + (inner.height - TaskCheckboxSize) / 2f, TaskCheckboxSize, TaskCheckboxSize);

    /// <summary>A click on the checkbox toggles it and skips the row, which would select it and start dragging it.</summary>
    private static bool TaskRowPrefix(object __instance)
    {
        var current = Event.current;
        if (current.type != EventType.MouseDown || current.button != 0 || TaskBillOf(__instance, out var inner) is not { } bill
            || !Mouse.IsOver(TaskCheckbox(inner)))
            return true;
        PatientStability.SetOperateWhenStable(bill, !PatientStability.OperatesWhenStable(bill));
        Verse.Sound.SoundStarter.PlayOneShotOnCamera(SoundDefOf.Click);
        current.Use();
        return false;
    }

    private static void TaskRowPostfix(object __instance)
    {
        if (TaskBillOf(__instance, out var inner) is not { } bill)
            return;
        var rect = TaskCheckbox(inner);
        GUI.color = Color.white;
        Widgets.CheckboxDraw(rect.x, rect.y, PatientStability.OperatesWhenStable(bill), false, rect.width);
        TooltipHandler.TipRegion(rect, $"{Translations.SelectiveTending_OperateWhenStable}\n\n{Translations.SelectiveTending_OperateWhenStableTip}");

        // The row itself ignores right-clicks, so they open the menu to change the operation.
        var current = Event.current;
        if (current.type == EventType.MouseDown && current.button == 1 && Mouse.IsOver(inner))
        {
            Find.WindowStack.Add(new FloatMenu(ToggleMenu.OperationOptions(bill)));
            current.Use();
        }
    }

    #endregion

    #region Legacy view

    // ListAllHediffs draws all rows; a right-click on one of them leaves its options here. If the
    // row then opens Nice Health Tab's surgery menu, they are added to it, otherwise they get their own.
    private static bool inLegacyList;
    private static List<Hediff> currentGroup;
    private static List<FloatMenuOption> pendingOptions;

    private static void ListAllHediffsPrefix()
    {
        inLegacyList = true;
        currentGroup = null;
        pendingOptions = null;
    }

    private static void ListAllHediffsFinalizer()
    {
        var options = pendingOptions;
        inLegacyList = false;
        currentGroup = null;
        pendingOptions = null;
        if (options is { Count: > 0 })
            Find.WindowStack.Add(new FloatMenu(options));
    }

    // Called with each group just before its row is drawn.
    private static void CalcBloodLossPostfix(IGrouping<int, Hediff>? grp)
    {
        if (inLegacyList)
            currentGroup = grp?.ToList();
    }

    private static void LegacyGroupedRowPostfix((bool, Rect) __result, Texture2D SublayerIcon)
    {
        var group = currentGroup;
        currentGroup = null;
        if (!inLegacyList || group == null)
            return;
        var rect = __result.Item2;
        if (group.Any(IgnoredHediffs.IsIgnored))
        {
            // Left of the bandage or blood icon, if the row has one.
            var right = rect.xMax - 3f;
            if (SublayerIcon != null)
                right -= SublayerIcon.width > SublayerIcon.height ? rect.height * 2f : rect.height + 3f;
            var size = Mathf.Min(IconSize + 4f, rect.height);
            ToggleMenu.DrawIgnoredIcon(new Rect(right - size, rect.y + (rect.height - size) / 2f, size, size));
        }
        LeaveOptionsOnRightClick(rect, group);
    }

    private static void LegacyWholeBodyRowPrefix(float CurY, out float __state) => __state = CurY;

    // Whole-body and disease rows: the hediff is only known to the tooltip closure.
    private static void LegacyWholeBodyRowPostfix(float __state, float CurY, float MaxWidth, Func<string> operation)
    {
        if (!inLegacyList || HediffOf(operation) is not { } hediff)
            return;
        var rect = new Rect(16f, __state, MaxWidth - 16f, CurY - __state);
        if (IgnoredHediffs.IsIgnored(hediff))
        {
            const float size = 20f;
            ToggleMenu.DrawIgnoredIcon(new Rect(rect.xMax - size - 6f, rect.y + (rect.height - size) / 2f, size, size));
        }
        LeaveOptionsOnRightClick(rect, [hediff]);
    }

    private static void LeaveOptionsOnRightClick(Rect rect, List<Hediff> hediffs)
    {
        var current = Event.current;
        if (current.type != EventType.MouseDown || current.button != 1 || !Mouse.IsOver(rect))
            return;
        var options = ToggleMenu.Options(hediffs);
        if (options.Count > 0)
            pendingOptions = options;
    }

    private static void FloatMenuPrefix(List<FloatMenuOption>? options)
    {
        if (!(inLegacyList || inPartMenu) || pendingOptions == null || options == null)
            return;
        options.InsertRange(0, pendingOptions);
        pendingOptions = null;
    }

    private static readonly Dictionary<Type, FieldInfo> ClosureHediffFields = new();

    private static Hediff HediffOf(Func<string>? closure)
    {
        var target = closure?.Target;
        if (target == null)
            return null;
        var type = target.GetType();
        if (!ClosureHediffFields.TryGetValue(type, out var field))
        {
            field = AccessTools.GetDeclaredFields(type).FirstOrDefault(f => typeof(Hediff).IsAssignableFrom(f.FieldType));
            ClosureHediffFields[type] = field;
        }
        return field?.GetValue(target) as Hediff;
    }

    #endregion

    #region Doll

    // Clicking a body part (on the doll, or a part header in the new view) opens Nice Health Tab's
    // surgery menu for it; the toggles for the part's conditions are added to the top of that menu.
    private static bool inPartMenu;

    private static void PartMenuPrefix(Pawn? pawn, BodyPartRecord part, out bool __state)
    {
        // Legacy list rows call this too, but they already left their own options.
        __state = !inLegacyList && !inPartMenu && pawn != null;
        if (!__state)
            return;
        inPartMenu = true;
        var options = ToggleMenu.Options(HediffsOf(pawn, part), part, part?.LabelCap ?? pawn.LabelShortCap);
        pendingOptions = options.Count > 0 ? options : null;
    }

    private static void PartMenuFinalizer(bool __state)
    {
        if (!__state)
            return;
        var options = pendingOptions;
        inPartMenu = false;
        pendingOptions = null;
        if (options is { Count: > 0 })
            Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>Visible conditions on the part and the parts its surgery menu covers (organs inside it; everything on the head).</summary>
    private static IEnumerable<Hediff> HediffsOf(Pawn pawn, BodyPartRecord? part)
    {
        var hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs == null)
            return [];
        if (part == null)
            return hediffs.Where(hediff => hediff.Visible && hediff.Part == null);
        var isHead = part.def == BodyPartDefOf.Head;
        var parts = new HashSet<BodyPartRecord>();
        AddPartAndChildren(part, parts);
        parts.RemoveWhere(child => child != part && !isHead && child.depth != BodyPartDepth.Inside);
        // An operation queued on a part (an amputation, say) takes everything on it with it, so
        // its conditions can be set too, e.g. the foot's when the leg is clicked.
        foreach (var operated in PatientStability.QueuedOperationParts(pawn))
            if (IsInside(part, operated))
                AddPartAndChildren(operated, parts);
        return hediffs.Where(hediff => hediff.Visible && hediff.Part != null && parts.Contains(hediff.Part));
    }

    private static bool IsInside(BodyPartRecord ancestor, BodyPartRecord part)
    {
        for (var current = part; current != null; current = current.parent)
            if (current == ancestor)
                return true;
        return false;
    }

    private static void AddPartAndChildren(BodyPartRecord part, HashSet<BodyPartRecord> parts)
    {
        parts.Add(part);
        foreach (var child in part.parts)
            AddPartAndChildren(child, parts);
    }

    #endregion
}
