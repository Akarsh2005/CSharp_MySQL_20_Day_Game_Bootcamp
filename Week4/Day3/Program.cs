// Week 4, Day 3 (Day 18): REST API: routes, DTOs, validation, dependency injection, status codes
// No database needed. The program starts a small API, calls it, prints the answers and stops.
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Services.AddSingleton<HeroStore>();                  // dependency injection

var app = builder.Build();
app.Urls.Add("http://127.0.0.1:0");                          // any free port

app.MapPost("/api/heroes", (CreateHero request, HeroStore store) =>
{
    var errors = new List<ValidationResult>();
    if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, true))
        return Results.BadRequest(errors.Select(e => e.ErrorMessage));                  // 400
    Hero? hero = store.Add(request.Name!);
    return hero == null
        ? Results.Conflict("That name is taken.")                                       // 409
        : Results.Created($"/api/heroes/{hero.Id}", HeroResponse.From(hero));           // 201
});

app.MapGet("/api/heroes/{id:int}", (int id, HeroStore store) =>
    store.Find(id) is Hero hero ? Results.Ok(HeroResponse.From(hero))                   // 200
                                : Results.NotFound());                                  // 404

await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

async Task Show(string label, Task<HttpResponseMessage> call)
{
    var response = await call;
    string body = await response.Content.ReadAsStringAsync();
    Console.WriteLine($"{label,-22}{(int)response.StatusCode} {body}");
}

await Show("Create Arya", client.PostAsJsonAsync("/api/heroes", new { name = "Arya" }));
await Show("Create Arya again", client.PostAsJsonAsync("/api/heroes", new { name = "Arya" }));
await Show("Create with no name", client.PostAsJsonAsync("/api/heroes", new { name = "" }));
await Show("Try to set coins", client.PostAsJsonAsync("/api/heroes", new { name = "Bran", coins = 999 }));
await Show("Get hero 1", client.GetAsync("/api/heroes/1"));
await Show("Get hero 99", client.GetAsync("/api/heroes/99"));

await app.StopAsync();

record CreateHero([property: Required, StringLength(20)] string? Name);   // request DTO

class Hero                                                               // domain object
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public int Coins { get; set; } = 10;
    public string SecretNote { get; set; } = "not for clients";
}

record HeroResponse(int Id, string Name, int Coins)                      // response DTO
{
    public static HeroResponse From(Hero h) => new(h.Id, h.Name, h.Coins);
}

class HeroStore
{
    private readonly List<Hero> heroes = [];

    public Hero? Add(string name)
    {
        if (heroes.Any(h => h.Name == name)) return null;
        var hero = new Hero { Id = heroes.Count + 1, Name = name };
        heroes.Add(hero);
        return hero;
    }

    public Hero? Find(int id) => heroes.FirstOrDefault(h => h.Id == id);
}
