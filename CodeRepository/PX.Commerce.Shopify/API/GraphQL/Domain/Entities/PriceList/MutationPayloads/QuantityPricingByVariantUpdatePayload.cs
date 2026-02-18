#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the quantityPricingByVariantUpdate  mutation.
	/// </summary>
	[GraphQLObject(MutationName = "quantityPricingByVariantUpdate")]
	public class QuantityPricingByVariantUpdatePayload : MutationPayload
	{
		/// <summary>
		/// A list of deleted variant IDs for quantity rules.
		/// </summary>
		[JsonProperty("productVariants")]
		[GraphQLField("productVariants", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
		public List<ProductVariantGQL> ProductVariants { get; set; }

		public class Arguments
		{
			[GraphQLArgument("priceListId", GraphQLConstants.ScalarType.ID, false)]
			public abstract class PriceListId { }

			[GraphQLArgument("input", "QuantityPricingByVariantUpdateInput", false)]
			public abstract class Input { }
		}
	}
}
