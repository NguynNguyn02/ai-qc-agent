using System.Threading.Tasks;

namespace AiQc.Core.Data;

public interface IUnitOfWork
{
    Task<bool> Commit();
}
