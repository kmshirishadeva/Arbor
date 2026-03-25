using Arbor.Data;
using Arbor.Domain.Entities;
using Arbor.Presentation.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Arbor.Controllers;

public class ItemController : Controller
{
    private readonly ApplicationDbContext _db;

    public ItemController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /Item
    public async Task<IActionResult> Index(string? searchTerm)
    {
        try
        {
            var query = _db.Items.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var trimmed = searchTerm.Trim();
                query = query.Where(i => i.Name.Contains(trimmed));
            }

            var items = await query
                .OrderBy(i => i.Name)
                .Select(i => new ItemListRowViewModel
                {
                    Id = i.Id,
                    Name = i.Name,
                    Weight = i.Weight,
                    ParentId = i.ParentId
                })
                .ToListAsync();

            var parentIds = items
                .Where(i => i.ParentId.HasValue)
                .Select(i => i.ParentId!.Value)
                .Distinct()
                .ToList();

            if (parentIds.Count > 0)
            {
                var parents = await _db.Items
                    .AsNoTracking()
                    .Where(i => parentIds.Contains(i.Id))
                    .Select(i => new { i.Id, i.Name })
                    .ToListAsync();

                var parentMap = parents.ToDictionary(p => p.Id, p => p.Name);
                foreach (var item in items)
                {
                    if (item.ParentId is int pid && parentMap.TryGetValue(pid, out var parentName))
                        item.ParentName = parentName;
                }
            }

            var vm = new ItemIndexViewModel
            {
                Search = new ItemSearchViewModel { SearchTerm = searchTerm },
                Items = items
            };

            return View(vm);
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Unable to load items right now.";
            return View(new ItemIndexViewModel
            {
                Search = new ItemSearchViewModel { SearchTerm = searchTerm },
                Items = new List<ItemListRowViewModel>()
            });
        }
    }

    // GET: /Item/Create
    public async Task<IActionResult> Create(int? parentId)
    {
        try
        {
            await PopulateParentDropdownAsync(parentId, excludedItemId: null);

            return View(new ItemCreateEditViewModel
            {
                ParentId = parentId
            });
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Unable to load create form.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Item/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ItemCreateEditViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateParentDropdownAsync(vm.ParentId, excludedItemId: null);
            return View(vm);
        }

        if (vm.ParentId.HasValue)
        {
            var parentExists = await _db.Items.AnyAsync(i => i.Id == vm.ParentId.Value);
            if (!parentExists)
                ModelState.AddModelError(nameof(vm.ParentId), "Selected parent item does not exist.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateParentDropdownAsync(vm.ParentId, excludedItemId: null);
            return View(vm);
        }

        try
        {
            var entity = new Item
            {
                Name = vm.Name.Trim(),
                Weight = vm.Weight,
                ParentId = vm.ParentId
            };

            _db.Items.Add(entity);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Item created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Unable to create item. Please try again.");
            await PopulateParentDropdownAsync(vm.ParentId, excludedItemId: null);
            return View(vm);
        }
    }

    // GET: /Item/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        if (id <= 0) return BadRequest();

        try
        {
            var entity = await _db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
            if (entity is null) return NotFound();

            await PopulateParentDropdownAsync(entity.ParentId, excludedItemId: entity.Id);

            return View(new ItemCreateEditViewModel
            {
                Id = entity.Id,
                Name = entity.Name,
                Weight = entity.Weight,
                ParentId = entity.ParentId
            });
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Unable to load item for editing.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Item/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ItemCreateEditViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateParentDropdownAsync(vm.ParentId, excludedItemId: vm.Id);
            return View(vm);
        }

        if (vm.Id <= 0) return BadRequest();

        var entity = await _db.Items.FirstOrDefaultAsync(i => i.Id == vm.Id);
        if (entity is null) return NotFound();

        if (vm.ParentId.HasValue)
        {
            if (vm.ParentId.Value == vm.Id)
                ModelState.AddModelError(nameof(vm.ParentId), "An item cannot be its own parent.");

            var parentExists = await _db.Items.AnyAsync(i => i.Id == vm.ParentId.Value);
            if (!parentExists)
                ModelState.AddModelError(nameof(vm.ParentId), "Selected parent item does not exist.");

            if (ModelState.ErrorCount == 0)
            {
                // Prevent cycles by walking up the parent chain.
                if (await WouldCreateCycleAsync(vm.Id, vm.ParentId.Value))
                    ModelState.AddModelError(nameof(vm.ParentId), "This parent selection would create a circular reference.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateParentDropdownAsync(vm.ParentId, excludedItemId: vm.Id);
            return View(vm);
        }

        entity.Name = vm.Name.Trim();
        entity.Weight = vm.Weight;
        entity.ParentId = vm.ParentId;

        try
        {
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Item updated successfully.";
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Unable to save changes. Please try again.");
            await PopulateParentDropdownAsync(vm.ParentId, excludedItemId: vm.Id);
            return View(vm);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: /Item/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0) return BadRequest();

        try
        {
            var entity = await _db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
            if (entity is null) return NotFound();

            var hasChildren = await _db.Items.AnyAsync(i => i.ParentId == id);

            var vm = new ItemDeleteViewModel
            {
                Id = entity.Id,
                Name = entity.Name,
                Weight = entity.Weight,
                ParentId = entity.ParentId,
                HasChildren = hasChildren
            };

            return View(vm);
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Unable to load delete page.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /Item/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (id <= 0) return BadRequest();

        var entity = await _db.Items.FirstOrDefaultAsync(i => i.Id == id);
        if (entity is null) return NotFound();

        var hasChildren = await _db.Items.AnyAsync(i => i.ParentId == id);
        if (hasChildren)
        {
            var vm = new ItemDeleteViewModel
            {
                Id = entity.Id,
                Name = entity.Name,
                Weight = entity.Weight,
                ParentId = entity.ParentId,
                HasChildren = true
            };

            ModelState.AddModelError(string.Empty, "This item cannot be deleted because it has child items.");
            return View("Delete", vm);
        }

        try
        {
            _db.Items.Remove(entity);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Item deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Unable to delete item. Please try again.");

            var vm = new ItemDeleteViewModel
            {
                Id = entity.Id,
                Name = entity.Name,
                Weight = entity.Weight,
                ParentId = entity.ParentId,
                HasChildren = false
            };

            return View("Delete", vm);
        }
    }

    private async Task PopulateParentDropdownAsync(int? selectedParentId, int? excludedItemId)
    {
        var parentItemsQuery = _db.Items.AsNoTracking().AsQueryable();

        if (excludedItemId.HasValue)
            parentItemsQuery = parentItemsQuery.Where(i => i.Id != excludedItemId.Value);

        var parentItems = await parentItemsQuery
            .OrderBy(i => i.Name)
            .Select(i => new { i.Id, i.Name })
            .ToListAsync();

        var options = new List<SelectListItem>
        {
            new SelectListItem { Value = "", Text = "None", Selected = selectedParentId == null }
        };

        options.AddRange(parentItems.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = p.Name,
            Selected = selectedParentId == p.Id
        }));

        ViewBag.ParentItems = options;
    }

    private async Task<bool> WouldCreateCycleAsync(int itemId, int newParentId)
    {
        // Walk up the parent chain starting from the proposed parent.
        // If we ever reach the item itself, this would create a cycle.
        var currentParentId = newParentId;

        for (var depth = 0; depth < 100; depth++) // hard guard against unexpected data
        {
            if (currentParentId == itemId)
                return true;

            var parentId = await _db.Items
                .AsNoTracking()
                .Where(i => i.Id == currentParentId)
                .Select(i => i.ParentId)
                .SingleOrDefaultAsync();

            if (parentId is null)
                return false;

            currentParentId = parentId.Value;
        }

        // If the chain never terminates, treat as cycle to be safe.
        return true;
    }
}

