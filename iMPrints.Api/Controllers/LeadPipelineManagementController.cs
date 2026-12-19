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

[Route("api/leads")]
[ModuleAccess(Modules.LeadPipelineManagement)]
public class LeadPipelineManagementController : TenantControllerBase
{
    public LeadPipelineManagementController(TenantDbProvider tenants, AuditService audit) : base(tenants, audit) { }

    [HttpGet]
    public async Task<ActionResult<List<LeadDto>>> GetAll([FromQuery] string? search)
    {
        var db = await GetDbAsync();
        var query = db.Leads.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(l => l.FullName.Contains(s) || l.Contact.Contains(s) || l.Stage.Contains(s)
                                  || l.Source.Contains(s) || l.ServiceInterest.Contains(s));
        }
        return await query.OrderByDescending(l => l.DateAdded)
            .Select(l => new LeadDto
            {
                Id = l.Id, BranchId = l.BranchId, FullName = l.FullName, Contact = l.Contact, ServiceInterest = l.ServiceInterest,
                Source = l.Source, Stage = l.Stage, Notes = l.Notes, DateAdded = l.DateAdded, RecordedBy = l.RecordedBy
            }).ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<LeadDto>> Create(LeadDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var selectedBranch = BranchId ?? dto.BranchId;
        if ((IsEnterpriseTenant != selectedBranch.HasValue) ||
            (BranchId.HasValue && dto.BranchId.HasValue && dto.BranchId != BranchId) ||
            (selectedBranch.HasValue && !await db.Branches.AnyAsync(b => b.Id == selectedBranch && b.IsActive)))
            return BadRequest(new { message = "Select a valid branch within your authorized scope." });

        var entity = new Lead
        {
            BranchId = selectedBranch,
            FullName = dto.FullName.Trim(),
            Contact = (dto.Contact ?? "").Trim(),
            ServiceInterest = dto.ServiceInterest,
            Source = dto.Source,
            Stage = dto.Stage,
            Notes = (dto.Notes ?? "").Trim(),
            DateAdded = DateTime.Now,
            RecordedBy = Username
        };
        db.Leads.Add(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Create", "Lead", $"Lead #{entity.Id} {entity.FullName} ({entity.Stage})");
        dto.Id = entity.Id;
        dto.BranchId = entity.BranchId;
        return Ok(dto);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, LeadDto dto)
    {
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var entity = await db.Leads.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Lead not found." });
        if (dto.BranchId.HasValue && dto.BranchId != entity.BranchId)
        {
            if (!IsEnterpriseTenant || Role != Roles.AdminOwner || entity.BranchId.HasValue ||
                !await db.Branches.AnyAsync(b => b.Id == dto.BranchId && b.IsActive))
                return BadRequest(new { message = "Branch reassignment is not allowed here. Only the owner can assign an unassigned record." });
            entity.BranchId = dto.BranchId;
        }


        string oldStage = entity.Stage;
        entity.FullName = dto.FullName.Trim();
        entity.Contact = (dto.Contact ?? "").Trim();
        entity.ServiceInterest = dto.ServiceInterest;
        entity.Source = dto.Source;
        entity.Stage = dto.Stage;
        entity.Notes = (dto.Notes ?? "").Trim();
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "Lead", $"Lead #{id} stage {oldStage} -> {entity.Stage}");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var db = await GetDbAsync();
        var entity = await db.Leads.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Lead not found." });

        db.Leads.Remove(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Delete", "Lead", $"Lead #{id} {entity.FullName} deleted");
        return NoContent();
    }


}
