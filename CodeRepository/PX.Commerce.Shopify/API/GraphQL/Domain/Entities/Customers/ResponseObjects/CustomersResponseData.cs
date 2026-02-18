#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of customers.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CustomersResponseData :
	EntitiesResponse<CustomerDataGQL, CustomerNode>,
	INodeListResponse<CustomerDataGQL>,
	IEdgesResponse<CustomerDataGQL, CustomerNode>
{
}
