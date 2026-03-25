using Arbor.Presentation.ViewModels;

namespace Arbor.Services.Tree;

public interface IItemTreeBuilder
{
    ItemTreeViewModel BuildTree(IReadOnlyCollection<ItemFlatRecord> items);
}

public sealed record ItemFlatRecord(int Id, string Name, double Weight, int? ParentId);

