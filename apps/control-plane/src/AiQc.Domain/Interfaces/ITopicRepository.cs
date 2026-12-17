using AiQc.Domain.Models;
using AiQc.Core.Data;

namespace AiQc.Domain.Interfaces;

public interface ITopicRepository : IRepository<Topic>
{
    Task<bool> NameIsExist(string name, Guid? excludeId = null);
}
