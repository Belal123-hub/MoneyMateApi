# API changelog

## Sync push — `current_savings_goal`

- **`POST /api/sync/push`**: After a successful batch that includes at least one **successful** operation with `resource_type` **`transaction`**, the response may include **`current_savings_goal`** (same JSON shape as **`GET /api/savings_goals/current`**: `id`, `month`, `year`, `target_amount`, `current_saved`).
- The server recomputes **`current_saved`** for the affected UTC calendar month(s) from persisted transactions only (idempotent): **sum(INCOME) − sum(EXPENSE)** on wallets whose type is **`savings`** (case-insensitive); **TRANSFER** transactions are ignored. The previous stored `current_saved` is replaced by this net (it is not “old value + delta”). **`target_amount`** on the monthly row is unchanged when the row already exists.
- Clients should prefer **`current_savings_goal`** on the push response to refresh monthly savings progress without an extra GET when they have just synced transactions.
