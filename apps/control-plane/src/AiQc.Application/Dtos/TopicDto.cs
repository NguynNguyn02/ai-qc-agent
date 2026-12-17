namespace AiQc.Application.Dtos;

public class TopicDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedDate { get; set; }
}
