namespace AiQc.Core.Queries;


public class PagedCategoryResult<T>
{


    public PagedCategoryResult()
    {

    }
    public PagedCategoryResult(T data, int totalCount, int pageNumber, int pageSize, string? name, string? description, string? slug)
    {
        Items = data;
        TotalCount = totalCount;
        PageNumber = pageNumber;
        PageSize = pageSize;
        Name = name;
        Description = description;
        Slug = slug;
    }


    public T Items { get; set; }

    public int TotalCount { get; set; }

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalPages
    {
        get
        {
            if (PageSize <= 0)
                return 0;

            return ((TotalCount - 1) / PageSize) + 1;
        }
    }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Slug { get; set; }
}
