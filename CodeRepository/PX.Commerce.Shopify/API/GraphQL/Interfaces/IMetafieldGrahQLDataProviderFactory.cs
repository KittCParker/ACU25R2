
namespace PX.Commerce.Shopify.API.GraphQL
{
	public interface IMetafieldsDataProviderFactory
	{
		IMetafieldsGQLDataProvider CreateInstance(SPGraphQLAPIClient service);
	}
}
