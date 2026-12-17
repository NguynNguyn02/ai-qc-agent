using Microsoft.AspNetCore.Mvc;

namespace AiQc.Api.ViewModels;

public record FopPagingRequest
{
    [FromQuery(Name = "$filter")]
    public string? Filter { get; set; }

    [FromQuery(Name = "$keyword")]
    public string? Keyword { get; set; }

    [FromQuery(Name = "$order")]
    public string? Order { get; set; }

    [FromQuery(Name = "$pageNumber")]
    public int PageNumber { get; set; }

    [FromQuery(Name = "$pageSize")]
    public int PageSize { get; set; }

    [FromQuery(Name = "$status")]
    public int? Status { get; set; }
}
