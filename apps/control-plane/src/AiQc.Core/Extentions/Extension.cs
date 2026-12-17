using System.Globalization;
using AiQc.Core.Constants;

namespace AiQc.Core.Extentions;

public static class Extensions
{

    public static decimal RoundNumber(this decimal value, int round = 100)
    {
        if (value <= 0)
        {
            return 0;
        }

        return Math.Round(value / round, 0) * round;
    }

    public static int AsId(this object item, int defaultId = -1)
    {
        if (item == null)
        {
            return defaultId;
        }

        if (!int.TryParse(item.ToString(), out var result))
        {
            return defaultId;
        }

        return result;
    }

    /// <summary>
    /// Not use to parse Enum to Int.
    /// </summary>
    /// <param name="item"></param>
    /// <param name="defaultInt"></param>
    /// <returns></returns>
    public static int AsInt(this object item, int defaultInt = default)
    {
        if (item == null)
        {
            return defaultInt;
        }

        if (!int.TryParse(item.ToString(), out var result))
        {
            return defaultInt;
        }

        return result;
    }

    public static int AsEnumToInt(this object item, int defaultInt = default)
    {
        if (item == null)
        {
            return defaultInt;
        }

        return (int)item;
    }

    public static long AsEnumToLong(this object item, long defaultInt = default)
    {
        if (item == null)
        {
            return defaultInt;
        }

        return (long)item;
    }

    public static long AsLong(this object item, long defaultInt = default)
    {
        if (item == null)
        {
            return defaultInt;
        }

        if (!long.TryParse(item.ToString(), out var result))
        {
            return defaultInt;
        }

        return result;
    }

    public static double AsDouble(this object item, double defaultDouble = default)
    {
        if (item == null)
        {
            return defaultDouble;
        }

        if (!double.TryParse(item.ToString(), out var result))
        {
            return defaultDouble;
        }

        return result;
    }

    public static decimal AsDecimal(this object item, decimal defaultDecimal = default)
    {
        if (item == null)
        {
            return defaultDecimal;
        }

        if (!decimal.TryParse(item.ToString(), out var result))
        {
            return defaultDecimal;
        }

        return result;
    }

    public static short AsShort(this object item, short defaultShort = default)
    {
        if (item == null)
        {
            return defaultShort;
        }

        if (!short.TryParse(item.ToString(), out var result))
        {
            return defaultShort;
        }

        return result;
    }

    public static byte AsByte(this object item, byte defaultByte = default)
    {
        if (item == null)
        {
            return defaultByte;
        }

        if (!byte.TryParse(item.ToString(), out var result))
        {
            return defaultByte;
        }

        return result;
    }

    public static string AsDateIsoString(this DateTime item)
    {
        return item.ToString("o");
    }

    public static DateTime GetCurrentDateUtc()
    {
        return DateTime.UtcNow;
    }

    public static DateTime AsDateTime(this object item, DateTime defaultDateTime = default)
    {
        if (item == null || string.IsNullOrEmpty(item.ToString()))
        {
            return defaultDateTime;
        }

        if (!DateTime.TryParse(string.Format("{0:yyyy-MM-dd HH:mm:ss.fff}", item), out var result))
        {
            return defaultDateTime;
        }

        return result;
    }

    public static DateTime AsDateTime(this string item, string fomat, DateTime defaultDateTime = default)
    {
        if (item == null || string.IsNullOrEmpty(item))
        {
            return defaultDateTime;
        }

        try
        {
            var result = DateTime.ParseExact(item, fomat, CultureInfo.InvariantCulture);
            return result;
        }
        catch (Exception)
        {
            return defaultDateTime;
        }
    }

    public static string ToUnsign(this string input)
    {
        return Utility.ToUnsign(input);
    }

    public static string ToFriendlyUrl(this string input)
    {
        return Utility.ToFriendlyUrl(input);
    }



    public static string StringDisplayInt(this int field)
    {
        return field == 0 ? "0" : field.ToString(CommonConstant.FORMAT_INTERGER_NUMER);
    }

    public static string StringDisplayInt(this decimal field)
    {
        return field == 0 ? "0" : field.ToString(CommonConstant.FORMAT_INTERGER_NUMER);
    }

    public static string StringDisplayDecimal(this decimal field)
    {
        return field == 0 ? "0" : field.ToString(CommonConstant.FORMAT_DECIMAL_NUMER);
    }

    public static string StringDisplayLong(this long field)
    {
        return field == 0 ? "0" : field.ToString(CommonConstant.FORMAT_INTERGER_NUMER);
    }

    public static string FormatTimeSpan(this TimeSpan timeSpan)
    {
        var result = timeSpan.ToString(@"dd\.hh\:mm\:ss");
        return result;
    }



    #region ToEnum<T>

    public static T AsEnum<T>(this object input, T _default)
    {
        return Utility.ToEnum(input, _default);
    }

    public static T AsEnumOrDefault<T>(this object input)
    {
        return Utility.ToEnumOrDefault<T>(input);
    }

    #endregion ToEnum<T>
}
