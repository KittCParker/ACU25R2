using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PriceListPriceGQL : BCAPIEntity
	{
		public class Arguments
		{
			[GraphQLArgument("originType", "PriceListPriceOriginType")]
			public abstract class OriginType { }
		}

		/// <summary>
		/// The currency for fixed prices associated with this price list.
		/// </summary>
		[JsonProperty("compareAtPrice")]
		[GraphQLField("compareAtPrice", GraphQLConstants.DataType.Object, typeof(Money))]
		public Money CompareAtPrice { get; set; }

		/// <summary>
		/// The origin of a price, either fixed (defined on the price list) or relative (calculated using a price list adjustment configuration).
		/// </summary>
		[JsonProperty("originType")]
		[GraphQLField("originType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string OriginType { get; set; }

		/// <summary>
		/// The price of the product variant on this price list.
		/// </summary>
		[JsonProperty("price")]
		[GraphQLField("price", GraphQLConstants.DataType.Object, typeof(Money))]
		public Money Price { get; set; }

		/// <summary>
		/// The product variant associated with this price.
		/// </summary>
		[JsonProperty("variant")]
		[GraphQLField("variant", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
		public ProductVariantGQL Variant { get; set; }

		/// <summary>
		/// A list of prices associated with the price list.
		/// </summary>
		[JsonProperty("quantityPriceBreaks", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("quantityPriceBreaks", GraphQLConstants.DataType.Connection, typeof(QuantityPriceBreakGQL))]
		public Connection<QuantityPriceBreakGQL> QuantityPriceBreaks { get; set; }

		public IEnumerable<QuantityPriceBreakGQL> QuantityPriceBreaksList { get => QuantityPriceBreaks?.Nodes; }
	}
}
