"""Integration checks against the actual ASP.NET application; start a fresh process first."""
import csv
import io
import json
import os
import urllib.request
import urllib.error
from concurrent.futures import ThreadPoolExecutor

base = os.environ.get("DEMO_URL", "http://127.0.0.1:5179")
results = []

def call(path, body=None):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(base + path, data=data, headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=5) as response:
            raw = response.read()
            return response.status, raw.decode() if path.endswith(".csv") else json.loads(raw)
    except urllib.error.HTTPError as e:
        return e.code, json.loads(e.read())

def check(label, test, observed):
    assert test, (label, observed)
    print("PASS", label, observed)
    results.append({"test":label,"observed": observed})

status, body = call("/health")
check("Health", status == 200 and body["status"] == "ok", body)
status, body = call("/inventory")
check("Seed inventory", status == 200 and len(body) == 3, {"products": len(body)})
status, body = call("/orders", {"sku": "BAG-101", "quantity": 3})
check("Order accepted", status == 201 and body["total"] == 43.5 and body["remainingStock"] == 9, body)
status, body = call("/orders", {"sku": "BAG-101", "quantity": 10})
check("Oversell blocked", status == 409 and body["available"] == 9, body)
status, body = call("/orders", {"sku": "MISSING", "quantity": 1})
check("Unknown SKU", status == 404 and body["code"] == "unknown_sku", body)
status, body = call("/orders", {"sku": "BAG-101", "quantity": 0})
check("Invalid quantity", status == 400 and body["code"] == "invalid_order", {"httpStatus":status,"code":body["code"]})
with ThreadPoolExecutor(max_workers=4) as pool:
    concurrent = list(pool.map(lambda _: call("/orders", {"sku": "NOTE-303", "quantity": 3})[0], range(4)))
check("Atomic stock update", sorted(concurrent) == [201,201,409,409], {"statuses": sorted(concurrent)})
status, raw = call("/inventory.csv")
rows = list(csv.DictReader(io.StringIO(raw)))
check("CSV export", status == 200 and len(rows)==3 and rows[-1]["stock"]=="2" and rows[-1]["name"]=="Notebook, A5" and rows[0]["stock"]=="9", {"rows": rows})
print(f"{len(results)} checks passed")
with open("verification.json", "w", encoding="utf-8") as f:
    json.dump(results, f, indent=2)
