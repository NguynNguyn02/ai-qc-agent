namespace AiQc.Core.Extentions;

public static class DictionaryExtensions
{
    public static IDictionary<string, string> TryAddKey(this IDictionary<string, string> dictionary, string key, string value)
    {
        if (dictionary == null)
        {
            dictionary = new Dictionary<string, string>();
        }
        if (string.IsNullOrEmpty(key))
        {
            return dictionary;
        }
        var is_oldValue = dictionary.TryGetValue(key, out var oldValue);
        if (is_oldValue)
        {
            dictionary[key] = value;
        }
        else
        {
            dictionary.TryAdd(key, value);
        }
        return dictionary;
    }


    public static IDictionary<string, string> TryRemoveKey(this IDictionary<string, string> dictionary, string key)
    {
        if (dictionary == null)
        {
            dictionary = new Dictionary<string, string>();
        }
        if (string.IsNullOrEmpty(key))
        {
            return dictionary;
        }
        if (dictionary.ContainsKey(key))
        {
            dictionary.Remove(key);
        }
        return dictionary;
    }


    public static T? TryGetValueType<T>(this IDictionary<string, object> dictionary, string key)
    {
        if (dictionary == null)
        {
            return default;
        }
        if (string.IsNullOrEmpty(key))
        {
            return default;
        }
        var isHasValue = dictionary.TryGetValue(key, out var value);
        if (!isHasValue || value == null)
        {
            return default;
        }
        try
        {
            // Nếu giá trị đã đúng kiểu T
            if (value is T directValue)
            {
                return directValue;
            }

            // Nếu T là nullable type, lấy underlying type
            var targetType = typeof(T);
            var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

            // Xử lý Guid đặc biệt
            if (underlyingType == typeof(Guid))
            {
                if (value is string stringValue)
                {
                    if (Guid.TryParse(stringValue, out var guidResult))
                    {
                        return (T)(object)guidResult;
                    }
                }
                return default;
            }

            // Xử lý enum
            if (underlyingType.IsEnum)
            {
                if (value is string stringValue)
                {
                    if (Enum.TryParse(underlyingType, stringValue, true, out var enumResult))
                    {
                        return (T)enumResult;
                    }
                }
                else
                {
                    return (T)Enum.ToObject(underlyingType, value);
                }
            }

            // Xử lý DateTime
            if (underlyingType == typeof(DateTime))
            {
                if (value is string stringValue)
                {
                    if (DateTime.TryParse(stringValue, out var dateResult))
                    {
                        return (T)(object)dateResult;
                    }
                }
            }

            // Xử lý DateTimeOffset
            if (underlyingType == typeof(DateTimeOffset))
            {
                if (value is string stringValue)
                {
                    if (DateTimeOffset.TryParse(stringValue, out var dateOffsetResult))
                    {
                        return (T)(object)dateOffsetResult;
                    }
                }
            }

            // Xử lý TimeSpan
            if (underlyingType == typeof(TimeSpan))
            {
                if (value is string stringValue)
                {
                    if (TimeSpan.TryParse(stringValue, out var timeSpanResult))
                    {
                        return (T)(object)timeSpanResult;
                    }
                }
            }

            // Sử dụng Convert.ChangeType cho các kiểu cơ bản khác
            var convertedValue = Convert.ChangeType(value, underlyingType);
            return (T)convertedValue;
        }
        catch
        {
            // Nếu không thể chuyển đổi, trả về default
            return default;
        }
    }
}
