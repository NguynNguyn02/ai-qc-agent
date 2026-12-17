using AiQc.Application.Dtos;
using AiQc.Domain.Interfaces;
using AiQc.Domain.Models;
using AiQc.Core.Queries;

namespace AiQc.Application.Queries.Topics;

public class TopicByIdQuery : IQuery<TopicDto?>
{
    public TopicByIdQuery(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; set; }
}

public class TopicQueryAll : IQuery<IEnumerable<TopicDto>>
{
}

internal class TopicQueryHandler :
    IQueryHandler<TopicByIdQuery, TopicDto?>,
    IQueryHandler<TopicQueryAll, IEnumerable<TopicDto>>
{
    private readonly ITopicRepository _repository;

    public TopicQueryHandler(ITopicRepository repository)
    {
        _repository = repository;
    }

    public async Task<TopicDto?> Handle(TopicByIdQuery request, CancellationToken cancellationToken)
    {
        var topic = await _repository.GetById(request.Id);
        return topic is null ? null : ToDto(topic);
    }

    public async Task<IEnumerable<TopicDto>> Handle(TopicQueryAll request, CancellationToken cancellationToken)
    {
        var topics = await _repository.GetAll();
        return topics.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).Select(ToDto);
    }

    private static TopicDto ToDto(Topic x) => new()
    {
        Id = x.Id,
        Name = x.Name,
        Description = x.Description,
        DisplayOrder = x.DisplayOrder,
        CreatedDate = x.CreatedDate,
    };
}
