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

[Route("api/inquiries")]
[ModuleAccess(Modules.InquiryManagement)]
public class InquiryManagementController : TenantControllerBase
{
    public InquiryManagementController(TenantDbProvider tenants, AuditService audit) : base(tenants, audit) { }

    [HttpGet]
    public async Task<ActionResult<List<InquiryDto>>> GetAll([FromQuery] string? search)
    {
        var db = await GetDbAsync();
        var query = db.Inquiries.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(i => i.Customer.FullName.Contains(s) || i.ServiceRequested.Contains(s)
                                  || i.Status.Contains(s) || i.Description.Contains(s));
        }

        return await query
            .OrderByDescending(i => i.InquiryDate).ThenByDescending(i => i.Id)
            .Select(i => new InquiryDto
            {
                Id = i.Id,
                BranchId = i.BranchId ?? i.Customer.BranchId,
                CustomerId = i.CustomerId,
                CustomerName = i.Customer.FullName,
                ServiceRequested = i.ServiceRequested,
                InquiryDate = i.InquiryDate,
                Description = i.Description,
                Status = i.Status,
                RecordedBy = i.RecordedBy
            })
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<InquiryDto>> Create(InquiryDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == dto.CustomerId);
        if (customer == null) return BadRequest(new { message = "The selected customer does not exist." });
        if (IsEnterpriseTenant && (!customer.BranchId.HasValue || !await db.Branches.AnyAsync(b => b.Id == customer.BranchId && b.IsActive)))
            return BadRequest(new { message = "The customer must belong to an active branch." });

        var entity = new Inquiry
        {
            BranchId = IsEnterpriseTenant ? customer.BranchId : null,
            CustomerId = dto.CustomerId,
            ServiceRequested = dto.ServiceRequested.Trim(),
            InquiryDate = dto.InquiryDate.Date,
            Description = (dto.Description ?? "").Trim(),
            Status = dto.Status,
            RecordedBy = Username,
            CreatedAt = DateTime.Now
        };
        db.Inquiries.Add(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Create", "Inquiry", $"Inquiry #{entity.Id} for {customer.FullName}");

        dto.Id = entity.Id;
        dto.BranchId = entity.BranchId;
        dto.CustomerName = customer.FullName;
        dto.RecordedBy = Username;
        return Ok(dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, InquiryDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var entity = await db.Inquiries.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Inquiry not found." });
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
        entity.ServiceRequested = dto.ServiceRequested.Trim();
        entity.InquiryDate = dto.InquiryDate.Date;
        entity.Description = (dto.Description ?? "").Trim();
        entity.Status = dto.Status;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "Inquiry", $"Inquiry #{id} updated (status: {entity.Status})");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var db = await GetDbAsync();
        var entity = await db.Inquiries.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Inquiry not found." });

        db.Inquiries.Remove(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Delete", "Inquiry", $"Inquiry #{id} deleted");
        return NoContent();
    }


}
