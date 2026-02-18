#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of fulfillments.
/// </summary>
public class FulfillmentsGQLResponseData :
	EntitiesResponse<FulfillmentGQL, FulfillmentGQLNode>,
	INodeListResponse<FulfillmentGQL>,
	IEdgesResponse<FulfillmentGQL, FulfillmentGQLNode>
{
}
