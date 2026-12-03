using QuestHub.Models;

namespace QuestHub.Services;

public class ShopService
{
    public const decimal EntryFee = 5m;
    private readonly IRandomSource random;
    public ShopService(IRandomSource random) => this.random = random;

    public bool TryEnter(Player player) => player.SpendCoins(EntryFee);

    public MarketCondition PickMarket() => random.Next(0, 3) switch
    {
        0 => new MarketCondition("Normal prices today.", 1.00m),
        1 => new MarketCondition("Festival discount: 10% OFF!", 0.90m),
        _ => new MarketCondition("High-demand season: prices up 10%.", 1.10m)
    };

    public decimal Price(Item item, MarketCondition market) => Math.Round(item.BasePrice * market.Multiplier, 2);

    public bool TryBuy(Player player, Item item, int quantity, MarketCondition market, out decimal total)
    {
        total = Price(item, market) * quantity;
        if (quantity <= 0 || !ItemCatalogue.ForSale.Values.Contains(item)) return false;
        if (!player.SpendCoins(total)) return false;
        player.Inventory.Add(item, quantity);
        return true;
    }
}
