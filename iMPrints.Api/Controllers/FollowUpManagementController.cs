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

[Route("api/followups")]
[ModuleAccess(Modules.FollowUpManagement)]
public class FollowUpManagementController : TenantControllerBase
{
    public FollowUpManagementController(TenantDbProvider tenants, AuditService audit) : base(tenants, audit) { }

    [HttpGet]
    public async Task<ActionResult<List<FollowUpDto>>> GetAll([FromQuery] string? search)
    {
        var db = await GetDbAsync();
        var query = db.FollowUps.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(f => f.Customer.FullName.Contains(s) || f.Subject.Contains(s) || f.Status.Contains(s) || f.Notes.Contains(s));
        }
        // Pending first, then earliest due date.
        return await query.OrderBy(f => f.Status == "Done").ThenBy(f => f.DueDate)
            .Select(f => new FollowUpDto
            {
                Id = f.Id, CustomerId = f.CustomerId, CustomerName = f.Customer.FullName, Subject = f.Subject,
                Notes = f.Notes, DueDate = f.DueDate, Status = f.Status, RecordedBy = f.RecordedBy
            }).ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<FollowUpDto>> Create(FollowUpDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == dto.CustomerId);
        if (customer == null) return BadRequest(new { message = "The selected customer does not exist." });
        if (IsEnterpriseTenant && (!customer.BranchId.HasValue || !await db.Branches.AnyAsync(b => b.Id == customer.BranchId && b.IsActive)))
            return BadRequest(new { message = "The customer must belong to an active branch." });

        var entity = new FollowUp
        {
            BranchId = IsEnterpriseTenant ? customer.BranchId : null,
            CustomerId = dto.CustomerId,
            Subject = dto.Subject.Trim(),
            Notes = (dto.Notes ?? "").Trim(),
            DueDate = dto.DueDate.Date,
            Status = dto.Status,
            RecordedBy = Username
        };
        db.FollowUps.Add(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Create", "Follow-up", $"Follow-up #{entity.Id} for {customer.FullName}, due {entity.DueDate:yyyy-MM-dd}");
        dto.Id = entity.Id;
        dto.CustomerName = customer.FullName;
        return Ok(dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, FollowUpDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var entity = await db.FollowUps.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Follow-up not found." });
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == dto.CustomerId);
        if (customer == null) return BadRequest(new { message = "The selected customer does not exist in your scope." });
        if (IsEnterpriseTenant)
        {
            var previousBranch = entity.BranchId ?? await db.Customers.Where(c => c.Id == entity.CustomerId)
                .Select(c => c.BranchId).SingleOrDefaultAsync();
            if (previousBranch != customer.BranchId)
                return BadRequest(new { message = "Cannot move an existing record to a different branch." });
        }

        entity.CustomerId = dto.CustomerId;
        entity.Subject = dto.Subject.Trim();
        entity.Notes = (dto.Notes ?? "").Trim();
        entity.DueDate = dto.DueDate.Date;
        entity.Status = dto.Status;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "Follow-up", $"Follow-up #{id} updated ({entity.Status})");
        return NoContent();
    }

    [HttpPut("{id:int}/done")]
    public async Task<IActionResult> MarkDone(int id)
    {
        var db = await GetDbAsync();
        var entity = await db.FollowUps.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Follow-up not found." });

        entity.Status = "Done";
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "Follow-up", $"Follow-up #{id} marked as done");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var db = await GetDbAsync();
        var entity = await db.FollowUps.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Follow-up not found." });

        db.FollowUps.Remove(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Delete", "Follow-up", $"Follow-up #{id} deleted");
        return NoContent();
    }


}
