using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[GraphQLObject(NodeName = "priceList", ConnectionName = "priceLists")]
	public class PriceListGQL : BCAPIEntity, INode
	{
		/// <summary>
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string Id { get; set; }

		/// <summary>
		/// The currency for fixed prices associated with this price list.
		/// </summary>
		[JsonProperty("currency")]
		[GraphQLField("currency", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Currency { get; set; }

		/// <summary>
		/// The catalog associated with the price list.
		/// </summary>
		[JsonProperty("catalog")]
		[GraphQLField("catalog", GraphQLConstants.DataType.Object, typeof(CompanyLocationCatalogGQL))]
		public CompanyLocationCatalogGQL Catalog { get; set; }

		/// <summary>
		/// The number of fixed prices on the price list.
		/// </summary>
		[JsonProperty("fixedPricesCount")]
		[GraphQLField("fixedPricesCount", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int FixedPricesCount { get; set; }

		/// <summary>
		/// The unique name of the price list, used as a human-readable identifier.
		/// </summary>
		[JsonProperty("name")]
		[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Name { get; set; }

		/// <summary>
		/// Relative adjustments to other prices.
		/// </summary>
		[JsonProperty("parent")]
		[GraphQLField("parent", GraphQLConstants.DataType.Object, typeof(PriceListParentGQL))]
		public PriceListParentGQL PriceListParent { get; set; }

		/// <summary>
		/// A list of prices associated with the price list.
		/// </summary>
		[JsonProperty("prices", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("prices", GraphQLConstants.DataType.Connection, typeof(PriceListPriceGQL))]
		public Connection<PriceListPriceGQL> Prices { get; set; }

		public IEnumerable<PriceListPriceGQL> PricesList { get => Prices?.Nodes; }

		/// <summary>
		/// A list of prices associated with the price list.
		/// </summary>
		[JsonProperty("quantityRules", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("quantityRules", GraphQLConstants.DataType.Connection, typeof(QuantityRulesGQL))]
		public Connection<QuantityRulesGQL> QuantityRules { get; set; }

		public IEnumerable<QuantityRulesGQL> QuantityRulesList { get => QuantityRules?.Nodes; }
	}
}
