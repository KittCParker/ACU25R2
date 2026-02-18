#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents is a third party warehouse that prepares and ships orders on behalf of the store owner.
/// Fulfillment services charge a fee to package and ship items and update product inventory levels.
/// Some well known fulfillment services with Shopify integrations include: Amazon, Shipwire, and Rakuten.
/// When an app registers a new FulfillmentService on a store, Shopify automatically creates a Location that's associated to the fulfillment service.
/// </summary>
public class FulfillmentServiceGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the name of the fulfillment service as seen by merchants.
	/// </summary>
	[JsonProperty("serviceName")]
	[GraphQLField("serviceName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Name, FieldFilterStatus.Skipped, FieldMappingStatus.Export)]
	public string? ServiceName { get; set; }
}
