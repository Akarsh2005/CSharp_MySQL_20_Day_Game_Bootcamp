namespace QuestHub.Models;

public class InventoryEntry
{
    public int Id { get; }
    public Item Item { get; }
    public int Quantity { get; internal set; }

    internal InventoryEntry(int id, Item item, int quantity)
    {
        Id = id;
        Item = item;
        Quantity = quantity;
    }
}

public class Inventory
{
    private readonly List<InventoryEntry> entries = new();
    private int nextId = 1;   // IDs are never reused

    public IReadOnlyList<InventoryEntry> Entries => entries;
    public int TotalQuantity => entries.Sum(e => e.Quantity);
    public int NextId => nextId;

    // Used only when a saved inventory is loaded
    public void Restore(IEnumerable<(int Id, Item Item, int Quantity)> saved, int savedNextId)
    {
        entries.Clear();
        entries.AddRange(saved.OrderBy(s => s.Id).Select(s => new InventoryEntry(s.Id, s.Item, s.Quantity)));
        nextId = savedNextId;
    }

    public void Add(Item item, int quantity = 1)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        InventoryEntry? entry = entries.Find(e => e.Item.Name == item.Name);
        if (entry == null) entries.Add(new InventoryEntry(nextId++, item, quantity));
        else entry.Quantity += quantity;
    }

    public bool Owns(Item item) => entries.Exists(e => e.Item.Name == item.Name);

    public bool Remove(Item item)
    {
        InventoryEntry? entry = entries.Find(e => e.Item.Name == item.Name);
        if (entry == null) return false;
        entry.Quantity--;
        if (entry.Quantity == 0) entries.Remove(entry);
        return true;
    }

    public List<InventoryEntry> Search(string text)
    {
        text = text.Trim();
        if (int.TryParse(text, out int id)) return entries.FindAll(e => e.Id == id);
        if (text.Length == 0) return new List<InventoryEntry>();
        return entries.FindAll(e => e.Item.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
    }
}

// One weapon slot and one armor slot. A new item replaces the old one.
public class Equipment
{
    private readonly Inventory inventory;

    public Weapon? Weapon { get; private set; }
    public Armor? Armor { get; private set; }

    public Equipment(Inventory inventory) => this.inventory = inventory;

    public bool Equip(EquipmentItem item)
    {
        if (!inventory.Owns(item)) return false;
        if (item is Weapon weapon) Weapon = weapon;
        else if (item is Armor armor) Armor = armor;
        return true;
    }

    public void UnequipWeapon() => Weapon = null;
    public void UnequipArmor() => Armor = null;
}
