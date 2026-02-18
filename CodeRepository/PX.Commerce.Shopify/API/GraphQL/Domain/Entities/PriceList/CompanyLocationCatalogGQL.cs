using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[CommerceDescription(ShopifyCaptions.Catalog)]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[GraphQLObject(NodeName = "catalog", ConnectionName = "catalogs")]
	public class CompanyLocationCatalogGQL: BCAPIEntity, INode
	{
		/// <summary>
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string Id { get; set; }

		/// <summary>
		/// The price list associated with the catalog.
		/// </summary>
		[JsonProperty("priceList")]
		[GraphQLField("priceList", GraphQLConstants.DataType.Object, typeof(PriceListGQL))]
		public PriceListGQL PriceList { get; set; }

		/// <summary>
		/// A group of products and collections that's published to a catalog.
		/// </summary>
		[JsonProperty("publication", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("publication", GraphQLConstants.DataType.Object, typeof(PublicationGQL))]
		public PublicationGQL Publication { get; set; }

		/// <summary>
		/// The status of the catalog.
		/// </summary>
		[JsonProperty("status")]
		[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Status { get; set; }

		/// <summary>
		/// The name of the catalog.
		/// </summary>
		[JsonProperty("title")]
		[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Title { get; set; }
	}
}
