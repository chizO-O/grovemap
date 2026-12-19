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

[Route("api/inventory")]
public class ProductInventoryManagementController : TenantControllerBase
{
    public ProductInventoryManagementController(TenantDbProvider tenants, AuditService audit, ITenantDbContextFactory factory)
        : base(tenants, audit, factory) { }

    [HttpGet]
    [ModuleAccess(Modules.ProductInventoryManagement)]
    public async Task<ActionResult<List<InventoryItemDto>>> GetAll([FromQuery] string? search)
    {
        var db = await GetDbAsync();
        var query = db.InventoryItems.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(i => i.ItemCode.Contains(term) || i.Name.Contains(term) || i.Category.Contains(term) || i.Unit.Contains(term));
        }
        return await query.OrderBy(i => i.Name)
            .Select(i => new InventoryItemDto
            {
                Id = i.Id, BranchId = i.BranchId,
                ItemCode = i.ItemCode,
                Name = i.Name,
                Category = i.Category,
                Unit = i.Unit,
                UnitPrice = i.UnitPrice,
                QuantityOnHand = i.QuantityOnHand,
                ReorderLevel = i.ReorderLevel
            }).ToListAsync();
    }

    [HttpPost]
    [ModuleAccess(Modules.ProductInventoryManagement)]
    public async Task<ActionResult<InventoryItemDto>> Create([FromBody] InventoryItemDto dto)
    {
        if (RoleAccess.IsReadOnly(Role, Modules.ProductInventoryManagement)) return Forbid();
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var code = dto.ItemCode.Trim();
        if (await db.InventoryItems.IgnoreQueryFilters().AnyAsync(i => i.ItemCode == code))
            return BadRequest(new { message = "Item code already exists." });

        var selectedBranch = BranchId ?? dto.BranchId;
        if ((IsEnterpriseTenant != selectedBranch.HasValue) ||
            (BranchId.HasValue && dto.BranchId.HasValue && dto.BranchId != BranchId) ||
            (selectedBranch.HasValue && !await db.Branches.AnyAsync(b => b.Id == selectedBranch && b.IsActive)))
            return BadRequest(new { message = "Select a valid branch within your authorized scope." });

        var entity = new InventoryItem
        {
            BranchId = selectedBranch,
            SyncId = Guid.NewGuid(),
            ItemCode = code,
            Name = dto.Name.Trim(),
            Category = string.IsNullOrWhiteSpace(dto.Category) ? "Consumable" : dto.Category.Trim(),
            Unit = string.IsNullOrWhiteSpace(dto.Unit) ? "pc" : dto.Unit.Trim(),
            UnitPrice = dto.UnitPrice,
            QuantityOnHand = dto.QuantityOnHand,
            ReorderLevel = dto.ReorderLevel,
            UpdatedAt = DateTime.UtcNow
        };
        db.InventoryItems.Add(entity);
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, "Create", "InventoryItem", $"{entity.ItemCode} - {entity.Name}");

        dto.Id = entity.Id;
        dto.BranchId = entity.BranchId;
        dto.ItemCode = entity.ItemCode;
        dto.Name = entity.Name;
        dto.Category = entity.Category;
        dto.Unit = entity.Unit;
        return Created($"/api/inventory/{entity.Id}", dto);
    }

    [HttpPut("{id:int}")]
    [ModuleAccess(Modules.ProductInventoryManagement)]
    public async Task<IActionResult> Update(int id, [FromBody] InventoryItemDto dto)
    {
        if (RoleAccess.IsReadOnly(Role, Modules.ProductInventoryManagement)) return Forbid();
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var entity = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Inventory item not found." });
        if (dto.BranchId.HasValue && dto.BranchId != entity.BranchId)
        {
            if (!IsEnterpriseTenant || Role != Roles.AdminOwner || entity.BranchId.HasValue ||
                !await db.Branches.AnyAsync(b => b.Id == dto.BranchId && b.IsActive))
                return BadRequest(new { message = "Branch reassignment is not allowed here. Only the owner can assign an unassigned record." });
            entity.BranchId = dto.BranchId;
        }


        var code = dto.ItemCode.Trim();
        if (await db.InventoryItems.IgnoreQueryFilters().AnyAsync(i => i.Id != id && i.ItemCode == code))
            return BadRequest(new { message = "Item code already exists." });

        entity.ItemCode = code;
        entity.Name = dto.Name.Trim();
        entity.Category = string.IsNullOrWhiteSpace(dto.Category) ? "Consumable" : dto.Category.Trim();
        entity.Unit = string.IsNullOrWhiteSpace(dto.Unit) ? "pc" : dto.Unit.Trim();
        entity.UnitPrice = dto.UnitPrice;
        entity.QuantityOnHand = dto.QuantityOnHand;
        entity.ReorderLevel = dto.ReorderLevel;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, "Update", "InventoryItem", $"{entity.ItemCode} - {entity.Name}");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ModuleAccess(Modules.ProductInventoryManagement)]
    public async Task<IActionResult> Delete(int id)
    {
        if (RoleAccess.IsReadOnly(Role, Modules.ProductInventoryManagement)) return Forbid();
        var db = await GetDbAsync();
        var entity = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Inventory item not found." });

        db.InventoryItems.Remove(entity);
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, "Delete", "InventoryItem",
            $"{entity.ItemCode} - {entity.Name} deleted");
        return NoContent();
    }


}
