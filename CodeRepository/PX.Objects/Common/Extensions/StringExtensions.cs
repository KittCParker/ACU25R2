using System;

namespace PX.Objects.Common.Extensions
{
	public static class StringExtensions
	{
		public static string Capitalize(this string text)
		{
			if (string.IsNullOrEmpty(text))
				return text;
			
			return char.ToUpper(text[0]) + text.Substring(1);
		}

		/// <summary>
		/// Capitalizes the first character of the string and converts the remaining characters to lowercase.
		/// </summary>
		/// <param name="input">The input string to be formatted.</param>
		/// <returns>The formatted string with the first character capitalized and the remaining characters in lowercase.</returns>
		/// <exception cref="ArgumentNullException">Thrown if the input string is null.</exception>
		public static string CapitalizeFirstAndLowerRest(this string input)
		{
			if (input == null)
				throw new ArgumentNullException(nameof(input));

			if (input.Length == 0)
				return input; // Return empty string directly.

			if (input.Length == 1)
				return char.ToUpper(input[0]).ToString();

			return char.ToUpper(input[0]) + input[1..].ToLower();
		}

		/// <summary>
		/// Removes all leading occurrences of whitespace from the current string
		/// object. Does not throw an exception if string is null.
		/// </summary>
		/// <param name="str">The string object to remove leading whitespace from. Can safely be null.</param>
		/// <returns>The string that remains after all occurrences of leading whitespace are removed 
		/// from <paramref name="str"/>, or null if <paramref name="str"/> was null itself.</returns>
		public static string SafeTrimStart(this string str)
        {
            if (str == null)
                return str;

            return str.TrimStart();
        }
    }
}
