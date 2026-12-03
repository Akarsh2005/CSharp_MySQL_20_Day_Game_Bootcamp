# Debugging demonstration (Week 3)

## Failure 1: a bug, diagnosed and corrected (`Week3/Day3`)

**Trigger:** `dotnet run --project Week3/Day3` asks the shop for the price of `Map`, which it does not sell.

**Stack trace (top line):**
```
at System.Collections.Generic.Dictionary`2.get_Item(TKey key)
```

**Reading it**
1. The exception type is `KeyNotFoundException`: a key was missing.
2. `get_Item` is what runs for `shop[item]`.
3. The next place to look is the first line of your own code, which is `PriceBroken`.

**Correction:** `PriceFixed` uses `TryGetValue`, so a missing item is an ordinary result and nothing is thrown.

## Failure 2: an export that cannot succeed (`QuestHub/Stage3`)

**Trigger**
1. `dotnet run --project QuestHub/Stage3`
2. Choose 10, then 1, and press Enter to export to `reports`.
3. Choose 10, then 1 again, and enter `reports/adventure-history.csv` as the folder. That is a file, not a folder.

**Player sees:** `Export failed. Check the path and your permissions.` The game carries on.

**Log (`logs/questhub.log`), shortened**
```
Export to 'reports/adventure-history.csv\adventure-history.csv'
System.IO.IOException: Cannot create '...\reports\adventure-history.csv' because a file or directory
with the same name already exists.
   at System.IO.FileSystem.CreateDirectory(String fullPath, Byte[] securityDescriptor)
   at System.IO.Directory.CreateDirectory(String path)
   at QuestHub.Services.FileService.ExportAsync(String path, IEnumerable`1 lines) in ...\Services\Files.cs
```

**Reading it:** the log names the operation, the exception says why, and the first line of our own code is
`FileService.ExportAsync`, where `Directory.CreateDirectory` was called.

**Correction:** enter a folder name. The code already catches this and reports it instead of crashing.

## Practise with the debugger
Set a breakpoint in `PriceBroken`, press F5, and inspect `item` and `shop` before the exception is thrown.
