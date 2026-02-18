#nullable enable

namespace PX.Commerce.Shopify.Utilities;

/// <summary>
/// Represents a filter for searching a substitution value for tax ID.
/// </summary>
public class TaxNameSubstitutionFilter
{
	/// <summary>
	/// Gets or sets a tax substitution list id.
	/// </summary>
	public string? TaxSubstitutionListID { get; set; }

	/// <summary>
	/// Gets or sets a tax id for substitute.
	/// </summary>
	public string? TaxID { get; set; }

	/// <summary>
	/// Gets or sets a tax rate the substituted tax should match.
	/// </summary>
	public decimal TaxRate { get; set; }

	/// <summary>
	/// Gets or sets a country code the substituted tax should match.
	/// </summary>
	public string? CountryCode { get; set; }

	/// <summary>
	/// Gets or sets a province code the substituted tax should match.
	/// </summary>
	public string? ProvinceCode { get; set; }
}
