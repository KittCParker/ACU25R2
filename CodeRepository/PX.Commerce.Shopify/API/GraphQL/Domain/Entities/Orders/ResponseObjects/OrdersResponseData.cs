#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of orders.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrdersResponseData :
	EntitiesResponse<OrderDataGQL, OrderNode>,
	INodeListResponse<OrderDataGQL>,
	IEdgesResponse<OrderDataGQL, OrderNode>
{
}
