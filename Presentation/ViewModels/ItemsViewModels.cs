using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Arbor.Presentation.ViewModels;

public class LoginViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public class ItemCreateEditViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(0.0000000001, double.MaxValue, ErrorMessage = "Weight must be greater than 0.")]
    public double Weight { get; set; }

    // Nullable for root items.
    public int? ParentId { get; set; }
}

public class ItemSearchViewModel
{
    public string? SearchTerm { get; set; }
}

public class ItemListRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Weight { get; set; }
    public int? ParentId { get; set; }
    public string? ParentName { get; set; }
}

public class ItemIndexViewModel
{
    public ItemSearchViewModel Search { get; set; } = new();
    public List<ItemListRowViewModel> Items { get; set; } = new();
}

public class ChildItemInputViewModel
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(0.0000000001, double.MaxValue, ErrorMessage = "Child weight must be greater than 0.")]
    public double Weight { get; set; }
}

public class ProcessItemViewModel
{
    // Selected parent for processing.
    [Required]
    public int ParentId { get; set; }

    // Populated by GET action so that we can validate bonus sum constraint.
    public double? ParentWeight { get; set; }

    [MinLength(1, ErrorMessage = "Add at least one child item.")]
    public List<ChildItemInputViewModel> Children { get; set; } = new();
}

public class ItemTreeNodeViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Weight { get; set; }

    public List<ItemTreeNodeViewModel> Children { get; set; } = new();
}

public class ItemTreeViewModel
{
    public List<ItemTreeNodeViewModel> RootNodes { get; set; } = new();
}

public class ItemDeleteViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Weight { get; set; }
    public int? ParentId { get; set; }
    public bool HasChildren { get; set; }
}

