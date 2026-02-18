#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for an inventory weight.
/// </summary>
[CommerceDescription(ShopifyCaptions.Weight, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
public class WeightGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the unit of measurement for value.
	/// </summary>
	/// <value>The unit of measurement for value.</value>
	/// <remarks>The enum for the field is <see cref="WeightUnitGQL"/>.</remarks>
	[JsonProperty("unit")]
	[GraphQLField("unit", GraphQLConstants.DataType.Enum, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.WeightUnit, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Unit { get; set; }

	/// <summary>
	/// Gets or sets the weight value using the unit system specified with unit.
	/// </summary>
	/// <value>The weight value using the unit system specified with unit.</value>
	[JsonProperty("value")]
	[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Decimal)]
	[CommerceDescription(ShopifyCaptions.Value, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal? Value { get; set; }

	/// <summary>
	/// Defines if the instance is empty.
	/// </summary>
	[JsonIgnore]
	public bool IsEmpty => string.IsNullOrWhiteSpace(this.Unit) && !this.Value.HasValue;
}
