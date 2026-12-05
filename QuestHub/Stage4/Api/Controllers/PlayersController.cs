using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using QuestHub.Api.Services;
using QuestHub.Models;

namespace QuestHub.Api.Controllers;

// HTTP concerns only: routes, input and status codes. Rules are in the services and Core.
[ApiController]
[Route("api/players")]
[Produces("application/json")]
public class PlayersController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<PlayerResponse>(201), ProducesResponseType(400), ProducesResponseType(409)]
    public async Task<ActionResult<PlayerResponse>> Create(CreatePlayerRequest request,
        [FromServices] PlayerService players, CancellationToken token)
    {
        PlayerResponse player = await players.CreateAsync(request, token);
        return CreatedAtAction(nameof(Get), new { id = player.Id }, player);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<PlayerResponse>(200), ProducesResponseType(404)]
    public async Task<ActionResult<PlayerResponse>> Get(int id, [FromServices] PlayerService players,
        CancellationToken token) => await players.GetAsync(id, token);

    [HttpGet("{id:int}/inventory")]
    [ProducesResponseType<IReadOnlyList<InventoryItemResponse>>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Inventory(int id, [FromServices] InventoryService inventory,
        CancellationToken token) => Ok(await inventory.GetAsync(id, token));

    [HttpPost("{id:int}/inventory")]
    [ProducesResponseType<PurchaseResponse>(200), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<ActionResult<PurchaseResponse>> Buy(int id, BuyItemRequest request,
        [FromServices] InventoryService inventory, CancellationToken token) =>
        await inventory.BuyAsync(id, request, token);

    [HttpPut("{id:int}/equipment")]
    [ProducesResponseType<IReadOnlyList<InventoryItemResponse>>(200), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Equip(int id, EquipRequest request, [FromServices] InventoryService inventory,
        CancellationToken token) => Ok(await inventory.EquipAsync(id, request, token));

    [HttpPost("{id:int}/explore")]
    [ProducesResponseType<ExploreResponse>(200), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<ActionResult<ExploreResponse>> Explore(int id, ExploreRequest request,
        [FromServices] ExplorationAppService exploration, CancellationToken token)
    {
        if (request.Location is Location.Village or Location.LostTemple)
        {
            ModelState.AddModelError(nameof(request.Location), "Explore Forest, Cave, AncientRuins or LockedGate.");
            return ValidationProblem(ModelState);
        }
        return await exploration.ExploreAsync(id, request, token);
    }

    [HttpGet("{id:int}/quests")]
    [ProducesResponseType<IReadOnlyList<QuestResponse>>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Quests(int id, [FromServices] QuestAppService quests, CancellationToken token) =>
        Ok(await quests.GetJournalAsync(id, token));

    [HttpPost("{id:int}/quests/{questId}/complete")]
    [ProducesResponseType<QuestCompletedResponse>(200), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<ActionResult<QuestCompletedResponse>> Complete(int id, string questId,
        [FromServices] QuestAppService quests, CancellationToken token) =>
        await quests.CompleteAsync(id, questId, token);

    [HttpGet("{id:int}/history")]
    [ProducesResponseType<IReadOnlyList<HistoryResponse>>(200), ProducesResponseType(400), ProducesResponseType(404)]
    public async Task<IActionResult> History(int id, [FromServices] ReportingService reports,
        CancellationToken token, [FromQuery, Range(1, 500)] int take = 50) =>
        Ok(await reports.HistoryAsync(id, take, token));

    [HttpGet("{id:int}/analytics")]
    [ProducesResponseType<AnalyticsResponse>(200), ProducesResponseType(404)]
    public async Task<ActionResult<AnalyticsResponse>> Analytics(int id, [FromServices] ReportingService reports,
        CancellationToken token) => await reports.AnalyticsAsync(id, token);
}
