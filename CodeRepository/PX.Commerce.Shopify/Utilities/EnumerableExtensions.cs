#nullable enable

using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.Utilities;

/// <summary>
/// Provides a set of extensions methods for <see cref="IEnumerable{T}"/>.
/// </summary>
public static class EnumerableExtensions
{
	/// <summary>
	/// Compares two sequences and returns if they have same values ignoring order and considering duplicates.
	/// </summary>
	/// <param name="collection1">The first collection to compare</param>
	/// <param name="collection2">The second collection to compare.</param>
	/// <returns>True if both collections contains the same elements with the same frequency, regardless of order. Otherwise, returns False. </returns>
	public static bool IsSequenceEqualTo(this IEnumerable<string> collection1, IEnumerable<string> collection2)
	{
		if (collection1 == collection2 || (collection1 is null && collection2 is null)) return true;
		if (collection1 is null || collection2 is null) return false;

		return collection1.OrderBy(x => x).SequenceEqual(collection2.OrderBy(y => y));
	}
}
