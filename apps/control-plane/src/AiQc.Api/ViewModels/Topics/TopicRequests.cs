namespace AiQc.Api.ViewModels.Topics;

public class TopicCreateRequest
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
}

public class TopicUpdateRequest : TopicCreateRequest
{
    public Guid Id { get; set; }
}
