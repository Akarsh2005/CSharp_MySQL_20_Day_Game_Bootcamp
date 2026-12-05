# QuestHub API

Base address `http://localhost:5080`. Interactive version: `/swagger`. Ready-made calls: `requests.http`.

| Method and route | Body | Success | Errors |
|---|---|---|---|
| `POST /api/players` | `name`, `characterType` (Warrior, Ranger, Healer) | 201 player | 400, 409 name taken |
| `GET /api/players/{id}` | | 200 player | 404 |
| `GET /api/players/{id}/inventory` | | 200 list of items | 404 |
| `POST /api/players/{id}/inventory` | `itemName`, `quantity` (1-99) | 200 receipt | 400, 404 unknown item, 409 cannot afford or not for sale |
| `PUT /api/players/{id}/equipment` | `itemName` | 200 list of items | 400, 404, 409 not owned or not equippable |
| `POST /api/players/{id}/explore` | `location`, optional `bonusGuess`, `answer` | 200 result | 400, 404, 409 gate locked or game over |
| `GET /api/players/{id}/quests` | | 200 journal with `canComplete` | 404 |
| `POST /api/players/{id}/quests/{questId}/complete` | | 200 reward | 404, 409 not eligible or already claimed |
| `GET /api/players/{id}/history?take=50` | | 200 events (1-500) | 400, 404 |
| `GET /api/players/{id}/analytics` | | 200 summary | 404 |

Any endpoint can return **500** with only a general message; details are written to the server log.
**204** is not used because every successful call returns something.

## Response shapes
- **Player:** `id, name, characterType, health, maxHealth, coins, level, xp, status, weapon, armor, gateOpen, turns`
- **Item:** `slot, name, category, quantity, equipped`
- **Receipt:** `itemName, quantity, entryFee, itemTotal, coinsLeft`
- **Explore:** `location, number, riddle{a,b,question}, messages[], player`
- **Quest:** `id, title, description, status, rewardCoins, rewardXp, startDate, completionDate, deadline, canComplete`
- **Errors:** standard problem details: `title`, `status`, and `errors` for validation failures

Clients cannot set coins, health or quest status: no request has those fields, and unknown fields give 400.
