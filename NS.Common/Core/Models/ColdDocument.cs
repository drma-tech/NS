using NS.Common.Core.Types;

namespace NS.Common.Core.Models;

public readonly record struct ColdIdentity(ColdType Type, string? DocId) : ICosmosIdentity
{
    public string Id => $"{Type}:{DocId?.RemovePrefix()}";
    public string? RawId => DocId?.RemovePrefix();
    public object Key => Id;
}

public abstract class ColdDocument(ColdIdentity identity) : CosmosDocument(identity)
{
    public ColdType Type { get; set; } = identity.Type;
}