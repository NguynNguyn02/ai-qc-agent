using AiQc.Core.Messaging;

namespace AiQc.Core.Events;

public interface IEventStore
{
    void Save<T>(T theEvent) where T : Event;
}
