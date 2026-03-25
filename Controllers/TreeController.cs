using Arbor.Data;
using Arbor.Presentation.ViewModels;
using Arbor.Services.Tree;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace Arbor.Controllers;

public class TreeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IItemTreeBuilder _treeBuilder;
    private readonly ILogger<TreeController> _logger;

    public TreeController(
        ApplicationDbContext db,
        IItemTreeBuilder treeBuilder,
        ILogger<TreeController> logger)
    {
        _db = db;
        _treeBuilder = treeBuilder;
        _logger = logger;
    }

    // GET: /Tree
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var items = await _db.Items
                .AsNoTracking()
                .ToListAsync();

            _logger.LogInformation("Tree view: total items fetched: {ItemCount}", items.Count);

            var flat = items
                .Select(i => new ItemFlatRecord(i.Id, i.Name, i.Weight, i.ParentId))
                .ToList();

            var vm = _treeBuilder.BuildTree(flat);
            var rootCount = vm.RootNodes?.Count ?? 0;
            _logger.LogInformation("Tree view: root nodes built: {RootNodeCount}", rootCount);

            LogNodeChildrenCounts(vm.RootNodes);
            return View(vm);
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Unable to load tree view.";
            return View(new ItemTreeViewModel());
        }
    }

    private void LogNodeChildrenCounts(IEnumerable<ItemTreeNodeViewModel>? nodes, HashSet<int>? visited = null, int depth = 0)
    {
        if (nodes is null || depth > 1000)
            return;

        visited ??= new HashSet<int>();

        foreach (var node in nodes)
        {
            if (!visited.Add(node.Id))
                continue;

            var childCount = node.Children?.Count ?? 0;
            _logger.LogInformation("Tree node {NodeId} children count: {ChildCount}", node.Id, childCount);

            if (node.Children is { Count: > 0 })
                LogNodeChildrenCounts(node.Children, visited, depth + 1);
        }
    }
}

