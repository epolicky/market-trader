# MarketTrader.Backfill

Fills gaps in `stock_history` with one-minute bars from Alpaca's free Basic plan.

## Setup

1. Create a free account at https://alpaca.markets and generate API keys.
2. Put them in `MarketTrader.Backfill/alpaca.local.json`, which Git ignores:

   ```json
   {
     "KeyId": "",
     "SecretKey": ""
   }
   ```

The database connection is read from `MarketTrader/appsettings.Development.json`.

## Use

Run these from the repo folder:

```powershell
dotnet run -c Release --project MarketTrader.Backfill -- status --from 2026-12-01 --to 2026-12-29
dotnet run -c Release --project MarketTrader.Backfill -- compare --from 2026-12-15
dotnet run -c Release --project MarketTrader.Backfill -- run --from 2026-12-09
dotnet run -c Release --project MarketTrader.Backfill -- run --from 2026-12-09 --write
```

- `status` lists missing minutes. It doesn't contact Alpaca.
- `compare` rebuilds a day you already have and shows how far it is from the saved data.
- `run` downloads and reports. Nothing is saved without `--write`.

Only minutes when the service saved almost nothing are filled, and existing rows are never changed. Each
day is saved all at once or not at all, so an interrupted run can simply be repeated. Today is skipped
until 20 minutes after the service's stop time.

## How backfilled rows differ

- `ask_size` and `bid_size` are empty. This is how to recognise a backfilled row.
- `ask_price` and `bid_price` are the minute's closing price, not real quotes.
- `market_cap` is estimated from the nearest saved day.
- `average_volume` is the average of the previous 10 trading days, which matches Robinhood.
- A stock has no row for a minute in which it didn't trade.
