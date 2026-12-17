using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AiQc.Core.Filter;
using AiQc.Core.Order;
using AiQc.Core.Page;

namespace AiQc.Core.Queries;

public interface IFopRequest : IFilterRequest, IOrderRequest, IPageRequest
{

}
