using Newtonsoft.Json;
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// A setting for a presentment currency.
	/// </summary>
	[GraphQLObject(ConnectionName = "currencySettings")]
	public class CurrencySettingGQL : BCAPIEntity
	{
		/// <summary>
		/// The currency's ISO code.
		/// </summary>
		[JsonProperty("currencyCode")]
		[GraphQLField("currencyCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string CurrencyCode { get; set; }

		/// <summary>
		/// The full name of the currency.
		/// </summary>
		[JsonProperty("currencyName")]
		[GraphQLField("currencyName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string CurrencyName { get; set; }

		/// <summary>
		/// Whether the currency is enabled or not. An enabled currency setting is visible to buyers and allows orders to be generated with that currency as presentment.
		/// </summary>
		[JsonProperty("enabled")]
		[GraphQLField("enabled", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
		public bool Enabled { get; set; }

		/// <summary>
		/// The date and time when the active exchange rate for the currency was last modified. It can be the automatic rate's creation date, or the manual rate's last updated at date if active.
		/// </summary>
		[JsonProperty("rateUpdatedAt")]
		[GraphQLField("rateUpdatedAt", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.DateTime)]
		public DateTime? RateUpdatedAt { get; set; }
	}
}
