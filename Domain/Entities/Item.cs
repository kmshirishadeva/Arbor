using System.Collections.Generic;

namespace Arbor.Domain.Entities;

public class Item
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // Stored as > 0 per business rules (validated at the application/controller layer).
    public double Weight { get; set; }

    public int? ParentId { get; set; }
    public Item? Parent { get; set; }

    public ICollection<Item> Children { get; set; } = new List<Item>();
}

