#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of delivery profiles.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CatalogsResponseData :
	EntitiesResponse<CompanyLocationCatalogGQL, CatalogNode>,
	INodeListResponse<CompanyLocationCatalogGQL>,
	IEdgesResponse<CompanyLocationCatalogGQL, CatalogNode>
{
}
