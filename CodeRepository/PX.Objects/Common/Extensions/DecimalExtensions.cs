using PX.Objects.IN;
using System;

namespace PX.Objects.Common.Extensions
{
	public static class DecimalExtensions
	{
		public static bool IsNonZero(this decimal? number) 
			=> (number ?? 0m) != 0m;

		public static bool IsNullOrZero(this decimal? number)
			=> number == null || number == 0m;

		public static string ToFormattedString(this decimal? number)
		{
			if (!number.HasValue)
				throw new ArgumentNullException(nameof(number));

			return number.Value.ToString($"F{CommonSetupDecPl.Qty}");
		}
	}
}
