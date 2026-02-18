using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// A monetary value with currency.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class Money
	{
		/// <summary>
		/// Decimal money amount.
		/// </summary>
		[JsonProperty("amount")]
		[GraphQLField("amount", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Decimal)]
		[CommerceDescription(ShopifyCaptions.Amount, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public decimal? Amount { get; set; }

		/// <summary>
		/// Currency of the money.
		/// </summary>
		[JsonProperty("currencyCode")]
		[GraphQLField("currencyCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		[CommerceDescription(ShopifyCaptions.CurrencyCode, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public string CurrencyCode { get; set; }
	}
}
