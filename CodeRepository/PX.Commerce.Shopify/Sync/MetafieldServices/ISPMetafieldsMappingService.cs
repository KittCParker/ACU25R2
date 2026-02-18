using PX.Commerce.Shopify.API.GraphQL;
using System;
using System.Collections.Generic;
using PX.Commerce.Shopify.API.REST;

namespace PX.Commerce.Shopify
{
	public interface ISPMetafieldsMappingService
	{
		ShopifyMetafieldType DefaultMetafieldType { get; }
		MetafieldValue GetFormattedMetafieldValue(string entityType, string ns, string key, string fieldValue);

		Tuple<string, string> CorrectMetafieldName(string entityType, string nameSpaceField, string keyField, IEnumerable<MetafieldGQL> metafields);
	}
}
