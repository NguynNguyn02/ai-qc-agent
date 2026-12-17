namespace AiQc.Core.Exceptions;

public class RequireOTPAuthorizeException : Exception
{
    public Required2FAModel Required2FA { get; set; }

    public RequireOTPAuthorizeException(Required2FAModel required2FA)
    {
        Required2FA = required2FA;
    }
}
public class User2FAConfigDto
{
    public record CredentialConfigDto
    {
        public Guid Id { get; set; }
        public string? Name { get; set; }
        public string? Type { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public IList<CredentialConfigDto>? Configs { get; set; }

    public bool EnableTOTP { get; set; }
    public bool EnableEmail { get; set; }
    public bool EnableSms { get; set; }
    public bool EnableLogin { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

public class Required2FAModel
{
    public bool Required2FA { get; set; } = true;
    public string? Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public User2FAConfigDto? User2FAConfigDto { get; set; }
}
