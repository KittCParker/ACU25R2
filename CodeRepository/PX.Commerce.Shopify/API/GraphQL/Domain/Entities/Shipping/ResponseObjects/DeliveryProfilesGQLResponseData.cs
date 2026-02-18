#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of delivery profiles.
/// </summary>
public class DeliveryProfilesGQLResponseData :
	EntitiesResponse<DeliveryProfileGQL, DeliveryProfileGQLNode>,
	INodeListResponse<DeliveryProfileGQL>,
	IEdgesResponse<DeliveryProfileGQL, DeliveryProfileGQLNode>
{
}
