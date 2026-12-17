namespace AiQc.Application.Dtos;

public class ComboBoxDto
{
    public Guid Value { get; set; }
    public string? Label { get; set; }
    public string? Key { get; set; }
    public string? Image { get; set; }
    public int? Type { get; set; }
    public int? DisplayOrder { get; set; }
}

public class ComboBoxTreeDto
{
    public Guid Value { get; set; }
    public Guid? ParentId { get; set; }
    public string? Label { get; set; }
    public string? Key { get; set; }
    public int? Type { get; set; }
    public int? OderId { get; set; }
    public List<ComboBoxTreeDto>? Children { get; set; }
}
