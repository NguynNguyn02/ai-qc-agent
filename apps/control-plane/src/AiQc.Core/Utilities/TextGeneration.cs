using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AiQc.Core.Utilities;

public class TextGeneration
{
    public static string TickUnique
    {
        get
        {
            long ticks = DateTime.Now.Ticks;
            byte[] bytes = BitConverter.GetBytes(ticks);
            string id = Convert.ToBase64String(bytes)
                                    .Replace('+', '_')
                                    .Replace('/', '-')
                                    .TrimEnd('=');
            return id.ToLower();
        }
    }

    /// <summary>
    /// Generate a random password with configurable parameters
    /// </summary>
    /// <param name="length">Password length (default: 12)</param>
    /// <param name="includeUppercase">Include uppercase letters (default: true)</param>
    /// <param name="includeLowercase">Include lowercase letters (default: true)</param>
    /// <param name="includeNumbers">Include numbers (default: true)</param>
    /// <param name="includeSpecialChars">Include special characters (default: true)</param>
    /// <param name="excludeSimilarChars">Exclude similar characters like i, l, 1, L, o, 0, O (default: false)</param>
    /// <param name="excludeAmbiguousChars">Exclude ambiguous characters like {, }, [, ], (, ), /, \, ', ", `, ~, ,, ;, :, ., < , > (default: false)</param>
    /// <param name="customSpecialChars">Custom special characters to use (default: @#$%^&*-_+=!?)</param>
    /// <returns>Generated password</returns>
    public static string GeneratePassword(
        int length = 12,
        bool includeUppercase = true,
        bool includeLowercase = true,
        bool includeNumbers = true,
        bool includeSpecialChars = true,
        bool excludeSimilarChars = false,
        bool excludeAmbiguousChars = false,
        string customSpecialChars = null)
    {
        if (length < 4)
            throw new ArgumentException("Password length must be at least 4 characters", nameof(length));

        if (!includeUppercase && !includeLowercase && !includeNumbers && !includeSpecialChars)
            throw new ArgumentException("At least one character type must be included");

        // Define character sets
        string uppercaseChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        string lowercaseChars = "abcdefghijklmnopqrstuvwxyz";
        string numberChars = "0123456789";
        string specialChars = string.IsNullOrEmpty(customSpecialChars) ? "@#$%^&*-_+=!?" : customSpecialChars;

        // Exclude similar characters if requested
        if (excludeSimilarChars)
        {
            uppercaseChars = uppercaseChars.Replace("I", "").Replace("L", "").Replace("O", "");
            lowercaseChars = lowercaseChars.Replace("i", "").Replace("l", "").Replace("o", "");
            numberChars = numberChars.Replace("0", "").Replace("1", "");
        }

        // Exclude ambiguous characters if requested
        if (excludeAmbiguousChars)
        {
            specialChars = specialChars.Replace("{", "").Replace("}", "").Replace("[", "").Replace("]", "")
                                      .Replace("(", "").Replace(")", "").Replace("/", "").Replace("\\", "")
                                      .Replace("'", "").Replace("\"", "").Replace("`", "").Replace("~", "")
                                      .Replace(",", "").Replace(";", "").Replace(":", "").Replace(".", "")
                                      .Replace("<", "").Replace(">", "");
        }

        // Build the character pool
        var charPool = new StringBuilder();
        var requiredChars = new List<char>();

        if (includeUppercase && !string.IsNullOrEmpty(uppercaseChars))
        {
            charPool.Append(uppercaseChars);
            requiredChars.Add(uppercaseChars[Random.Shared.Next(uppercaseChars.Length)]);
        }

        if (includeLowercase && !string.IsNullOrEmpty(lowercaseChars))
        {
            charPool.Append(lowercaseChars);
            requiredChars.Add(lowercaseChars[Random.Shared.Next(lowercaseChars.Length)]);
        }

        if (includeNumbers && !string.IsNullOrEmpty(numberChars))
        {
            charPool.Append(numberChars);
            requiredChars.Add(numberChars[Random.Shared.Next(numberChars.Length)]);
        }

        if (includeSpecialChars && !string.IsNullOrEmpty(specialChars))
        {
            charPool.Append(specialChars);
            requiredChars.Add(specialChars[Random.Shared.Next(specialChars.Length)]);
        }

        if (charPool.Length == 0)
            throw new InvalidOperationException("No valid characters available for password generation");

        // Generate password
        var password = new StringBuilder();
        string poolString = charPool.ToString();

        // Add required characters first to ensure at least one from each selected type
        foreach (var reqChar in requiredChars)
        {
            password.Append(reqChar);
        }

        // Fill remaining length with random characters
        for (int i = requiredChars.Count; i < length; i++)
        {
            password.Append(poolString[Random.Shared.Next(poolString.Length)]);
        }

        // Shuffle the password to randomize position of required characters
        return ShuffleString(password.ToString());
    }

    /// <summary>
    /// Generate a simple password with default settings
    /// </summary>
    /// <param name="length">Password length (default: 8)</param>
    /// <returns>Generated password</returns>
    public static string GenerateSimplePassword(int length = 8)
    {
        return GeneratePassword(
            length: length,
            includeUppercase: true,
            includeLowercase: true,
            includeNumbers: true,
            includeSpecialChars: false,
            excludeSimilarChars: true
        );
    }

    /// <summary>
    /// Generate a strong password with all character types
    /// </summary>
    /// <param name="length">Password length (default: 16)</param>
    /// <returns>Generated strong password</returns>
    public static string GenerateStrongPassword(int length = 16)
    {
        return GeneratePassword(
            length: length,
            includeUppercase: true,
            includeLowercase: true,
            includeNumbers: true,
            includeSpecialChars: true,
            excludeSimilarChars: false,
            excludeAmbiguousChars: false
        );
    }

    /// <summary>
    /// Generate a PIN code (numbers only)
    /// </summary>
    /// <param name="length">PIN length (default: 6)</param>
    /// <returns>Generated PIN</returns>
    public static string GeneratePin(int length = 6)
    {
        return GeneratePassword(
            length: length,
            includeUppercase: false,
            includeLowercase: false,
            includeNumbers: true,
            includeSpecialChars: false
        );
    }

    /// <summary>
    /// Shuffle a string randomly
    /// </summary>
    private static string ShuffleString(string input)
    {
        char[] array = input.ToCharArray();
        int n = array.Length;
        
        for (int i = n - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (array[i], array[j]) = (array[j], array[i]);
        }
        
        return new string(array);
    }
}
