using iMPrints.Domain.Validation;
using iMPrints.Api.Filters;
using iMPrints.Api.Services;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[Route("api/equipment")]
public class EquipmentManagementController : TenantControllerBase
{
    public EquipmentManagementController(TenantDbProvider tenants, AuditService audit, ITenantDbContextFactory factory)
        : base(tenants, audit, factory) { }

    [HttpGet]
    [ModuleAccess(Modules.EquipmentManagement)]
    public async Task<ActionResult<List<EquipmentDto>>> GetAll([FromQuery] string? search)
    {
        var db = await GetDbAsync();
        var query = db.Equipment.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.EquipmentCode.Contains(term) || e.Name.Contains(term) || e.Type.Contains(term) || e.Model.Contains(term) || e.Status.Contains(term));
        }
        return await query.OrderBy(e => e.Name)
            .Select(e => new EquipmentDto
            {
                Id = e.Id, BranchId = e.BranchId,
                EquipmentCode = e.EquipmentCode,
                Name = e.Name,
                Type = e.Type,
                Model = e.Model,
                Status = e.Status,
                NextMaintenanceDue = e.NextMaintenanceDue
            }).ToListAsync();
    }

    [HttpPost]
    [ModuleAccess(Modules.EquipmentManagement)]
    public async Task<ActionResult<EquipmentDto>> Create([FromBody] EquipmentDto dto)
    {
        if (RoleAccess.IsReadOnly(Role, Modules.EquipmentManagement)) return Forbid();
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var code = dto.EquipmentCode.Trim();
        if (await db.Equipment.IgnoreQueryFilters().AnyAsync(e => e.EquipmentCode == code))
            return BadRequest(new { message = "Equipment code already exists." });

        var selectedBranch = BranchId ?? dto.BranchId;
        if ((IsEnterpriseTenant != selectedBranch.HasValue) ||
            (BranchId.HasValue && dto.BranchId.HasValue && dto.BranchId != BranchId) ||
            (selectedBranch.HasValue && !await db.Branches.AnyAsync(b => b.Id == selectedBranch && b.IsActive)))
            return BadRequest(new { message = "Select a valid branch within your authorized scope." });

        var entity = new Equipment
        {
            BranchId = selectedBranch,
            SyncId = Guid.NewGuid(),
            EquipmentCode = code,
            Name = dto.Name.Trim(),
            Type = string.IsNullOrWhiteSpace(dto.Type) ? "Printer" : dto.Type.Trim(),
            Model = (dto.Model ?? string.Empty).Trim(),
            Status = string.IsNullOrWhiteSpace(dto.Status) ? "Operational" : dto.Status.Trim(),
            NextMaintenanceDue = dto.NextMaintenanceDue,
            UpdatedAt = DateTime.UtcNow
        };
        db.Equipment.Add(entity);
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, "Create", "Equipment", $"{entity.EquipmentCode} - {entity.Name}");

        dto.Id = entity.Id;
        dto.BranchId = entity.BranchId;
        dto.EquipmentCode = entity.EquipmentCode;
        dto.Name = entity.Name;
        dto.Type = entity.Type;
        dto.Model = entity.Model;
        dto.Status = entity.Status;
        return Created($"/api/equipment/{entity.Id}", dto);
    }

    [HttpPut("{id:int}")]
    [ModuleAccess(Modules.EquipmentManagement)]
    public async Task<IActionResult> Update(int id, [FromBody] EquipmentDto dto)
    {
        if (RoleAccess.IsReadOnly(Role, Modules.EquipmentManagement)) return Forbid();
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var entity = await db.Equipment.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Equipment not found." });
        if (dto.BranchId.HasValue && dto.BranchId != entity.BranchId)
        {
            if (!IsEnterpriseTenant || Role != Roles.AdminOwner || entity.BranchId.HasValue ||
                !await db.Branches.AnyAsync(b => b.Id == dto.BranchId && b.IsActive))
                return BadRequest(new { message = "Branch reassignment is not allowed here. Only the owner can assign an unassigned record." });
            entity.BranchId = dto.BranchId;
        }


        var code = dto.EquipmentCode.Trim();
        if (await db.Equipment.IgnoreQueryFilters().AnyAsync(e => e.Id != id && e.EquipmentCode == code))
            return BadRequest(new { message = "Equipment code already exists." });

        entity.EquipmentCode = code;
        entity.Name = dto.Name.Trim();
        entity.Type = string.IsNullOrWhiteSpace(dto.Type) ? "Printer" : dto.Type.Trim();
        entity.Model = (dto.Model ?? string.Empty).Trim();
        entity.Status = string.IsNullOrWhiteSpace(dto.Status) ? "Operational" : dto.Status.Trim();
        entity.NextMaintenanceDue = dto.NextMaintenanceDue;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, "Update", "Equipment", $"{entity.EquipmentCode} - {entity.Name}");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ModuleAccess(Modules.EquipmentManagement)]
    public async Task<IActionResult> Delete(int id)
    {
        if (RoleAccess.IsReadOnly(Role, Modules.EquipmentManagement)) return Forbid();
        var db = await GetDbAsync();
        var entity = await db.Equipment.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Equipment not found." });

        // Maintenance history and print jobs reference equipment with Restrict, so deleting
        // would corrupt the audit trail. Retire it by changing its status instead.
        bool inUse = await db.MaintenanceRecords.AnyAsync(m => m.EquipmentId == id)
                  || await db.PrintJobs.AnyAsync(j => j.EquipmentId == id);
        if (inUse)
            return BadRequest(new
            {
                message = "This equipment has maintenance or print-job history and cannot be deleted. Set its status to Retired instead."
            });

        db.Equipment.Remove(entity);
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, "Delete", "Equipment",
            $"{entity.EquipmentCode} - {entity.Name} deleted");
        return NoContent();
    }


}
