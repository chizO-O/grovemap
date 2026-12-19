using iMPrints.Domain.Dtos;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

public partial class PrintOrderManagementController
{
    private const string MissingExtension = "The optional analytics extension is not installed on this tenant.";

    [HttpGet("quotes")]
    public async Task<IActionResult> Quotes()
    {
        var db = await GetDbAsync();
        if (!await QuotationStore.ReadyAsync(db)) return Conflict(new { message = MissingExtension });
        return Ok(await QuotationStore.Headers(db, BranchId).OrderByDescending(q => q.Id).ToListAsync());
    }

    [HttpGet("quotes/{id:int}")]
    public async Task<IActionResult> QuoteLines(int id)
    {
        var db = await GetDbAsync();
        if (!await QuotationStore.ReadyAsync(db)) return Conflict(new { message = MissingExtension });
        if (!await QuotationStore.Headers(db, BranchId).AnyAsync(q => q.Id == id)) return NotFound();
        return Ok(await QuotationStore.LinesAsync(db, id));
    }

    [HttpPost("quotes")]
    public async Task<IActionResult> Issue(PrintOrderDto dto)
    {
        var db = await GetDbAsync();
        if (!await QuotationStore.ReadyAsync(db)) return Conflict(new { message = MissingExtension });
        if (!await ScopeToBranch(db.Customers).AnyAsync(c => c.Id == dto.CustomerId && c.IsActive)) return Forbid();
        if (IsEnterpriseTenant && !await db.Customers.AnyAsync(c => c.Id == dto.CustomerId && c.BranchId.HasValue && db.Branches.Any(b => b.Id == c.BranchId && b.IsActive)))
            return BadRequest(new { message = "The customer must belong to an active branch." });
        var (error, items) = await BuildAsync(db, dto);
        if (error != null) return BadRequest(new { message = error });
        decimal discount = Math.Round(dto.Discount, 2), total = items.Sum(x => x.LineTotal) - discount;
        if (total < 0 || discount < 0 || dto.SyncId == Guid.Empty) return BadRequest(new { message = "Check the draft identifier and discount." });
        int id = await QuotationStore.IssueAsync(db, new(0, dto.CustomerId, "", DateTime.Today, total, null, discount,
            dto.FulfillmentMethod == "Delivery", dto.DeliveryAddress ?? "", dto.Notes ?? ""), dto.SyncId, items);
        await Audit.LogAsync(Username, TenantCode, "Create", "Quotation", $"Quote #{id} issued");
        return Ok(id);
    }

    [HttpPost("quotes/{id:int}/convert")]
    public async Task<ActionResult<PrintOrderDto>> ConvertQuote(int id)
    {
        var db = await GetDbAsync();
        if (!await QuotationStore.ReadyAsync(db)) return Conflict(new { message = MissingExtension });
        var q = await QuotationStore.Headers(db, BranchId).SingleOrDefaultAsync(x => x.Id == id);
        if (q == null) return NotFound();
        if (q.OrderId != null) return Conflict(new { message = "Already converted." });
        var lines = await QuotationStore.LinesAsync(db, id);
        return await CreateCore(new PrintOrderDto
        {
            CustomerId = q.CustomerId,
            OrderDate = DateTime.Today,
            Discount = q.Discount,
            FulfillmentMethod = q.Ship ? "Delivery" : "Pickup",
            DeliveryAddress = q.DeliveryAddress,
            Notes = q.Notes,
            Items = lines.Select(l => new PrintOrderItemDto
            {
                PrintServiceId = l.PrintServiceId,
                Quantity = l.Quantity,
                Specification = l.Specification,
                Width = l.Width,
                Height = l.Height,
                UnitPrice = l.UnitPrice
            }).ToList()
        }, q);
    }

    public record DeliveryInput(DateTime Confirmed, DateTime Promised, DateTime Delivered);

    [HttpPost("{id:int}/delivery")]
    public async Task<IActionResult> Delivery(int id, DeliveryInput dates)
    {
        var db = await GetDbAsync();
        if (!await QuotationStore.ReadyAsync(db)) return Conflict(new { message = MissingExtension });
        var order = await db.PrintOrders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id && (BranchId == null || o.Customer.BranchId == BranchId));
        if (order == null) return NotFound();
        if (order.Status != "Completed" || dates.Confirmed.Date < order.OrderDate.Date || dates.Promised.Date < dates.Confirmed.Date ||
            dates.Delivered.Date < dates.Confirmed.Date || dates.Delivered.Date > DateTime.Today)
            return BadRequest(new { message = "Use a completed order. Check confirmation, promise and actual delivery dates." });
        if (!await QuotationStore.DeliverAsync(db, id, dates.Confirmed.Date, dates.Promised.Date, dates.Delivered.Date))
            return Conflict(new { message = "Delivery already recorded." });
        await Audit.LogAsync(Username, TenantCode, "Delivery", "PrintOrder", $"Order {order.OrderNumber} delivered {dates.Delivered:yyyy-MM-dd}");
        return Ok(id);
    }
}