using iMPrints.Api.Filters;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/audit")]
public class AuditLogController : ControllerBase
{
    private readonly PlatformDbContext _platform;

    public AuditLogController(PlatformDbContext platform) => _platform = platform;

    [HttpGet]
    [ModuleAccess(Modules.AuditLog)]
    public async Task<ActionResult<List<AuditLogDto>>> GetAll()
    {
        return await _platform.AuditLogs.AsNoTracking()
            .OrderByDescending(x => x.Timestamp)
            .Take(300)
            .Select(x => new AuditLogDto
            {
                Id = x.Id,
                Timestamp = x.Timestamp,
                Username = x.Username,
                TenantCode = x.TenantCode,
                Role = x.Role,
                Action = x.Action,
                Entity = x.Entity,
                Details = x.Details,
                Reason = x.Reason,
                BiEvidenceJson = x.BiEvidenceJson,
                CorrelationId = x.CorrelationId
            }).ToListAsync();
    }
}
