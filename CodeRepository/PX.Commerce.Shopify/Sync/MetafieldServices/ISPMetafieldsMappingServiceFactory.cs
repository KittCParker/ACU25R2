using PX.Commerce.Shopify.API.GraphQL;

namespace PX.Commerce.Shopify
{ 
	public interface ISPMetafieldsMappingServiceFactory
	{
		ISPMetafieldsMappingService GetInstance(IMetafieldsGQLDataProvider dataProvider);
	}
}
