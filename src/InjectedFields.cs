using Waylith.Injection;

namespace SelectiveTending;

public sealed class HediffExtension
{
    public TendingMode Mode { get; set; }
}

public sealed class BillExtension
{
    public bool OperateWhenStable { get; set; }
}

public static class InjectedFields
{
    private static readonly ConditionalWeakTable<Hediff, HediffExtension> Extensions = new();
    private static readonly ConditionalWeakTable<Bill_Medical, BillExtension> BillExtensions = new();
    
    extension(Hediff hediff)
    {
        [InjectedField]
        public HediffExtension? SelectiveTending
        {
            get => Extensions.TryGetValue(hediff, out var value) ? value : null;
            set
            {
                if(Extensions.TryGetValue(hediff, out _))
                    Extensions.Remove(hediff);
                Extensions.Add(hediff, value);
            }
        }
    }

    extension(Bill_Medical bill)
    {
        [InjectedField]
        public BillExtension? SelectiveTending
        {
            get => BillExtensions.TryGetValue(bill, out var value) ? value : null;
            set
            {
                if (BillExtensions.TryGetValue(bill, out _))
                    BillExtensions.Remove(bill);
                BillExtensions.Add(bill, value);
            }
        }
    }
}
