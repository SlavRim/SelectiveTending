#if !RW_1_7_OR_GREATER
// ReSharper disable once CheckNamespace
namespace Waylith.Injection;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
public sealed class InjectedFieldAttribute : Attribute
{
  public object? Default { get; set; }

  public string? Initializer { get; set; }
}
#endif