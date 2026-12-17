using System.ComponentModel.DataAnnotations;
using System.Reflection;
using AiQc.Core.Models;
using AiQc.Core.Utilities;

namespace AiQc.Core.Extentions;

public static class EnumExtensions
{
    public static string? GetDisplayName(this Enum? enumValue)
    {
        if (enumValue is null)
        {
            return null;
        }

        try
        {
            var configName = enumValue.GetType()
                                      .GetMember(enumValue.ToString())
                                      .First()?
                                      .GetCustomAttribute<DisplayAttribute>()?
                                      .GetName();

            if (string.IsNullOrWhiteSpace(configName))
            {
                return enumValue.ToString();
            }

            return configName;
        }
        catch
        {
            return enumValue.ToString();
        }
    }

    public static int? AsEnumToInt(this object? item, int? defaultInt = default)
    {
        if (item == null)
        {
            return defaultInt;
        }

        if (int.TryParse(item.ToString(), out var value))
        {
            return value;
        }

        return defaultInt;
    }

    #region ToEnum<T>

    public static T AsEnum<T>(this object? input, T _default)
    {
        try
        {
            if (input == null)
            {
                return _default;
            }

            if (typeof(string) == input.GetType())
            {
                return (T)Enum.Parse(typeof(T), input.ToString() ?? "", true);
            }
            else
            {
                return (T)Enum.ToObject(typeof(T), input);
            }
        }
        catch
        {
            return _default;
        }
    }

    public static T? AsEnumOrDefault<T>(this object? input)
    {
        try
        {
            if (input == null)
            {
                return default;
            }

            if (typeof(string) == input.GetType())
            {
                return (T)Enum.Parse(typeof(T), input.ToString() ?? "", true);
            }
            else
            {
                return (T)Enum.ToObject(typeof(T), input);
            }
        }
        catch
        {
            return default;
        }
    }

    public static T ParseEnumFromDisplayName<T>(string displayName) where T : Enum
    {
        foreach (var enumValue in Enum.GetValues(typeof(T)).Cast<T>())
        {
            var displayAttribute = enumValue.GetDisplayName();

            if (displayAttribute != null && displayAttribute.Equals(displayName, StringComparison.OrdinalIgnoreCase))
            {
                return enumValue;
            }
        }

        throw new ArgumentException($"No enum value with display name '{displayName}' found.");
    }

    public static T ParseEnumFromValueAttribute<T>(string value) where T : Enum
    {
        var enumValues = Enum.GetValues(typeof(T)).Cast<T>();
        foreach (var enumValue in enumValues)
        {
            var valueAttribute = enumValue.GetValue();

            if (valueAttribute.Equals(value, StringComparison.OrdinalIgnoreCase))
            {
                return enumValue;
            }
        }

        throw new ArgumentException($"No enum value with display name '{value}' found.");
    }

    #endregion ToEnum<T>

    public static string GetValue(this Enum enumValue)
    {
        var enumType = enumValue.GetType();
        var memberInfo = enumType.GetMember(enumValue.ToString())[0];
        var valueAttribute = memberInfo.GetCustomAttributes(typeof(ValueAttribute), false);
        return valueAttribute.Length > 0 ? ((ValueAttribute)valueAttribute[0]).Value : string.Empty;
    }


    public static string GetConfig(this string key)
    {
        if (ConfigSetting.Configs.TryGetValue(key, out var configValue))
        {
            return configValue;
        }

        return string.Empty;
    }

    public static string GetConfig(this Enum @enum)
    {
        return @enum.GetDisplayName().GetConfig();
    }
}
