// Week 4, Day 5 (Day 20): handling an unseen change request without breaking existing behaviour
// Request: "Buying 5 or more of one item gives 10% off."
// Steps: 1) clarify  2) write checks for today's behaviour  3) change  4) add new checks  5) run all

int failures = 0;
void Check(string name, bool passed)
{
    if (!passed) failures++;
    Console.WriteLine($"  {(passed ? "PASS" : "FAIL")} {name}");
}

Console.WriteLine("Clarify: 5 or more of ONE item; applies after any market price; round to 2 places.");

Console.WriteLine("\nRegression checks (must pass before AND after the change):");
void Regression(IPricing pricing)
{
    var purse = new Purse(100m);
    Check("2 Food cost 4.00", pricing.Total(2m, 2) == 4m);
    Check("4 potions cost 20.00", pricing.Total(5m, 4) == 20m);
    Check("buying takes the total", purse.TryPay(pricing.Total(5m, 2)) && purse.Coins == 90m);
    Check("cannot overspend", !purse.TryPay(1000m) && purse.Coins == 90m);
}

Console.WriteLine("Before the change");
Regression(new NormalPricing());

Console.WriteLine("After the change");
IPricing changed = new BulkDiscountPricing(new NormalPricing());   // old class is not edited
Regression(changed);

Console.WriteLine("\nNew checks for the request:");
Check("exactly 5 gets 10% off", changed.Total(2m, 5) == 9m);
Check("99 gets 10% off", changed.Total(2m, 99) == 178.20m);
Check("4 gets no discount", changed.Total(2m, 4) == 8m);
Check("result is rounded", changed.Total(1.99m, 5) == 8.96m);

Console.WriteLine(failures == 0 ? "\nAll checks passed." : $"\n{failures} check(s) failed.");

interface IPricing
{
    decimal Total(decimal unitPrice, int quantity);
}

class NormalPricing : IPricing
{
    public decimal Total(decimal unitPrice, int quantity) => unitPrice * quantity;
}

class BulkDiscountPricing(IPricing basePricing) : IPricing
{
    private const int MinimumQuantity = 5;

    public decimal Total(decimal unitPrice, int quantity)
    {
        decimal total = basePricing.Total(unitPrice, quantity);
        return quantity >= MinimumQuantity ? Math.Round(total * 0.90m, 2) : total;
    }
}

class Purse(decimal coins)
{
    public decimal Coins { get; private set; } = coins;

    public bool TryPay(decimal amount)
    {
        if (amount < 0 || amount > Coins) return false;
        Coins -= amount;
        return true;
    }
}
