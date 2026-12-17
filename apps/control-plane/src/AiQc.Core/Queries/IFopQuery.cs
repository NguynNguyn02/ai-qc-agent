namespace AiQc.Core.Queries;

public interface IFopQuery
{
    string? Keyword { get; set; }
    string? Filter { get; set; }

    string? Order { get; set; }

    int PageNumber { get; set; }

    int PageSize { get; set; }
}
