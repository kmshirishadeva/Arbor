using Arbor.Data;
using Arbor.Domain.Entities;
using Arbor.Presentation.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Arbor.Controllers;

public class ProcessController : Controller
{
    private readonly ApplicationDbContext _db;

    public ProcessController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /Process
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var vm = new ProcessItemViewModel
            {
                Children = new List<ChildItemInputViewModel> { new() }
            };

            await PopulateParentItemsDropdownAsync(selectedParentId: null);
            return View(vm);
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Unable to load process page.";
            return RedirectToAction("Index", "Item");
        }
    }

    // POST: /Process
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProcessItemViewModel vm)
    {
        if (vm.Children is null || vm.Children.Count == 0)
            vm.Children = new List<ChildItemInputViewModel> { new() };

        var parent = await _db.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == vm.ParentId);

        if (parent is null)
        {
            ModelState.AddModelError(nameof(vm.ParentId), "Selected parent item does not exist.");
        }
        else
        {
            vm.ParentWeight = parent.Weight;
        }

        if (ModelState.IsValid && parent is not null)
        {
            var totalChildWeight = vm.Children.Sum(c => c.Weight);
            if (totalChildWeight > parent.Weight)
            {
                ModelState.AddModelError(string.Empty,
                    $"Total child weight ({totalChildWeight}) must not exceed parent weight ({parent.Weight}).");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateParentItemsDropdownAsync(vm.ParentId == 0 ? null : vm.ParentId);
            return View(vm);
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            foreach (var child in vm.Children)
            {
                var entity = new Item
                {
                    Name = child.Name.Trim(),
                    Weight = child.Weight,
                    ParentId = vm.ParentId
                };

                _db.Items.Add(entity);
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["SuccessMessage"] = "Child items created successfully.";
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Unable to save children. Please try again.");
            await PopulateParentItemsDropdownAsync(vm.ParentId == 0 ? null : vm.ParentId);
            return View(vm);
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "An unexpected error occurred while processing items.");
            await PopulateParentItemsDropdownAsync(vm.ParentId == 0 ? null : vm.ParentId);
            return View(vm);
        }

        return RedirectToAction("Index", "Item");
    }

    private async Task PopulateParentItemsDropdownAsync(int? selectedParentId)
    {
        var items = await _db.Items
            .AsNoTracking()
            .OrderBy(i => i.Name)
            .Select(i => new { i.Id, i.Name })
            .ToListAsync();

        var options = new List<SelectListItem>
        {
            new SelectListItem { Value = "", Text = "Select parent", Selected = selectedParentId is null }
        };

        options.AddRange(items.Select(i => new SelectListItem
        {
            Value = i.Id.ToString(),
            Text = i.Name,
            Selected = selectedParentId == i.Id
        }));

        ViewBag.ParentItems = options;
    }
}

