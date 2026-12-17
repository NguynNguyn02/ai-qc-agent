
namespace AiQc.Core.Context;

public interface ITokenService
{
    string BuildTenantToken(string key, string issuer, string audience, string tenant, string data, string data_zone);
    string BuildToken(string key, string issuer, UserClaims user);
    //string GenerateJSONWebToken(string key, string issuer, UserDTO user);
    string BuildToken(string key, string issuer, string audience, UserClaims user);
    bool IsTokenValid(string key, string issuer, string token);
    bool IsTokenValid(string key, string issuer, string audience, string token);
}
