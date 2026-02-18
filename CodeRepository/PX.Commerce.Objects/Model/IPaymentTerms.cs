#nullable enable

namespace PX.Commerce.Objects;

/// <summary>
/// Represents an external payment terms that is used to provide mapping to payment terms in Acumatica ERP
/// </summary>	
public interface IPaymentTerms
{
	/// <summary>
	/// A globally-unique ID.
	/// </summary>
	string? Id { get; set; }
	/// <summary>
	/// Payment terms description
	/// </summary>	
	string? Description { get; set; }

	/// <summary>
	/// Payment terms name
	/// </summary>	
	string? Name { get; set; }

	/// <summary>
	/// The type of the payment terms template.
	/// </summary>	
	string? PaymentTermsType { get; set; }
}
