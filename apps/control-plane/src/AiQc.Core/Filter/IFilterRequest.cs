using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AiQc.Core.Filter;

public interface IFilterRequest
{
    IEnumerable<IFilterList> FilterList { get; }
}
