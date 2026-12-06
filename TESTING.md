# Test checklist

Fill in the Result column after running each scenario yourself.

Automated checks run on 2026-12-02 with .NET SDK 10.0.404: both stages build with 0 warnings, the 38 Stage 2
rule checks pass, and scripted playthroughs reached victory in both stages. The tables below are for your
own manual testing.

## Stage 1
| # | Scenario | Steps | Expected | Result |
|---|---|---|---|---|
| 1 | Coin reward | Explore until the number matches | Forest +5, Cave +10 | |
| 2 | Coin penalty | Explore until it does not match | -5 (never below 0) and a reason | |
| 3 | Bonus success and failure | At 25/50/75/100, guess near and far | +20 within 10, otherwise nothing | |
| 4 | Health limits | Use items at 99 and at 100 health | Stops at 100; refused at 100 | |
| 5 | Village fee | Visit with under 5 coins | Entry refused, coins unchanged | |
| 6 | Market pricing | Visit several times | Food 2.00, 1.80 or 2.20 | |
| 7 | Purchases | Buy an affordable and an unaffordable quantity | Receipt, or refusal | |
| 8 | Inventory | Search by name and ID, use an item | Quantity drops by 1 | |
| 9 | Unique IDs | Use up an item, then buy it again | New, higher ID | |
| 10 | Invalid input | Letters in menu, quantity and guess | Message, no crash | |
| 11 | Victory | Reach 50 coins | Treasure message, status, game ends | |
| 12 | Defeat | Reach 0 health | Defeat message, status, game ends | |
| 13 | Tracking | Explore the Forest twice | Turns 2, unique locations 1 | |
| 14 | Exit | Choose 6, answer n then y | Stays, then exits | |

## Stage 2
Run `dotnet run --project QuestHub/Stage2 -- --check` first and note the result here:

| # | Scenario | Expected | Result |
|---|---|---|---|
| 1 | Blank name | Rejected with a message | |
| 2 | Each character type | Warrior -5 damage, Ranger +10% coins, Healer +5 potion | |
| 3 | Equip, replace, unequip | One weapon and one armor at a time | |
| 4 | Fight each enemy | Different attacks, rewards on victory | |
| 5 | Escape and defeat | No rewards; game ends at 0 health | |
| 6 | Ruins riddle, right and wrong | Clue or loot; 10 damage when wrong | |
| 7 | Gate without and with key | Explanation; key consumed and gate opens | |
| 8 | Quest order | Dependent quests stay Locked | |
| 9 | Quest dates | Start and completion dates; `-` when unfinished | |
| 10 | Deadline | Start Q3, advance 4 days: Failed, then restart | |
| 11 | Level up | At 100 XP: level 2, max health +10 | |
| 12 | Duplicate rewards | Completed quest pays once | |
| 13 | Full journey | Clue, key, Tiger, gate, Guardian, treasure | |
| 14 | Week 1 features | Shop, search, bonus pouch and status still work | |

## Stage 3
Run `dotnet test QuestHub/Stage3.Tests` first and note the result here:

| # | Scenario | Expected | Result |
|---|---|---|---|
| 1 | Play a few turns, open menu 9 | Recent events match what you did | |
| 2 | Enemy statistics and group summaries | Totals match a hand count | |
| 3 | Filters | Only matching records | |
| 4 | Quest history report | Unfinished quests show as incomplete | |
| 5 | Deferred execution demo | Counts 2 and 1 | |
| 6 | Export, then read both files back | Files created and displayed | |
| 7 | Export to an invalid folder | Message shown, game continues, log entry written | |
| 8 | Read a missing or edited file | Message, or skipped line count | |
| 9 | Solve more than 3 Ruins riddles in a day | No more rewards until the next day | |
| 10 | Full journey to victory | Report offered at the end | |

## Stage 4
Run `dotnet test QuestHub/Stage4/QuestHub.slnx` first and note the result here:

| # | Scenario | Expected | Result |
|---|---|---|---|
| 1 | Setup on a fresh database | setup.ps1 finishes and applies 2 migrations | |
| 2 | Create a player, quit, run again with the same name | Welcome back, same values | |
| 3 | Buy items, restart | Coins and quantities unchanged | |
| 4 | Complete a quest, restart | Still Completed, same completion date | |
| 5 | Fight an enemy, open Adventure Analytics after a restart | The battle is listed | |
| 6 | Stop MySQL, start the game | Clear message, no crash | |
| 7 | Equip a Treasure Shield and fight | First attack absorbed, shield gone | |
| 8 | API: create, get, inventory, quests, history, analytics | 201 then 200 | |
| 9 | API: quantity 0 / unknown player / claim Q4 early | 400 / 404 / 409 | |
| 10 | sql scripts 01 to 04 | Results match the comments | |
| 11 | dotnet test QuestHub.slnx | 47 unit and 21 integration tests pass | |
| 12 | Reach 50 coins | "STAGE 1 COMPLETE" appears once and the game continues | |
| 13 | Load a finished game, open the journal | Shown read-only; no day can be advanced | |

## Debugging demonstration
1. Set a breakpoint in `Buy` (Stage 1) with F9 and press F5.
2. Buy 2 Food and step with F10.
3. Watch `price`, `total` and `coins` change, and note what you saw.
