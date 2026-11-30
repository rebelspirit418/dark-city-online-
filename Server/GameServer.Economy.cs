using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>Inventory, vendors, buying/selling, equipment, consumables and loot. All prices come from items.json.</summary>
public partial class GameServer
{
    static readonly string[] EquipSlots = { "weapon", "coat", "eyewear", "chip" };

    void SendInventory(Session s)
    {
        var a = s.Account;
        s.Send(new InventoryMsg
        {
            money = a.character.money,
            items = a.inventory.Where(kv => kv.Value > 0).Select(kv => new ItemStack { itemId = kv.Key, count = kv.Value }).ToArray(),
            equipped = a.equipped.ToArray()
        });
    }

    bool GrantItem(Session s, string itemId, int count, string source)
    {
        if (itemId == null || !_cat.Items.TryGetValue(itemId, out var item)) return false;
        var inv = s.Account.inventory;
        int have = inv.GetValueOrDefault(itemId);
        int max = item.stackable ? Math.Max(1, item.maxStack) : 1;
        if (!item.stackable && have >= 1) return false;
        inv[itemId] = Math.Min(max, have + count);
        s.Send(new LootMsg { itemId = itemId, count = count, source = source });
        return true;
    }

    bool RemoveItem(Session s, string itemId, int count)
    {
        var inv = s.Account.inventory;
        int have = inv.GetValueOrDefault(itemId);
        if (have < count) return false;
        if (have == count) { inv.Remove(itemId); s.Account.equipped.Remove(itemId); }
        else inv[itemId] = have - count;
        return true;
    }

    bool CanUse(Session s, ServerItem item, out string why)
    {
        var a = s.Account;
        why = null;
        if (a.character.level < item.levelRequired) why = $"Requires level {item.levelRequired}.";
        else if (item.faction != Faction.None && item.faction != a.character.faction) why = "Wrong faction.";
        else if (item.standingRequired > 0 && a.factionStanding.GetValueOrDefault(item.faction) < item.standingRequired) why = "Not enough standing.";
        return why == null;
    }

    void HandleVendorList(Session s, IdMsg m)
    {
        string vendor = m.id ?? "";
        var items = _cat.Items.Values.Where(i => i.vendors.Contains(vendor)).Select(i => new VendorItem
        {
            itemId = i.itemId, name = i.name, kind = i.kind, price = i.price, levelRequired = i.levelRequired, faction = i.faction
        }).ToArray();
        s.Send(new VendorListMsg { vendorId = vendor, items = items });
    }

    void HandleBuy(Session s, ItemRequestMsg m)
    {
        if (!s.InWorld) return;
        if (m.itemId == null || !_cat.Items.TryGetValue(m.itemId, out var item) || !item.vendors.Contains(m.vendorId ?? ""))
        { s.Send(new ErrorMsg { code = "shop", message = "This vendor does not sell that." }); return; }
        if (!CanUse(s, item, out var why)) { s.Send(new ErrorMsg { code = "shop", message = why }); return; }
        int count = item.stackable ? Math.Clamp(m.count, 1, Math.Max(1, item.maxStack)) : 1;
        int cost = item.price * count;
        var c = s.Account.character;
        if (c.money < cost) { s.Send(new ErrorMsg { code = "shop", message = "Not enough money." }); return; }
        if (!item.stackable && s.Account.inventory.GetValueOrDefault(item.itemId) > 0) { s.Send(new ErrorMsg { code = "shop", message = "Already owned." }); return; }
        c.money -= cost;
        GrantItem(s, item.itemId, count, "shop");
        _store.Save(s.Account);
        SendInventory(s);
    }

    void HandleSell(Session s, ItemRequestMsg m)
    {
        if (m.itemId == null || !_cat.Items.TryGetValue(m.itemId, out var item)) return;
        int count = Math.Max(1, m.count);
        if (!RemoveItem(s, item.itemId, count)) { s.Send(new ErrorMsg { code = "shop", message = "You don't have that." }); return; }
        s.Account.character.money += _cat.SellPrice(item) * count;
        _store.Save(s.Account);
        SendInventory(s);
    }

    void HandleEquip(Session s, ItemRequestMsg m)
    {
        if (m.itemId == null || !_cat.Items.TryGetValue(m.itemId, out var item) || s.Account.inventory.GetValueOrDefault(m.itemId) <= 0) return;
        if (string.IsNullOrEmpty(item.slot) || !EquipSlots.Contains(item.slot)) { s.Send(new ErrorMsg { code = "equip", message = "Cannot equip that." }); return; }
        if (!CanUse(s, item, out var why)) { s.Send(new ErrorMsg { code = "equip", message = why }); return; }
        var eq = s.Account.equipped;
        if (eq.Contains(item.itemId)) eq.Remove(item.itemId);            // toggle off
        else
        {
            eq.RemoveAll(id => _cat.Items.TryGetValue(id, out var other) && other.slot == item.slot);
            eq.Add(item.itemId);
        }
        SendInventory(s);
    }

    void HandleUse(Session s, ItemRequestMsg m)
    {
        if (m.itemId == null || !_cat.Items.TryGetValue(m.itemId, out var item) || item.kind != "consumable") return;
        if (!RemoveItem(s, item.itemId, 1)) return;
        switch (item.effect)
        {
            case "heal": s.Health = Math.Min(100f, s.Health + item.value); break;
            case "xp": AddXp(s, item.value); SendProgress(s); break;
        }
        SendInventory(s);
    }

    /// <summary>Random loot on PvE kills, from items with a dropChance, filtered by level.</summary>
    void RollLoot(Session s, string rank)
    {
        float rankMul = rank == "Agent" ? 4f : rank == "Operative" ? 2f : 1f;
        var rng = Random.Shared;
        foreach (var item in _cat.Items.Values.Where(i => i.dropChance > 0 && i.levelRequired <= s.Account.character.level + 2))
            if (rng.NextDouble() < item.dropChance * rankMul) { GrantItem(s, item.itemId, 1, rank); break; }
    }
}
