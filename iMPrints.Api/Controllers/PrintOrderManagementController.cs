using iMPrints.Domain.Validation;
using iMPrints.Api.Filters;
using iMPrints.Api.Services;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Pricing;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

/// <summary>
/// MAIN TRANSACTION: Printing Services.
/// Order -> specifications -> pricing -> production -> payment -> completion/delivery.
/// Prices and totals are always recomputed here; the client's numbers are never trusted.
/// </summary>
[Route("api/printorders")]
[ModuleAccess(Modules.PrintOrderManagement)]
public partial class PrintOrderManagementController : TenantControllerBase
{
    public PrintOrderManagementController(TenantDbProvider tenants, AuditService audit) : base(tenants, audit) { }

    // ---------- Price list ----------
    [HttpGet("services")]
    public async Task<ActionResult<List<PrintServiceDto>>> GetServices()
    {
        var db = await GetDbAsync();
        return await db.PrintServices.AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Category).ThenBy(s => s.Name)
            .Select(s => new PrintServiceDto
            {
                Id = s.Id, Name = s.Name, Category = s.Category,
                PricingMethod = s.PricingMethod, UnitLabel = s.UnitLabel, UnitPrice = s.UnitPrice
            })
            .ToListAsync();
    }

    // ---------- List / detail ----------
    [HttpGet]
    public async Task<ActionResult<List<PrintOrderSummaryDto>>> GetAll([FromQuery] string? search, [FromQuery] string? status)
    {
        var db = await GetDbAsync();
        var query = db.PrintOrders.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && status != "All")
            query = query.Where(o => o.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(o => o.OrderNumber.Contains(s) || o.Customer.FullName.Contains(s)
                                  || o.Status.Contains(s) || o.PaymentStatus.Contains(s));
        }

        return await query
            .OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id)
            .Select(o => new PrintOrderSummaryDto
            {
                Id = o.Id, BranchId = o.BranchId ?? o.Customer.BranchId, OrderNumber = o.OrderNumber, CustomerId = o.CustomerId,
                CustomerName = o.Customer.FullName, OrderDate = o.OrderDate, DueDate = o.DueDate,
                Status = o.Status, PaymentStatus = o.PaymentStatus,
                TotalAmount = o.TotalAmount, AmountPaid = o.AmountPaid, RecordedBy = o.RecordedBy
            })
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PrintOrderDto>> GetById(int id)
    {
        var db = await GetDbAsync();
        var order = await LoadAsync(db, id, track: false);
        if (order == null) return NotFound(new { message = "Print order not found." });
        return ToDto(order);
    }

    // ---------- Create ----------
    [HttpPost]
    public async Task<ActionResult<PrintOrderDto>> Create(PrintOrderDto dto) => await CreateCore(dto,null);

    private async Task<ActionResult<PrintOrderDto>> CreateCore(PrintOrderDto dto,QuotationStore.Header? quote)
    {
        var db = await GetDbAsync();

        // Idempotent: the same SyncId never creates a second order (needed later for offline sync).
        if (dto.SyncId != Guid.Empty)
        {
            var existing = await db.PrintOrders.AsNoTracking().FirstOrDefaultAsync(o => o.SyncId == dto.SyncId);
            if (existing != null)
            {
                var again = await LoadAsync(db, existing.Id, track: false);
                if (again == null) return NotFound();
                return ToDto(again);
            }
            if (await db.PrintOrders.IgnoreQueryFilters().AnyAsync(o => o.SyncId == dto.SyncId))
                return Conflict(new { message = "The draft identifier is already in use." });
        }

        var (error, items) = await BuildAsync(db, dto);
        if (error != null) return BadRequest(new { message = error });

        var subtotal = items.Sum(i => i.LineTotal);
        var discount = Math.Round(dto.Discount, 2);
        if (discount < 0 || discount > subtotal)
            return BadRequest(new { message = "Discount must be between 0 and the subtotal." });

        if(quote!=null && (subtotal-discount!=quote.Amount || items.Where((item,i)=>item.UnitPrice!=dto.Items[i].UnitPrice).Any()))
            return Conflict(new{message="Service pricing has changed. Issue a fresh quotation."});
        var customerBranch = await db.Customers.Where(c => c.Id == dto.CustomerId)
            .Select(c => c.BranchId).SingleOrDefaultAsync();
        if ((dto.BranchId.HasValue && (!IsEnterpriseTenant || dto.BranchId != customerBranch)) ||
            IsEnterpriseTenant && (!customerBranch.HasValue || !await db.Branches.AnyAsync(b => b.Id == customerBranch && b.IsActive)))
            return BadRequest(new { message = "The customer must belong to an active branch." });
        var now = DateTime.Now;
        var order = new PrintOrder
        {
            SyncId = dto.SyncId == Guid.Empty ? Guid.NewGuid() : dto.SyncId,
            OrderNumber = $"TMP-{Guid.NewGuid().ToString("N")[..12]}",
            BranchId = IsEnterpriseTenant ? customerBranch : null,
            CustomerId = dto.CustomerId,
            OrderDate = dto.OrderDate.Date,
            DueDate = dto.DueDate?.Date,
            FulfillmentMethod = dto.FulfillmentMethod,
            DeliveryAddress = (dto.DeliveryAddress ?? "").Trim(),
            Notes = (dto.Notes ?? "").Trim(),
            Status = "Pending",
            PaymentStatus = "Unpaid",
            Subtotal = subtotal,
            Discount = discount,
            TotalAmount = subtotal - discount,
            AmountPaid = 0m,
            RecordedBy = Username,
            CreatedAt = now,
            UpdatedAt = now,
            Items = items
        };

        await using var tx = await db.Database.BeginTransactionAsync();
        db.PrintOrders.Add(order);
        await db.SaveChangesAsync();
        order.OrderNumber = $"PO-{order.OrderDate:yyyyMMdd}-{order.Id:D5}";
        await db.SaveChangesAsync();
        if(quote!=null && !await QuotationStore.LinkAsync(db,quote.Id,order.Id))
            return Conflict(new{message="The quotation has already been converted."});
        await tx.CommitAsync();

        await Audit.LogAsync(Username, TenantCode, "Create", "PrintOrder",
            $"Order {order.OrderNumber} created, total {order.TotalAmount:N2}");

        var saved = await LoadAsync(db, order.Id, track: false);
        return ToDto(saved!);
    }

    // ---------- Update (only while Pending) ----------
    [HttpPut("{id:int}")]
    public async Task<ActionResult<PrintOrderDto>> Update(int id, PrintOrderDto dto)
    {
        var db = await GetDbAsync();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var order = await LoadAsync(db, id, track: true);
        if (order == null) return NotFound(new { message = "Print order not found." });
        if (order.Status != "Pending")
            return BadRequest(new { message = "Only orders that are still Pending can be edited." });

        if ((order.CustomerId != dto.CustomerId || order.OrderDate.Date != dto.OrderDate.Date) &&
            await db.ReturnFeedbacks.IgnoreQueryFilters().AnyAsync(r => r.PrintOrderId == id))
            return BadRequest(new { message = "Cannot change customer or order date while linked feedback exists." });

        var (error, items) = await BuildAsync(db, dto);
        if (error != null) return BadRequest(new { message = error });

        var subtotal = items.Sum(i => i.LineTotal);
        var discount = Math.Round(dto.Discount, 2);
        if (discount < 0 || discount > subtotal)
            return BadRequest(new { message = "Discount must be between 0 and the subtotal." });
        if (subtotal - discount < order.AmountPaid)
            return BadRequest(new { message = "The new total cannot be lower than the amount already paid." });

        if (IsEnterpriseTenant)
        {
            var customerBranch = await db.Customers.Where(c => c.Id == dto.CustomerId)
                .Select(c => c.BranchId).SingleOrDefaultAsync();
            if ((order.BranchId ?? order.Customer.BranchId) != customerBranch)
                return BadRequest(new { message = "Cannot move an existing order to a different branch." });
        }
        db.PrintOrderItems.RemoveRange(order.Items);
        order.Items = items;
        order.CustomerId = dto.CustomerId;
        order.OrderDate = dto.OrderDate.Date;
        order.DueDate = dto.DueDate?.Date;
        order.FulfillmentMethod = dto.FulfillmentMethod;
        order.DeliveryAddress = (dto.DeliveryAddress ?? "").Trim();
        order.Notes = (dto.Notes ?? "").Trim();
        order.Subtotal = subtotal;
        order.Discount = discount;
        order.TotalAmount = subtotal - discount;
        order.PaymentStatus = PrintPricing.PaymentStatusFor(order.TotalAmount, order.AmountPaid);
        order.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "PrintOrder",
            $"Order {order.OrderNumber} updated, total {order.TotalAmount:N2}");

        var saved = await LoadAsync(db, id, track: false);
        return ToDto(saved!);
    }

    // ---------- Workflow: change status ----------
    [HttpPost("{id:int}/status")]
    public async Task<ActionResult<PrintOrderDto>> ChangeStatus(int id, StatusChangeDto dto)
    {
        var db = await GetDbAsync();
        var order = await LoadAsync(db, id, track: true);
        if (order == null) return NotFound(new { message = "Print order not found." });

        if (!PrintPricing.NextStatuses(order.Status).Contains(dto.Status))
            return BadRequest(new { message = $"An order that is '{order.Status}' cannot be changed to '{dto.Status}'." });

        if (dto.Status == "Completed" && order.AmountPaid < order.TotalAmount)
            return BadRequest(new { message = "The order must be fully paid before it can be completed." });

        if (dto.Status == "Cancelled" && order.AmountPaid > 0)
            return BadRequest(new { message = "This order already has payments. Refund them before cancelling." });

        var old = order.Status;
        order.Status = dto.Status;
        order.UpdatedAt = DateTime.Now;
        if (dto.Status == "Completed") order.CompletedAt = DateTime.Now;

        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "PrintOrder",
            $"Order {order.OrderNumber}: {old} -> {order.Status}");

        var saved = await LoadAsync(db, id, track: false);
        return ToDto(saved!);
    }

    // ---------- Payments ----------
    [HttpPost("{id:int}/payments")]
    public async Task<ActionResult<PrintOrderDto>> AddPayment(int id, PaymentDto dto)
    {
        var db = await GetDbAsync();
        var order = await LoadAsync(db, id, track: true);
        if (order == null) return NotFound(new { message = "Print order not found." });

        if (order.Status == "Cancelled")
            return BadRequest(new { message = "Payments cannot be recorded on a cancelled order." });
        if (!Lookups.PaymentMethods.Contains(dto.Method))
            return BadRequest(new { message = "Please select a valid payment method." });

        var amount = Math.Round(dto.Amount, 2);
        var balance = order.TotalAmount - order.AmountPaid;
        if (amount <= 0) return BadRequest(new { message = "Payment amount must be greater than zero." });
        if (amount > balance)
            return BadRequest(new { message = $"Payment is more than the remaining balance ({balance:N2})." });
        if ((dto.ReferenceNo ?? "").Length > 100)
            return BadRequest(new { message = "Reference number is too long (max 100 characters)." });

        order.Payments.Add(new Payment
        {
            SyncId = Guid.NewGuid(),
            PaymentDate = DateTime.Now,
            Amount = amount,
            Method = dto.Method,
            ReferenceNo = (dto.ReferenceNo ?? "").Trim(),
            ReceivedBy = Username
        });
        order.AmountPaid += amount;
        order.PaymentStatus = PrintPricing.PaymentStatusFor(order.TotalAmount, order.AmountPaid);
        order.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Create", "Payment",
            $"{amount:N2} ({dto.Method}) received for order {order.OrderNumber}");

        var saved = await LoadAsync(db, id, track: false);
        return ToDto(saved!);
    }

    // ---------- Delete (Manager / Admin only, never after money or production) ----------
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (Role == Roles.Staff)
            return StatusCode(403, new { message = "Staff cannot delete orders. Cancel the order instead." });

        var db = await GetDbAsync();
        var order = await db.PrintOrders.FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound(new { message = "Print order not found." });
        if (await db.ReturnFeedbacks.IgnoreQueryFilters().AnyAsync(r => r.PrintOrderId == id))
            return BadRequest(new { message = "Cannot delete a purchase order with linked feedback." });
        if (order.Status != "Pending" && order.Status != "Cancelled")
            return BadRequest(new { message = "Only Pending or Cancelled orders can be deleted." });
        if (order.AmountPaid > 0)
            return BadRequest(new { message = "This order has payments and cannot be deleted." });

        if (await QuotationStore.ReadyAsync(db) && await QuotationStore.Headers(db, null).AnyAsync(q => q.OrderId == id))
            return BadRequest(new { message = "This order was converted from a quotation and cannot be deleted." });

        db.PrintOrders.Remove(order);   // items cascade
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Delete", "PrintOrder", $"Order {order.OrderNumber} deleted");
        return NoContent();
    }

    // ---------- Helpers ----------
    private static Task<PrintOrder?> LoadAsync(TenantDbContext db, int id, bool track)
    {
        var q = db.PrintOrders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .Include(o => o.Payments)
            .AsQueryable();
        if (!track) q = q.AsNoTracking();
        return q.FirstOrDefaultAsync(o => o.Id == id);
    }

    /// <summary>Validates the header, then builds items with SERVER-side prices.</summary>
    private static async Task<(string? Error, List<PrintOrderItem> Items)> BuildAsync(TenantDbContext db, PrintOrderDto dto)
    {
        var none = new List<PrintOrderItem>();

        if (!CrmInputValidation.ValidDate(dto.OrderDate) || (dto.DueDate.HasValue && !CrmInputValidation.ValidDate(dto.DueDate.Value)))
            return ("Choose valid order and due dates.", none);
        if (dto.CustomerId <= 0) return ("Please select a customer.", none);
        if (!await db.Customers.AnyAsync(c => c.Id == dto.CustomerId))
            return ("The selected customer does not exist.", none);
        if (!Lookups.FulfillmentMethods.Contains(dto.FulfillmentMethod))
            return ("Please select Pickup or Delivery.", none);
        if (dto.FulfillmentMethod == "Delivery" && string.IsNullOrWhiteSpace(dto.DeliveryAddress))
            return ("A delivery address is required for delivery orders.", none);
        if ((dto.DeliveryAddress ?? "").Length > 250) return ("Delivery address is too long (max 250 characters).", none);
        if ((dto.Notes ?? "").Length > 1000) return ("Notes are too long (max 1000 characters).", none);
        if (dto.DueDate.HasValue && dto.DueDate.Value.Date < dto.OrderDate.Date)
            return ("The due date cannot be earlier than the order date.", none);

        if (dto.Items == null || dto.Items.Count == 0) return ("Add at least one item to the order.", none);
        if (dto.Items.Any(i => i == null)) return ("An order item is missing.", none);
        if (dto.Items.Count > 50) return ("An order can have at most 50 items.", none);

        var ids = dto.Items.Select(i => i.PrintServiceId).Distinct().ToList();
        var services = await db.PrintServices.Where(s => ids.Contains(s.Id)).ToDictionaryAsync(s => s.Id);

        var result = new List<PrintOrderItem>();
        foreach (var line in dto.Items)
        {
            if (!services.TryGetValue(line.PrintServiceId, out var svc) || !svc.IsActive)
                return ("One of the selected services is not available.", none);
            if (line.Quantity < 1 || line.Quantity > 100000)
                return ($"Quantity for {svc.Name} must be between 1 and 100,000.", none);
            if ((line.Specification ?? "").Length > 500)
                return ($"Specification for {svc.Name} is too long (max 500 characters).", none);

            decimal? w = null, h = null;
            if (svc.PricingMethod == Lookups.PricingPerSqFt)
            {
                // Missing values are invalid; validate non-null locals before calculating the price.
                if (line.Width is not decimal width || line.Height is not decimal height || width <= 0m || height <= 0m)
                    return ($"{svc.Name} needs a width and height greater than zero.", none);
                if (!CrmInputValidation.ValidAmount(width) || !CrmInputValidation.ValidAmount(height))
                    return ($"Width and height for {svc.Name} must fit the database precision (up to two decimal places).", none);
                w = width; h = height;
            }

            decimal total;
            try { total = PrintPricing.LineTotal(svc.PricingMethod, line.Quantity, w, h, svc.UnitPrice); }
            catch (OverflowException) { return ($"The amount for {svc.Name} is too large.", none); }
            if (!CrmInputValidation.ValidAmount(total)) return ($"The amount for {svc.Name} is too large.", none);
            result.Add(new PrintOrderItem
            {
                PrintServiceId = svc.Id,
                ServiceName = svc.Name,
                Specification = (line.Specification ?? "").Trim(),
                Quantity = line.Quantity,
                Width = w,
                Height = h,
                UnitPrice = svc.UnitPrice,
                LineTotal = total
            });
        }
        if (!CrmInputValidation.ValidAmount(result.Sum(i => i.LineTotal))) return ("The order subtotal is too large.", none);
        return (null, result);
    }

    private static PrintOrderDto ToDto(PrintOrder o) => new()
    {
        Id = o.Id, BranchId = o.BranchId ?? o.Customer?.BranchId, SyncId = o.SyncId, OrderNumber = o.OrderNumber,
        CustomerId = o.CustomerId, CustomerName = o.Customer?.FullName ?? "",
        OrderDate = o.OrderDate, DueDate = o.DueDate,
        FulfillmentMethod = o.FulfillmentMethod, DeliveryAddress = o.DeliveryAddress, Notes = o.Notes,
        Status = o.Status, PaymentStatus = o.PaymentStatus,
        Subtotal = o.Subtotal, Discount = o.Discount, TotalAmount = o.TotalAmount, AmountPaid = o.AmountPaid,
        CompletedAt = o.CompletedAt, RecordedBy = o.RecordedBy,
        Items = o.Items.OrderBy(i => i.Id).Select(i => new PrintOrderItemDto
        {
            Id = i.Id, PrintServiceId = i.PrintServiceId, ServiceName = i.ServiceName,
            Specification = i.Specification, Quantity = i.Quantity, Width = i.Width, Height = i.Height,
            UnitPrice = i.UnitPrice, LineTotal = i.LineTotal
        }).ToList(),
        Payments = o.Payments.OrderBy(p => p.Id).Select(p => new PaymentDto
        {
            Id = p.Id, PaymentDate = p.PaymentDate, Amount = p.Amount,
            Method = p.Method, ReferenceNo = p.ReferenceNo, ReceivedBy = p.ReceivedBy
        }).ToList()
    };
}
