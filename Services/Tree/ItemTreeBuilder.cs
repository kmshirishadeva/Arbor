using Arbor.Presentation.ViewModels;

namespace Arbor.Services.Tree;

public class ItemTreeBuilder : IItemTreeBuilder
{
    public ItemTreeViewModel BuildTree(IReadOnlyCollection<ItemFlatRecord> items)
    {
        if (items is null || items.Count == 0)
            return new ItemTreeViewModel { RootNodes = new List<ItemTreeNodeViewModel>() };

        var rootChildren = items.Where(i => i.ParentId is null).ToList();
        var childrenByParent = items
            .Where(i => i.ParentId is not null)
            .GroupBy(i => i.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var roots = BuildChildren(
            parentId: null,
            rootChildren: rootChildren,
            childrenByParent: childrenByParent,
            activePath: new HashSet<int>(),
            depth: 0);

        return new ItemTreeViewModel
        {
            RootNodes = roots ?? new List<ItemTreeNodeViewModel>()
        };
    }

    private static List<ItemTreeNodeViewModel> BuildChildren(
        int? parentId,
        List<ItemFlatRecord> rootChildren,
        IReadOnlyDictionary<int, List<ItemFlatRecord>> childrenByParent,
        HashSet<int> activePath,
        int depth)
    {
        if (depth > 2000)
            return new List<ItemTreeNodeViewModel>();

        List<ItemFlatRecord>? children;
        if (parentId is null)
        {
            children = rootChildren;
        }
        else if (!childrenByParent.TryGetValue(parentId.Value, out children) || children is null)
        {
            return new List<ItemTreeNodeViewModel>();
        }

        var result = new List<ItemTreeNodeViewModel>();

        foreach (var child in children.OrderBy(c => c.Name))
        {
            if (!activePath.Add(child.Id))
            {
                // Guard against accidental cycles in corrupted data.
                continue;
            }

            var node = new ItemTreeNodeViewModel
            {
                Id = child.Id,
                Name = child.Name,
                Weight = child.Weight,
                Children = new List<ItemTreeNodeViewModel>()
            };

            node.Children = BuildChildren(
                parentId: child.Id,
                rootChildren: rootChildren,
                childrenByParent: childrenByParent,
                activePath: activePath,
                depth: depth + 1);
            result.Add(node);

            activePath.Remove(child.Id);
        }

        return result;
    }
}

