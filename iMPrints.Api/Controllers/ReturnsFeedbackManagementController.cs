using iMPrints.Domain.Validation;
using iMPrints.Api.Filters;
using iMPrints.Api.Services;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[Route("api/returnsfeedback")]
[ModuleAccess(Modules.ReturnsFeedbackManagement)]
public class ReturnsFeedbackManagementController : TenantControllerBase
{
    public ReturnsFeedbackManagementController(TenantDbProvider tenants, AuditService audit) : base(tenants, audit) { }

    [HttpGet]
    public async Task<ActionResult<List<ReturnFeedbackDto>>> GetAll([FromQuery] string? search)
    {
        var db = await GetDbAsync();
        var query = db.ReturnFeedbacks.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(r => r.Customer.FullName.Contains(s) || r.Type.Contains(s)
                                  || r.Subject.Contains(s) || r.Status.Contains(s) || r.Details.Contains(s) ||
                                  (r.PrintOrder != null && r.PrintOrder.OrderNumber.Contains(s)));
        }

        var rows = await query
            .OrderByDescending(r => r.DateRecorded).ThenByDescending(r => r.Id)
            .Select(r => new
            {
                Email = r.Customer.Email,
                Record = new ReturnFeedbackDto
                {
                Id = r.Id,
                PrintOrderId = r.PrintOrderId,
                BranchId = r.BranchId ?? r.Customer.BranchId,
                OrderNumber = r.PrintOrder == null ? "" : r.PrintOrder.OrderNumber,
                OrderLinkStatus = r.PrintOrderId == null ? "Order confirmation required" : r.PrintOrder == null || r.PrintOrder.CustomerId != r.CustomerId ||
                    r.PrintOrder.OrderDate.Date > r.DateRecorded.Date ||
                    (r.PrintOrder.BranchId ?? r.PrintOrder.Customer.BranchId) != (r.BranchId ?? r.Customer.BranchId) ? "Invalid link" : r.PrintOrder.Status == "Cancelled" ? "Linked - cancelled later" : "Verified",
                CustomerId = r.CustomerId,
                CustomerName = r.Customer.FullName,
                Type = r.Type,
                Subject = r.Subject,
                Details = r.Details,
                Rating = r.Rating,
                Status = r.Status,
                DateRecorded = r.DateRecorded,
                RecordedBy = r.RecordedBy
                }
            })
            .ToListAsync();
        foreach (var row in rows)
            row.Record.DemoFixtureKind = DemoFeedbackSamples.Identify(row.Record.Type, row.Record.Subject, row.Record.Details, row.Email);
        return rows.Select(row => row.Record).ToList();
    }

    [HttpGet("orders")]
    public async Task<ActionResult<List<FeedbackOrderDto>>> Orders()
    {
        var db = await GetDbAsync();
        return await db.PrintOrders.AsNoTracking().Where(o => o.Status != "Cancelled" ||
            db.ReturnFeedbacks.Any(r => r.PrintOrderId == o.Id))
            .OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id)
            .Select(o => new FeedbackOrderDto { Id = o.Id, CustomerId = o.CustomerId,
                OrderNumber = o.OrderNumber, OrderDate = o.OrderDate, Status = o.Status }).ToListAsync();
    }

    private async Task<PrintOrder?> EligibleOrderAsync(TenantDbContext db, ReturnFeedbackDto dto, int? oldOrderId = null)
    {
        if (!dto.PrintOrderId.HasValue || dto.PrintOrderId <= 0) return null;
        return await db.PrintOrders.FirstOrDefaultAsync(o => o.Id == dto.PrintOrderId &&
            o.CustomerId == dto.CustomerId &&
            (o.Status != "Cancelled" || o.Id == oldOrderId) &&
            o.OrderDate.Date <= dto.DateRecorded.Date &&
            (!IsEnterpriseTenant || ((o.BranchId ?? o.Customer.BranchId) == o.Customer.BranchId &&
                o.Customer.BranchId != null)));
    }

    [HttpPost]
    public async Task<ActionResult<ReturnFeedbackDto>> Create(ReturnFeedbackDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == dto.CustomerId);
        if (customer == null) return BadRequest(new { message = "The selected customer does not exist." });
        if (IsEnterpriseTenant && (!customer.BranchId.HasValue || !await db.Branches.AnyAsync(b => b.Id == customer.BranchId && b.IsActive)))
            return BadRequest(new { message = "The customer must belong to an active branch." });

        var order = await EligibleOrderAsync(db, dto);
        if (order == null) return BadRequest(new { message = "Select a genuine non-cancelled purchase order for this customer and branch, dated on or before the record." });

        var entity = new ReturnFeedback
        {
            BranchId = IsEnterpriseTenant ? customer.BranchId : null,
            CustomerId = dto.CustomerId,
            PrintOrderId = order.Id,
            Type = dto.Type,
            Subject = dto.Subject.Trim(),
            Details = (dto.Details ?? "").Trim(),
            Rating = dto.Type == "Feedback" ? dto.Rating : 0,
            Status = dto.Status,
            DateRecorded = dto.DateRecorded.Date,
            RecordedBy = Username,
            CreatedAt = DateTime.Now
        };
        db.ReturnFeedbacks.Add(entity);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        dto.OrderNumber = order.OrderNumber; dto.PrintOrderId = order.Id; dto.OrderLinkStatus = "Verified"; dto.BranchId = entity.BranchId;
        await Audit.LogAsync(Username, TenantCode, "Create", dto.Type, $"{dto.Type} #{entity.Id} from {customer.FullName}; purchase order {order.OrderNumber}");

        dto.Id = entity.Id;
        dto.CustomerName = customer.FullName;
        dto.RecordedBy = Username;
        return Ok(dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ReturnFeedbackDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var entity = await db.ReturnFeedbacks.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Record not found." });
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == dto.CustomerId);
        if (customer == null) return BadRequest(new { message = "The selected customer does not exist in your scope." });
        if (IsEnterpriseTenant)
        {
            var previousBranch = entity.BranchId ?? await db.Customers.Where(c => c.Id == entity.CustomerId)
                .Select(c => c.BranchId).SingleOrDefaultAsync();
            if (previousBranch != customer.BranchId)
                return BadRequest(new { message = "Cannot move an existing record to a different branch." });
        }

        if (entity.CustomerId != dto.CustomerId || (entity.PrintOrderId.HasValue && entity.PrintOrderId != dto.PrintOrderId))
            return BadRequest(new { message = "The customer and verified purchase order cannot be changed." });
        var order = await EligibleOrderAsync(db, dto, entity.PrintOrderId);
        if (order == null) return BadRequest(new { message = "Select a genuine non-cancelled purchase order for this customer and branch, dated on or before the record." });
        if (IsEnterpriseTenant && (!customer.BranchId.HasValue || !await db.Branches.AnyAsync(b => b.Id == customer.BranchId && b.IsActive)))
            return BadRequest(new { message = "The customer must belong to an active branch." });
        entity.PrintOrderId = order.Id;
        entity.BranchId = IsEnterpriseTenant ? customer.BranchId : null;
        entity.CustomerId = dto.CustomerId;
        entity.Type = dto.Type;
        entity.Subject = dto.Subject.Trim();
        entity.Details = (dto.Details ?? "").Trim();
        entity.Rating = dto.Type == "Feedback" ? dto.Rating : 0;
        entity.Status = dto.Status;
        entity.DateRecorded = dto.DateRecorded.Date;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", entity.Type, $"{entity.Type} #{id} updated (status: {entity.Status}; purchase order {order.OrderNumber})");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var db = await GetDbAsync();
        var entity = await db.ReturnFeedbacks.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Record not found." });

        db.ReturnFeedbacks.Remove(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Delete", entity.Type, $"{entity.Type} #{id} deleted");
        return NoContent();
    }


}
