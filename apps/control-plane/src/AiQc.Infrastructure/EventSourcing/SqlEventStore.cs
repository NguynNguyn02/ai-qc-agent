using Newtonsoft.Json;
using AiQc.Infrastructure.Repository.EventSourcing;
using AiQc.Core.Context;
using AiQc.Core.Events;
using AiQc.Core.Messaging;

namespace AiQc.Infrastructure.EventSourcing;

public class SqlEventStore : IEventStore
{
    private readonly IEventStoreRepository _eventStoreRepository;
    private readonly IContextUser _user;

    public SqlEventStore(IEventStoreRepository eventStoreRepository, IContextUser user)
    {
        _eventStoreRepository = eventStoreRepository;
        _user = user;
    }

    public void Save<T>(T theEvent) where T : Event
    {
        // Using Newtonsoft.Json because System.Text.Json
        // is a sad joke to be considered "Done"

        // The System.Text don't know how serialize a
        // object with inherited properties, I said is sad...
        // Yes! I tried: options = new JsonSerializerOptions { WriteIndented = true };

        var serializedData = JsonConvert.SerializeObject(theEvent);

        var storedEvent = new StoredEvent(
           theEvent,
           serializedData,
           _user.GetUserId().ToString() ?? _user.GetUserEmail());

        _eventStoreRepository.Store(storedEvent);
    }
}
