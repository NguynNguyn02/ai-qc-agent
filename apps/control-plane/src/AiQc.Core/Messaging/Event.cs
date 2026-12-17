using MediatR;
using AiQc.Core.Context;

namespace AiQc.Core.Messaging;


public class Event : Message, INotification
{
    public DateTime Timestamp { get; private set; }
    public string Tenant { get; set; }
    public string Data { get; set; }
    public string Data_Zone { get; set; }
    public string DataUsername { get; set; }
    public string DataPassword { get; set; }
    public string Token { get; set; }

    public Event()
    {
        Timestamp = DateTime.Now;
    }

    public void ConvertFromUserContext(IContextUser contextUser)
    {
        Data = contextUser.Data;
        Data_Zone = contextUser.Data_Zone;
        Tenant = contextUser.Tenant;
        DataUsername = contextUser.DataUsername;
        DataPassword = contextUser.DataPassword;
        Token = contextUser.GetToken();
    }
}
