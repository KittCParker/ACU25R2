#nullable enable
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The valid values for the GQL query comparison operators.
/// </summary>
public enum QueryComparisonOperator
{
	/// <summary>
	/// The GQL query operator ':'.
	/// </summary>
	[Description(":")]
	Equal,

	/// <summary>
	/// The GQL query operator '>'.
	/// </summary>
	[Description(":>")]
	GreaterThan,

	/// <summary>
	/// The GQL query operator '<'.
	/// </summary>
	[Description(":<")]
	LessThan,

	/// <summary>
	/// The GQL query operator '>='.
	/// </summary>
	[Description(":>=")]
	GreaterThanOrEqual,

	/// <summary>
	/// The GQL query operator '<='.
	/// </summary>
	[Description(":<=")]
	LessThanOrEqual
}
