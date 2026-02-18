using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PriceListAdjustmentGQL : BCAPIEntity
	{
		/// <summary>
		/// The type of price adjustment, such as percentage increase or decrease.
		/// </summary>
		[JsonProperty("type")]
		[GraphQLField("type", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Type { get; set; }

		/// <summary>
		/// The value of price adjustment, where positive numbers reduce the prices and negative numbers increase them.
		/// </summary>
		[JsonProperty("value")]
		[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Decimal)]
		public decimal? Value { get; set; }
	}
}
