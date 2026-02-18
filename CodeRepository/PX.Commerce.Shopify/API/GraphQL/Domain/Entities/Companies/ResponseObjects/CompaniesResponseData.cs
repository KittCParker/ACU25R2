#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of companies.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CompaniesResponseData :
	EntitiesResponse<CompanyDataGQL, CompanyNode>,
	INodeListResponse<CompanyDataGQL>,
	IEdgesResponse<CompanyDataGQL, CompanyNode>
{
}
