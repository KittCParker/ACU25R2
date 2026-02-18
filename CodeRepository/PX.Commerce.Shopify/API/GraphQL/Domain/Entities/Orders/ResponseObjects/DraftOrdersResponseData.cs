#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of draft orders.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class DraftOrdersResponseData :
	EntitiesResponse<DraftOrderDataGQL, DraftOrderNode>,
	INodeListResponse<DraftOrderDataGQL>,
	IEdgesResponse<DraftOrderDataGQL, DraftOrderNode>
{
}
