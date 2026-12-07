using GrubifyApi.Controllers;
using Microsoft.AspNetCore.Mvc;

var cart = new CartController();
var userId = $"cart-regression-{Guid.NewGuid():N}";
var request = new AddCartItemRequest { FoodItemId = 1, Quantity = 1 };
var expectedQuantity = 0;

// Warm up the controller and collect the baseline after a full GC.
AddItems(1);
var baseline = GC.GetTotalMemory(forceFullCollection: true);

AddItems(12);
var initialGrowth = GC.GetTotalMemory(forceFullCollection: true) - baseline;
if (initialGrowth > 30 * 1024 * 1024)
{
    throw new Exception($"Cart operations retained {initialGrowth} bytes after 12 requests.");
}

AddItems(187);
var totalGrowth = GC.GetTotalMemory(forceFullCollection: true) - baseline;
if (totalGrowth > 30 * 1024 * 1024)
{
    throw new Exception($"Cart operations retained {totalGrowth} bytes after 200 requests.");
}

Console.WriteLine("PASS: 200 cart-add requests preserved cart contents without growing the managed heap by 30 MiB.");

void AddItems(int count)
{
    for (var i = 0; i < count; i++)
    {
        var response = cart.AddItemToCart(userId, request);
        expectedQuantity++;
        if (response.Result is not OkObjectResult { Value: GrubifyApi.Models.Cart result }
            || result.UserId != userId
            || result.Items.Count != 1
            || result.Items[0].Quantity != expectedQuantity)
        {
            throw new Exception($"Cart-add returned an unexpected cart at request {expectedQuantity}.");
        }
    }
}
