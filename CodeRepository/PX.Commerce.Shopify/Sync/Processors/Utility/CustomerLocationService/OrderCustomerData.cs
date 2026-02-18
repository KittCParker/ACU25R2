#nullable enable

namespace PX.Commerce.Shopify.Sync.Processors.Utility;

/// <summary>
/// Represents customer data associated with an order.
/// </summary>
public class OrderCustomerData
{
	/// <summary>
	/// Gets or sets the email address 
	/// </summary>
	public string? Email { get; set; }

	/// <summary>
	/// Gets or sets the customer's phone number.
	/// </summary>
	public string? Phone { get; set; }

	/// <summary>
	/// Gets or sets the customer's email address.
	/// </summary>
	public string? CustomerEmail { get; set; }

	/// <summary>
	/// Gets or sets the customer's phone number.
	/// </summary>
	public string? CustomerPhone { get; set; }

	/// <summary>
	/// Gets or sets the customer's first name.
	/// </summary>
	public string? CustomerFirstName { get; set; }

	/// <summary>
	/// Gets or sets the customer's last name.
	/// </summary>
	public string? CustomerLastName { get; set; }

	/// <summary>
	/// Gets or sets the external customer identifier (e.g., from Shopify).
	/// </summary>
	public string? ExternalCustomerId { get; set; }

	/// <summary>
	/// Gets or sets the ERP customer identifier.
	/// </summary>
	public string? ERPCustomerID { get; set; }
}
