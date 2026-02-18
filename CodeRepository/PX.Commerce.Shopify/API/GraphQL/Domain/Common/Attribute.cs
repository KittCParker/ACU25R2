using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a generic custom attribute.
/// </summary>
public class Attribute
{
	/// <summary>
	/// Key or name of the attribute.
	/// </summary>
	[JsonProperty("key")]
	[GraphQLField("key", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Name, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string Name { get; set; }

	/// <summary>
	/// Value of the attribute.
	/// </summary>
	[JsonProperty("value")]
	[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Value, FieldFilterStatus.Skipped, FieldMappingStatus.ImportAndExport)]
	public string Value { get; set; }
}
