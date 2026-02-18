#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of fulfillment orders.
/// </summary>
public class FulfillmentOrdersGQLResponseData :
	EntitiesResponse<FulfillmentOrderGQL, FulfillmentOrderGQLNode>,
	INodeListResponse<FulfillmentOrderGQL>,
	IEdgesResponse<FulfillmentOrderGQL, FulfillmentOrderGQLNode>
{
}
