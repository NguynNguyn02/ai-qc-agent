using AiQc.Core.Context;

namespace AiQc.Core.Messaging;

public class QueueEvent
{
    public DateTime Timestamp { get; private set; }
    public string MessageType { get; protected set; }
    public Guid AggregateId { get; set; }
    public string AggregateName { get; set; }
    public string Tenant { get; set; }
    public string Data_Zone { get; set; }
    public string Data { get; set; }
    public string DataUsername { get; set; }
    public string DataPassword { get; set; }
    public string Token { get; set; }
    public QueueEvent()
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

    public void ConvertFromEvent<T>(T eventMesage) where T : Event
    {
        Data = eventMesage.Data;
        Data_Zone = eventMesage.Data_Zone;
        Tenant = eventMesage.Tenant;
        DataUsername = eventMesage.DataUsername;
        DataPassword = eventMesage.DataPassword;
        Token = eventMesage.Token;
    }
    public void ConvertFromQueueEvent<T>(T eventMesage) where T : QueueEvent
    {
        Data = eventMesage.Data;
        Data_Zone = eventMesage.Data_Zone;
        Tenant = eventMesage.Tenant;
        DataUsername = eventMesage.DataUsername;
        DataPassword = eventMesage.DataPassword;
        Token = eventMesage.Token;
    }
}
