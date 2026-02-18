#nullable enable

using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.Utilities;

/// <summary>
/// Extensions dedicated to the <see cref="MailingAddress"/> class.
/// </summary>
public static class MailingAddressExtensions
{
	/// <summary>
	/// Determines whether two <see cref="MailingAddress"/> instances are equivalent based on their normalized values.
	/// </summary>
	/// <param name="address1">The first address to compare.</param>
	/// <param name="address2">The second address to compare.</param>
	/// <returns><c>true</c> if the addresses are equivalent; otherwise, <c>false</c>.</returns>
	public static bool IsEquivalentTo(this MailingAddress address1, MailingAddress address2)
	{
		if (address1.Id.IsEqualIgnoreCase(address2.Id))
			return true;

		return address1.City.IsEqualIgnoreCase(address2.City)
			&& address1.CountryCode.IsEqualIgnoreCase(address2.CountryCode)
			&& address1.Phone.IsEqualIgnoreCase(address2.Phone)
			&& address1.ProvinceCode.IsEqualIgnoreCase(address2.ProvinceCode)
			&& address1.Address1.IsEqualIgnoreCase(address2.Address1)
			&& address1.Address2.IsEqualIgnoreCase(address2.Address2)
			&& address1.Zip.IsEqualIgnoreCase(address2.Zip)
			&& address1.Company.IsEqualIgnoreCase(address2.Company);
	}
}
