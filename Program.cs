using System.Globalization;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<Inventory>();
var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/inventory", (Inventory inventory) => Results.Ok(inventory.Snapshot()));
app.MapPost("/orders", (OrderRequest request, Inventory inventory) => inventory.Place(request));
app.MapGet("/inventory.csv", (Inventory inventory) =>
{
    var csv = new StringBuilder("sku,name,stock,price\r\n");
    foreach (var item in inventory.Snapshot())
    {
        csv.AppendLine(string.Join(",", item.Sku, Quote(item.Name),
            item.Stock.ToString(CultureInfo.InvariantCulture),
            item.Price.ToString("0.00", CultureInfo.InvariantCulture)));
    }
    return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", "inventory.csv");
});
app.Run();

static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

sealed record Product(string Sku, string Name, int Stock, decimal Price);
sealed record OrderRequest(string? Sku, int Quantity);
sealed class Inventory
{
    private readonly object gate = new();
    private readonly Dictionary<string, Product> products = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BAG-101"] = new("BAG-101", "Canvas tote", 12, 14.50m),
        ["MUG-204"] = new("MUG-204", "Ceramic mug", 24, 9.90m),
        ["NOTE-303"] = new("NOTE-303", "Notebook, A5", 8, 5.25m)
    };
    private int nextOrder = 1;

    public Product[] Snapshot()
    {
        lock (gate) return products.Values.OrderBy(p => p.Sku).ToArray();
    }

    public IResult Place(OrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Sku) || request.Quantity <= 0)
            return Results.BadRequest(new { code = "invalid_order", message = "SKU and positive quantity are required." });
        lock (gate)
        {
            if (!products.TryGetValue(request.Sku.Trim(), out var product))
                return Results.NotFound(new { code = "unknown_sku" });
            if (request.Quantity > product.Stock)
                return Results.Conflict(new { code = "insufficient_stock", available = product.Stock });
            var updated = product with { Stock = product.Stock - request.Quantity };
            products[product.Sku] = updated;
            return Results.Json(new { orderId = nextOrder++, sku = product.Sku,
                quantity = request.Quantity, total = request.Quantity * product.Price,
                remainingStock = updated.Stock }, statusCode: 201);
        }
    }
}
