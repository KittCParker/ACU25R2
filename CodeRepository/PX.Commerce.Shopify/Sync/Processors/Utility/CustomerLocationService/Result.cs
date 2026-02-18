#nullable enable

using PX.Data;
using PX.Objects.CR;
using Address = PX.Objects.CR.Address;
using Contact = PX.Objects.CR.Contact;
using Customer = PX.Objects.AR.Customer;

namespace PX.Commerce.Shopify.Sync.Processors.Utility;

/// <summary>
/// Represents the result of resolving billing and shipping information for a customer order.
/// </summary>
public class Result
{
	/// <summary>
	/// Gets or sets the billing result, containing the customer, address, and contact information.
	/// </summary>
	public PXResult<Customer, Address, Contact> BillingResult { get; set; }

	/// <summary>
	/// Gets or sets the shipping result, containing the location, address, and contact information.
	/// </summary>
	public PXResult<Location, Address, Contact> ShippingResult { get; set; }
}
