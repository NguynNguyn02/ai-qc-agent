using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using AiQc.Api.ViewModels.Qc;
using AiQc.Domain.Models.Qc;

namespace AiQc.Api.Controllers;

/// <summary>
/// CHỈ DÙNG LOCAL: cấp JWT thử nghiệm theo role để chạy demo.
/// Bật bằng DevAuth:Enabled=true. Môi trường thật dùng IdP của tổ chức.
/// </summary>
[Route("api/auth")]
[ApiController]
[AllowAnonymous]
public class DevAuthController(IConfiguration config) : ControllerBase
{
    private static readonly string[] KnownRoles = [QcRoles.Admin, QcRoles.Qc, QcRoles.Operator, QcRoles.Dev, QcRoles.Auditor];

    [HttpPost("dev-token")]
    public IActionResult DevToken([FromBody] DevTokenRequest req)
    {
        if (!config.GetValue("DevAuth:Enabled", false)) return NotFound();
        if (string.IsNullOrWhiteSpace(req.Username) || req.Roles.Any(r => !KnownRoles.Contains(r))) return BadRequest();

        var userId = new Guid(System.Security.Cryptography.MD5.HashData(Encoding.UTF8.GetBytes(req.Username)));
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new("name", req.Username),
        };
        claims.AddRange(req.Roles.Select(r => new Claim("role", r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            expires: DateTime.UtcNow.AddHours(8), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), userId, req.Roles });
    }
}
