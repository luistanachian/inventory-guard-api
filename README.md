# Inventory Guard: .NET REST API demonstration

![Demonstration overview](portfolio.png)

An AI-assisted demonstration project with synthetic data only. No real client records, claims or proprietary code. A small ASP.NET Core API for product inventory, validated orders and CSV exports.

## Run
Requirements: .NET 8 SDK and Python 3 (integration check script only). No external NuGet packages or database required.

```bash
dotnet run --urls http://127.0.0.1:5179
```

In another terminal:
```bash
python3 verify.py
```

Run checks against a fresh process; the script intentionally changes stock. It produces verification.json and prints the observed results. Set DEMO_URL to override the port.

## API contract

| Method | Route | Behavior |
|---|---|---|
| GET | /health | Service health |
| GET | /inventory | Sorted stock and price snapshot |
| POST | /orders | Applies one validated inventory reservation; returns 201 |
| GET | /inventory.csv | Current inventory export |

Sample request:
```bash
curl -X POST http://127.0.0.1:5179/orders -H 'Content-Type: application/json' -d '{"sku":"BAG-101","quantity":3}'
```

The API returns 400 for missing SKU/nonpositive quantity, 404 for unknown SKU and 409 for insufficient stock. The in-memory order operation holds a lock around the availability check and decrement to avoid overselling within a single process.

## Limitations
This is an intentionally lightweight concept demonstration, not a production inventory system. Inventory resets on restart; no authentication, durable orders, idempotency, multi-instance concurrency, payment processing or database. A production version would require persistent transactional storage, operational logging/monitoring and authentication/authorization.
