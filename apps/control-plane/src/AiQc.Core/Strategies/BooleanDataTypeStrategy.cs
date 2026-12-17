using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AiQc.Core.Exceptions;
using AiQc.Core.Filter;

namespace AiQc.Core.Strategies;

public class BooleanDataTypeStrategy : IFilterDataTypeStrategy
{
    public string ConvertFilterToText(IFilter filter)
    {
        switch (filter.Operator)
        {
            case FilterOperators.Equal:
                return filter.Key + " == " + filter.Value;
            case FilterOperators.NotEqual:
                return filter.Key + " != " + filter.Value;
            case FilterOperators.GreaterThan:
            case FilterOperators.GreaterOrEqualThan:
            case FilterOperators.LessThan:
            case FilterOperators.LessOrEqualThan:
            case FilterOperators.Contains:
            case FilterOperators.NotContains:
            case FilterOperators.StartsWith:
            case FilterOperators.NotStartsWith:
            case FilterOperators.EndsWith:
            case FilterOperators.NotEndsWith:
            default:
                throw new BooleanTypeNotSupportedException($"String filter does not support {filter.Operator}");

        }
    }
}
