using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using AiQc.Core.Messaging;

namespace AiQc.Core.Context;

internal class ContextUser : IContextUser
{
    private readonly IHttpContextAccessor _accessor;

    public ContextUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public string? UserName
    {
        get
        {
            return _accessor?.HttpContext?.User?.Identity?.Name;
        }
    }

    public string? FullName
    {
        get
        {
            if (!string.IsNullOrEmpty(UserClaims.FullName))
                return UserClaims.FullName;
            else
                return UserName;
        }
    }
    public UserClaims UserClaims
    {
        get
        {
            var result = new UserClaims();
            var claims = GetClaims();
            result.Sub = GetClaimValue(claims, ClaimTypes.NameIdentifier);
            result.Email = GetClaimValue(claims, ClaimTypes.Email);
            result.Username = GetClaimValue(claims, ClaimTypes.Name);
            result.Tenant = GetClaimValue(claims, "tenant");
            result.TenantName = GetClaimValue(claims, "tenant_name");
            result.Data_Zone = GetClaimValue(claims, "data_zone");
            result.Data = GetClaimValue(claims, "data");
            result.DataUsername = GetClaimValue(claims, "data_username");
            result.DataPassword = GetClaimValue(claims, "data_password");
            result.FullName = GetClaimValue(claims, "fullname");
            result.Product = GetClaimValue(claims, "product");
            return result;
        }
    }
    public bool QueryMyData()
    {
        try
        {
            var claims = GetClaims();
            if (!claims.Any(x => x.Type.Equals("query_my_data")))
                return false;
            return bool.Parse(claims.First(x => x.Type.Equals("query_my_data")).Value);
        }
        catch (Exception)
        {

            return false;
        }
    }
    public string Tenant
    {
        get
        {
            if (!string.IsNullOrEmpty(RuntimeTenant))
                return RuntimeTenant;
            return UserClaims.Tenant;
        }
    }
    public string Data_Zone
    {
        get
        {
            if (!string.IsNullOrEmpty(RuntimeData_Zone))
                return RuntimeData_Zone;
            return UserClaims.Data_Zone;
        }
    }

    public string Data
    {
        get
        {
            if (!string.IsNullOrEmpty(RuntimeData))
                return RuntimeData;
            return UserClaims.Data;
        }
    }

    public string DataUsername
    {
        get
        {
            if (!string.IsNullOrEmpty(RuntimeDataUsername))
                return RuntimeDataUsername;
            return UserClaims.DataUsername;
        }
    }

    public string DataPassword
    {
        get
        {
            if (!string.IsNullOrEmpty(RuntimeDataPassword))
                return RuntimeDataPassword;
            return UserClaims.DataPassword;
        }
    }



    private string RuntimeTenant
    {
        get; set;
    }
    private string RuntimeData_Zone
    {
        get; set;
    }
    private string RuntimeData
    {
        get; set;
    }
    private string? RuntimeDataUsername
    {
        get; set;
    }
    private string? RuntimeDataPassword
    {
        get; set;
    }

    private string RuntimeToken
    {
        get; set;
    }

    public void SetEnvTenant(string tenant, string data_zone, string data)
    {
        RuntimeTenant = tenant;
        RuntimeData_Zone = data_zone;
        RuntimeData = data;
    }

    public void SetEnvTenant(string tenant, string data_zone, string data, string? dataUsername, string? dataPassword)
    {
        RuntimeTenant = tenant;
        RuntimeData_Zone = data_zone;
        RuntimeData = data;
        RuntimeDataUsername = dataUsername;
        RuntimeDataPassword = dataPassword;
    }

    public void SetEnvTenant<T>(T message) where T : QueueEvent
    {
        RuntimeTenant = message.Tenant;
        RuntimeData_Zone = message.Data_Zone;
        RuntimeData = message.Data;
        RuntimeDataUsername = message.DataUsername;
        RuntimeDataPassword = message.DataPassword;
        RuntimeToken = message.Token;
    }

    public Guid GetUserId()
    {
        return IsAutenticated() ? Guid.Parse(_accessor.HttpContext.User.GetUserId()) : Guid.Empty;
    }
    public Guid UserId
    {
        get
        {
            return IsAutenticated() ? Guid.Parse(_accessor.HttpContext.User.GetUserId()) : Guid.Empty;
        }
    }

    public string GetUserEmail()
    {
        return IsAutenticated() ? _accessor.HttpContext.User.GetUserEmail() : "";
    }

    public bool IsAutenticated()
    {

        return _accessor?.HttpContext?.User?.Identity?.IsAuthenticated == true;
    }

    public bool IsInRole(string role)
    {
        return _accessor.HttpContext.User.IsInRole(role);
    }

    public IEnumerable<Claim> GetClaims()
    {
        return _accessor?.HttpContext?.User?.Claims;
    }

    public HttpContext GetHttpContext()
    {
        return _accessor.HttpContext;
    }
    public string? GetToken()
    {
        if (!string.IsNullOrEmpty(RuntimeToken))
            return RuntimeToken;
        return _accessor?.HttpContext?.Request.Headers.Authorization.ToString().Replace("Bearer ", "");
    }

    private string GetClaimValue(IEnumerable<Claim> claims, string key)
    {
        try
        {
            return claims.First(x => x.Type == key) != null ? claims.FirstOrDefault(x => x.Type == key)?.Value : "";
        }
        catch (Exception)
        {

            return "";
        }
    }
    public string Product
    {
        get
        {
            var result = new UserClaims();
            var claims = GetClaims();
            return claims?.FirstOrDefault(x => x.Type.Equals("product"))?.Value ?? "";
        }
    }


}
