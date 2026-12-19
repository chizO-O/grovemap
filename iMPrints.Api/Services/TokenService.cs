using System.Security.Claims;
using System.Text;
using iMPrints.Domain.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace iMPrints.Api.Services;

public class TokenService
{
    private readonly IConfiguration _config;
    public TokenService(IConfiguration config) => _config = config;

    public string Create(int userId, string username, string fullName, string role, string tenantCode,
        string tier, int? branchId = null)
    {
        var claims = new List<Claim>
        {
            new("uid", userId.ToString()),
            new("username", username),
            new("fullname", fullName),
            new("role", role),
            new("tenant", tenantCode ?? string.Empty),
            new("tier", TenantTiers.Normalize(tier)),
            new("branch", branchId?.ToString() ?? string.Empty)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddHours(_config.GetValue("Jwt:ExpiryHours", 8)),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
