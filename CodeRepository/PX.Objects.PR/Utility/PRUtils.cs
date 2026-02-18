using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PR
{
	public static class PRUtils
	{
		public static decimal Round(decimal num, int precision = 2)
		{
			return Math.Round(num, precision, MidpointRounding.AwayFromZero);
		}

		public static decimal Round(decimal? num, int precision = 2)
		{
			return Round(num.GetValueOrDefault(), precision);
		}

		public static bool ParseBoolean(string value)
		{
			try
			{
				return bool.Parse(value);
			}
			catch (Exception exception)
			{
				throw new PXException(exception, Messages.BooleanParseError, value);
			}
		}

		public static bool ParseBoolean(string value, bool valueWhenEmpty)
		{
			return string.IsNullOrWhiteSpace(value) ? valueWhenEmpty : ParseBoolean(value);
		}

		public static bool? ParseNullableBoolean(string value)
		{
			return string.IsNullOrWhiteSpace(value) ? new bool?() : ParseBoolean(value);
		}

		public static int ParseInteger(string value)
		{
			try
			{
				return int.Parse(value);
			}
			catch (Exception exception)
			{
				throw new PXException(exception, Messages.IntegerParseError, value);
			}
		}

		public static int ParseInteger(string value, int valueWhenEmpty)
		{
			return string.IsNullOrWhiteSpace(value) ? valueWhenEmpty : ParseInteger(value);
		}

		public static int? ParseNullableInteger(string value)
		{
			return string.IsNullOrWhiteSpace(value) ? new int?() : ParseInteger(value);
		}

		public static decimal ParseDecimal(string value)
		{
			try
			{
				return decimal.Parse(value);
			}
			catch (Exception exception)
			{
				throw new PXException(exception, Messages.DecimalParseError, value);
			}
		}

		public static string Join(string separator, IEnumerable<string> values, string valuePrefix = "\"", string valueSuffix = "\"")
		{
			return string.Join(separator, values.Select(x => string.Concat(valuePrefix, x, valueSuffix)));
		}
	}
}
