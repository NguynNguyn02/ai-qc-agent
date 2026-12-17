using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AiQc.Core.Filter;

namespace AiQc.Core.Strategies;

public interface IFilterDataTypeStrategy
{
    string ConvertFilterToText(IFilter filter);
}
