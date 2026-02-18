#nullable enable

namespace PX.Commerce.Shopify;

/// <summary>
/// Defines the list of available values for weight unit of measures that ERP provides.
/// </summary>
public static class ERPWeightUnitOfMeasureId
{
	/// <summary>
	/// Stores a constant value for the gram ERP weight unit of measure.
	/// </summary>
	public const string GramUnit = "G";

	/// <summary>
	/// Stores a constant value for the kilogram ERP weight unit of measure.
	/// </summary>
	public const string KilogramUnit = "KG";

	/// <summary>
	/// Stores a constant value for the ounce ERP weight unit of measure.
	/// </summary>
	public const string OunceUnit = "OZ";

	/// <summary>
	/// Stores a constant value for the pound ERP weight unit of measure.
	/// </summary>
	public const string PoundUnit = "POUND";

	/// <summary>
	/// Stores a constant value for the pound (singular) unit of measure (e.g., "lb").
	/// </summary>
	public const string PoundSingularUnit = "LB";

	/// <summary>
	/// Stores a constant value for the pound (plural) unit of measure (e.g., "lbs").
	/// </summary>
	public const string PoundPluralUnit = "LBS";
}
