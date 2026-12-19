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

/// <summary>
/// Company C only. The ModuleAccess filter rejects every request when the tenant
/// is on the Basic or Analytics tier (no branching).
/// </summary>
[Route("api/branches")]
public class BranchManagementController : TenantControllerBase
{
    public BranchManagementController(TenantDbProvider tenants, AuditService audit,
        ITenantDbContextFactory factory) : base(tenants, audit, factory) { }

    [HttpGet]
    [ModuleAccess(Modules.BranchManagement)]
    public async Task<ActionResult<List<BranchDto>>> GetAll()
    {
        var db = await GetDbAsync();
        return await db.Branches.AsNoTracking().OrderBy(b => b.Name)
            .Select(b => new BranchDto
            {
                Id = b.Id,
                Code = b.Code,
                Name = b.Name,
                Address = b.Address,
                IsActive = b.IsActive,
                CustomerCount = db.Customers.Count(c => c.BranchId == b.Id),
                EmployeeCount = db.Users.Count(u => u.BranchId == b.Id && u.IsActive),
                OrderCount = db.PrintOrders.Count(o => (o.BranchId ?? o.Customer.BranchId) == b.Id && o.Customer.BranchId == b.Id)
            }).ToListAsync();
    }

    [HttpGet("workspace")]
    public async Task<ActionResult<List<BranchDto>>> Workspace()
    {
        if (!IsEnterpriseTenant || (Role != Roles.AdminOwner && !BranchId.HasValue)) return Forbid();
        var db = await GetDbAsync();
        return await db.Branches.AsNoTracking().Where(b => b.IsActive && (Role == Roles.AdminOwner || b.Id == BranchId))
            .OrderBy(b => b.Name).Select(b => new BranchDto { Id = b.Id, Name = b.Name, Code = b.Code, IsActive = b.IsActive }).ToListAsync();
    }

    [HttpPut("{id:int}")]
    [ModuleAccess(Modules.BranchManagement)]
    public async Task<IActionResult> Update(int id, BranchDto dto)
    {
        var db = await GetDbAsync();
        var branch = await db.Branches.SingleOrDefaultAsync(b => b.Id == id);
        if (branch == null) return NotFound();
        var code = (dto.Code ?? "").Trim().ToUpperInvariant();
        var name = (dto.Name ?? "").Trim();
        if (code.Length == 0 || name.Length == 0 || code.Length > 30 || name.Length > 150 || (dto.Address ?? "").Length > 250)
            return BadRequest(new { message = "Enter a valid branch code, name and address." });
        if (await db.Branches.AnyAsync(b => b.Id != id && b.Code.ToUpper() == code))
            return BadRequest(new { message = "Branch code already exists." });
        if (!dto.IsActive && branch.IsActive)
        {
            if (await db.Users.AnyAsync(u => u.IsActive && u.BranchId == id))
                return BadRequest(new { message = "Reassign or deactivate this branch's active employees first." });
            if (!await db.Branches.AnyAsync(b => b.Id != id && b.IsActive))
                return BadRequest(new { message = "At least one branch must remain active." });
        }
        branch.Code = code; branch.Name = name; branch.Address = dto.Address ?? "";
        branch.IsActive = dto.IsActive; branch.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "Branch", $"{branch.Code} - {branch.Name}; active={branch.IsActive}");
        return NoContent();
    }

    [HttpGet("unassigned")]
    [ModuleAccess(Modules.BranchManagement)]
    public async Task<ActionResult<List<LegacyBranchRecordDto>>> Unassigned()
    {
        var db = await GetDbAsync();
        var rows = await db.Customers.Where(x => x.BranchId == null)
            .Select(x => new LegacyBranchRecordDto { Id = x.Id, Kind = "Customer", Name = x.FullName }).ToListAsync();
        rows.AddRange(await db.Leads.Where(x => x.BranchId == null).Select(x => new LegacyBranchRecordDto { Id = x.Id, Kind = "Lead", Name = x.FullName }).ToListAsync());
        rows.AddRange(await db.InventoryItems.Where(x => x.BranchId == null).Select(x => new LegacyBranchRecordDto { Id = x.Id, Kind = "Inventory", Name = x.Name }).ToListAsync());
        rows.AddRange(await db.Equipment.Where(x => x.BranchId == null).Select(x => new LegacyBranchRecordDto { Id = x.Id, Kind = "Equipment", Name = x.Name }).ToListAsync());
        return rows;
    }

    [HttpPost("{id:int}/assign")]
    [ModuleAccess(Modules.BranchManagement)]
    public async Task<IActionResult> Assign(int id, LegacyBranchRecordDto dto)
    {
        var db = await GetDbAsync();
        if (!await db.Branches.AnyAsync(b => b.Id == id && b.IsActive)) return BadRequest(new { message = "Select an active branch." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        switch (dto.Kind)
        {
            case "Customer":
                var customer = await db.Customers.SingleOrDefaultAsync(x => x.Id == dto.Id && x.BranchId == null);
                if (customer == null) return NotFound();
                // Never override an existing transaction assignment. Conflicts need explicit review.
                if (await db.PrintOrders.AnyAsync(x => x.CustomerId == dto.Id && x.BranchId != null && x.BranchId != id) ||
                    await db.Inquiries.AnyAsync(x => x.CustomerId == dto.Id && x.BranchId != null && x.BranchId != id) ||
                    await db.FollowUps.AnyAsync(x => x.CustomerId == dto.Id && x.BranchId != null && x.BranchId != id) ||
                    await db.ReturnFeedbacks.AnyAsync(x => x.CustomerId == dto.Id && x.BranchId != null && x.BranchId != id) ||
                    await db.RetentionActions.AnyAsync(x => x.CustomerId == dto.Id && x.BranchId != null && x.BranchId != id))
                    return Conflict(new { message = "Existing transaction attribution conflicts. Review before assigning." });
                customer.BranchId = id; customer.UpdatedAt = DateTime.UtcNow;
                foreach (var row in await db.PrintOrders.Where(x => x.CustomerId == dto.Id && x.BranchId == null).ToListAsync()) { row.BranchId = id; row.UpdatedAt = DateTime.UtcNow; }
                foreach (var row in await db.Inquiries.Where(x => x.CustomerId == dto.Id && x.BranchId == null).ToListAsync()) row.BranchId = id;
                foreach (var row in await db.FollowUps.Where(x => x.CustomerId == dto.Id && x.BranchId == null).ToListAsync()) row.BranchId = id;
                foreach (var row in await db.ReturnFeedbacks.Where(x => x.CustomerId == dto.Id && x.BranchId == null).ToListAsync()) row.BranchId = id;
                break;
            case "Lead":
                var lead = await db.Leads.SingleOrDefaultAsync(x => x.Id == dto.Id && x.BranchId == null);
                if (lead == null) return NotFound();
                lead.BranchId = id;
                break;
            case "Inventory":
                var item = await db.InventoryItems.SingleOrDefaultAsync(x => x.Id == dto.Id && x.BranchId == null);
                if (item == null) return NotFound();
                item.BranchId = id; item.UpdatedAt = DateTime.UtcNow;
                break;
            case "Equipment":
                var equipment = await db.Equipment.SingleOrDefaultAsync(x => x.Id == dto.Id && x.BranchId == null);
                if (equipment == null) return NotFound();
                equipment.BranchId = id; equipment.UpdatedAt = DateTime.UtcNow;
                break;
            default: return BadRequest(new { message = "Unsupported record type." });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await Audit.LogAsync(Username, TenantCode, "AssignBranch", dto.Kind, $"Record #{dto.Id} verified by owner and assigned to branch #{id}.");
        return Ok(new { success = true });
    }

    [HttpPost]
    [ModuleAccess(Modules.BranchManagement)]
    public async Task<ActionResult<BranchDto>> Create([FromBody] BranchDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Code) || string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "Branch code and name are required." });

        var code = dto.Code.Trim().ToUpperInvariant();
        if (code.Length > 30 || dto.Name.Trim().Length > 150 || (dto.Address ?? "").Length > 250)
            return BadRequest(new { message = "Branch code, name or address exceeds the maximum length." });
        var db = await GetDbAsync();
        if (await db.Branches.AnyAsync(b => b.Code.ToUpper() == code))
            return BadRequest(new { message = "Branch code already exists." });

        var branch = new Branch
        {
            SyncId = Guid.NewGuid(),
            Code = code,
            Name = dto.Name.Trim(),
            Address = dto.Address ?? string.Empty,
            IsActive = true,
            UpdatedAt = DateTime.UtcNow
        };
        db.Branches.Add(branch);
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, "Create", "Branch",
            $"{branch.Code} - {branch.Name}");
        dto.Id = branch.Id;
        dto.Code = branch.Code;
        dto.Name = branch.Name;
        dto.IsActive = branch.IsActive;
        return Created($"/api/branches/{branch.Id}", dto);
    }
}
