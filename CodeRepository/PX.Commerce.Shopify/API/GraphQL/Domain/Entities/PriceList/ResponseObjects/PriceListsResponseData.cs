#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of price list.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PriceListsResponseData :
	EntitiesResponse<PriceListGQL, PriceListNode>,
	INodeListResponse<PriceListGQL>,
	IEdgesResponse<PriceListGQL, PriceListNode>
{
}
