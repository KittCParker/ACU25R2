#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of locations.
/// </summary>
public class LocationsResponseData :
	EntitiesResponse<LocationGQL, LocationGQLNode>,
	INodeListResponse<LocationGQL>,
	IEdgesResponse<LocationGQL, LocationGQLNode>
{
}
