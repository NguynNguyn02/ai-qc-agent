using System.Data;

namespace AiQc.Core.Data;

public interface ISqlConnectionFactory
{
    IDbConnection GetOpenConnection();
}
