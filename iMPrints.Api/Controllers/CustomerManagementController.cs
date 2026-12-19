using iMPrints.Domain.Validation;
using iMPrints.Api.Filters;
using iMPrints.Api.Services;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[Route("api/customers")]
public class CustomerManagementController : TenantControllerBase
{
    public CustomerManagementController(TenantDbProvider tenants, AuditService audit) : base(tenants, audit) { }

    // Dropdown source used by Inquiry / Returns & Feedback / Follow-up forms (any tenant user).
    [HttpGet("lookup")]
    public async Task<ActionResult<List<CustomerLookupDto>>> Lookup()
    {
        if (Role == Roles.SuperAdmin || string.IsNullOrEmpty(TenantCode))
            return StatusCode(403, new { message = "Customers belong to a tenant database." });

        var db = await GetDbAsync();
        return await db.Customers.AsNoTracking().OrderBy(c => c.FullName)
            .Select(c => new CustomerLookupDto { Id = c.Id, FullName = c.FullName }).ToListAsync();
    }

    [HttpGet]
    [ModuleAccess(Modules.CustomerManagement)]
    public async Task<ActionResult<List<CustomerDto>>> GetAll([FromQuery] string? search)
    {
        var db = await GetDbAsync();
        var query = db.Customers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(c => c.FullName.Contains(s) || c.Email.Contains(s) || c.Phone.Contains(s) || c.Address.Contains(s));
        }
        return await query.OrderBy(c => c.FullName)
            .Select(c => new CustomerDto
            {
                Id = c.Id, BranchId = c.BranchId, FullName = c.FullName, Address = c.Address,
                Email = c.Email, Phone = c.Phone, LegacyFullName = c.LegacyFullName, LegacyAddress = c.LegacyAddress,
                FirstName = c.FirstName,
                MiddleName = c.MiddleName,
                LastName = c.LastName,
                Suffix = c.Suffix,
                HouseUnit = c.HouseUnit,
                StreetName = c.StreetName,
                Barangay = c.Barangay,
                City = c.City,
                Province = c.Province,
                PostalCode = c.PostalCode,
                Country = c.Country,
                KeepLegacyName = c.LegacyFullName != null, KeepLegacyAddress = c.LegacyAddress != null && c.LegacyAddress != ""
            })
            .ToListAsync();
    }

    [HttpPost]
    [ModuleAccess(Modules.CustomerManagement)]
    public async Task<ActionResult<CustomerDto>> Create(CustomerDto dto)
    {
        dto.Id = 0;
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var selectedBranch = BranchId ?? dto.BranchId;
        if ((IsEnterpriseTenant != selectedBranch.HasValue) ||
            (BranchId.HasValue && dto.BranchId.HasValue && dto.BranchId != BranchId) ||
            (selectedBranch.HasValue && !await db.Branches.AnyAsync(b => b.Id == selectedBranch && b.IsActive)))
            return BadRequest(new { message = "Select a valid branch within your authorized scope." });

        var entity = new Customer
        {
            BranchId = selectedBranch,
            SyncId = Guid.NewGuid(),
            UpdatedAt = DateTime.UtcNow,
            Email = (dto.Email ?? "").Trim(),
            Phone = (dto.Phone ?? "").Trim(),
            CreatedAt = DateTime.Now
        };
        ApplyIdentity(entity, dto);
        db.Customers.Add(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Create", "Customer", $"Customer #{entity.Id} {entity.FullName}");
        dto.Id = entity.Id;
        dto.BranchId = entity.BranchId;
        // EF reads generated display columns on save. Discard caller-supplied display/legacy fields.
        dto.FullName = entity.FullName;
        dto.Address = entity.Address;
        dto.LegacyFullName = entity.LegacyFullName;
        dto.LegacyAddress = entity.LegacyAddress;
        return Ok(dto);
    }

    [HttpPut("{id:int}")]
    [ModuleAccess(Modules.CustomerManagement)]
    public async Task<IActionResult> Update(int id, CustomerDto dto)
    {
        dto.Id = id;
        var error = CrmInputValidation.Validate(dto);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        var entity = await db.Customers.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Customer not found." });
        if (dto.BranchId.HasValue && dto.BranchId != entity.BranchId)
        {
            return BadRequest(new { message = "Use Branch Management > Assign legacy records for confirmed customer ownership." });
        }


        if ((dto.KeepLegacyName && entity.LegacyFullName == null) ||
            (dto.KeepLegacyAddress && entity.LegacyAddress == null))
            return BadRequest(new { message = "The original customer details are no longer available. Refresh the record before updating." });
        ApplyIdentity(entity, dto);
        entity.Email = (dto.Email ?? "").Trim();
        entity.Phone = (dto.Phone ?? "").Trim();
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Update", "Customer", $"Customer #{id} {entity.FullName}");
        return NoContent();
    }

    private static string? Part(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void ApplyIdentity(Customer entity, CustomerDto dto)
    {
        if (!dto.KeepLegacyName)
        {
            entity.LegacyFullName = null;
            entity.FirstName = Part(dto.FirstName);
            entity.MiddleName = Part(dto.MiddleName);
            entity.LastName = Part(dto.LastName);
            entity.Suffix = Part(dto.Suffix);
        }
        if (!dto.KeepLegacyAddress)
        {
            entity.LegacyAddress = null;
            entity.HouseUnit = Part(dto.HouseUnit);
            entity.StreetName = Part(dto.StreetName);
            entity.Barangay = Part(dto.Barangay);
            entity.City = Part(dto.City);
            entity.Province = Part(dto.Province);
            entity.PostalCode = Part(dto.PostalCode);
            entity.Country = Part(dto.Country);
        }
    }

    [HttpDelete("{id:int}")]
    [ModuleAccess(Modules.CustomerManagement)]
    public async Task<IActionResult> Delete(int id)
    {
        var db = await GetDbAsync();
        var entity = await db.Customers.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return NotFound(new { message = "Customer not found." });

        bool inUse = await db.Inquiries.IgnoreQueryFilters().AnyAsync(i => i.CustomerId == id)
                  || await db.ReturnFeedbacks.IgnoreQueryFilters().AnyAsync(r => r.CustomerId == id)
                  || await db.FollowUps.IgnoreQueryFilters().AnyAsync(f => f.CustomerId == id)
                  || await db.PrintOrders.IgnoreQueryFilters().AnyAsync(o => o.CustomerId == id)
                  || await db.RetentionActions.IgnoreQueryFilters().AnyAsync(r => r.CustomerId == id);
        if (!inUse && await QuotationStore.ReadyAsync(db))
            inUse = await QuotationStore.Headers(db, null).AnyAsync(q => q.CustomerId == id);
        if (inUse)
            return BadRequest(new { message = "This customer has linked transactions, quotations or retention history and cannot be deleted." });

        db.Customers.Remove(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Delete", "Customer", $"Customer #{id} {entity.FullName} deleted");
        return NoContent();
    }


}
