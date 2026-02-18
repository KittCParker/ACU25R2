#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[GraphQLObject(TypeNameInNodeInterface = "QuantityPriceBreak")]
	public class QuantityPriceBreakGQL : BCAPIEntity, INode
	{
		/// <summary>
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string? Id { get; set; }

		/// <summary>
		/// The minimum required quantity for a variant to qualify for this price.
		/// </summary>
		[JsonProperty("minimumQuantity")]
		[GraphQLField("minimumQuantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int MinimumQuantity { get; set; }

		/// <summary>
		/// The price of the product variant when its quantity meets the break's minimum quantity.
		/// </summary>
		[JsonProperty("price")]
		[GraphQLField("price", GraphQLConstants.DataType.Object, typeof(Money))]
		public Money? Price { get; set; }
	}
}
