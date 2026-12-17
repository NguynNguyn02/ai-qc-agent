using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AiQc.Core.Filter;
using AiQc.Core.Order;

namespace AiQc.Core.Queries;

public class FopRequest : IFopRequest
{
    public IEnumerable<IFilterList> FilterList { get; set; }

    public string OrderBy { get; set; }

    public OrderDirection Direction { get; set; }

    public int PageNumber { get; set; }

    public int PageSize { get; set; }
}
