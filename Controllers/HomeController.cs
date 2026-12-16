
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using DotNetAssignmentApp.Models;
using DotNetAssignmentApp.Data;

namespace DotNetAssignmentApp.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalVendors =
            await _context.Vendors.CountAsync();

        ViewBag.TotalPurchaseOrders =
            await _context.PurchaseOrders.CountAsync();

        ViewBag.OpenPurchaseOrders =
            await _context.PurchaseOrders
                .CountAsync(x => x.Status == "Approved"
                              || x.Status == "Partially Received");

        // Supported currencies
        var currencies = new[]
        {
            "INR", "USD", "EUR", "GBP", "AED", "SGD"
        };

        // Initialize currency-wise Purchase Order totals
        var purchaseOrderTotals = currencies.ToDictionary(
            currency => currency,
            currency => 0m
        );

        var purchaseOrderAmounts = await _context.PurchaseOrders
            .GroupBy(x => x.Currency)
            .Select(group => new
            {
                Currency = group.Key,
                Total = group.Sum(x => x.GrandTotal)
            })
            .ToListAsync();

        foreach (var amount in purchaseOrderAmounts)
        {
            if (purchaseOrderTotals.ContainsKey(amount.Currency))
            {
                purchaseOrderTotals[amount.Currency] = amount.Total;
            }
        }

        ViewBag.PurchaseOrderTotalsByCurrency = purchaseOrderTotals;

        // Get open Purchase Orders
        var openOrders = await _context.PurchaseOrders
            .Where(x => x.Status == "Approved"
                     || x.Status == "Partially Received")
            .Include(x => x.OrderDetails)
            .ThenInclude(x => x.Item)
            .ToListAsync();

        // Initialize currency-wise pending delivery totals
        var pendingDeliveryTotals = currencies.ToDictionary(
            currency => currency,
            currency => 0m
        );

        // Get all relevant Purchase Order Detail IDs
        var orderDetailIds = openOrders
            .SelectMany(order => order.OrderDetails)
            .Select(detail => detail.PurchaseOrderDetailId)
            .ToList();

        // Fetch accepted quantities in one query
        var acceptedQuantities = await _context.GoodsReceiptDetails
            .Where(x => orderDetailIds.Contains(x.PurchaseOrderDetailId))
            .GroupBy(x => x.PurchaseOrderDetailId)
            .Select(group => new
            {
                PurchaseOrderDetailId = group.Key,
                AcceptedQuantity = group.Sum(x => x.AcceptedQuantity)
            })
            .ToDictionaryAsync(
                x => x.PurchaseOrderDetailId,
                x => x.AcceptedQuantity
            );

        // Calculate pending delivery value separately for each currency
        foreach (var order in openOrders)
        {
            if (!pendingDeliveryTotals.ContainsKey(order.Currency))
            {
                continue;
            }

            foreach (var detail in order.OrderDetails)
            {
                acceptedQuantities.TryGetValue(
                    detail.PurchaseOrderDetailId,
                    out var acceptedQuantity
                );

                var pendingQuantity =
                    detail.OrderedQuantity - acceptedQuantity;

                if (pendingQuantity > 0)
                {
                    var pendingSubtotal =
                        pendingQuantity * detail.UnitPrice;

                    var pendingTax =
                        pendingSubtotal * detail.TaxPercentage / 100;

                    pendingDeliveryTotals[order.Currency] +=
                        pendingSubtotal + pendingTax;
                }
            }
        }

        ViewBag.PendingDeliveryByCurrency = pendingDeliveryTotals;

        // Low Stock Items
        ViewBag.LowStockItems =
            await _context.Items
                .CountAsync(x => x.CurrentStock <= x.ReorderLevel);

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ??
                        HttpContext.TraceIdentifier
        });
    }
}
