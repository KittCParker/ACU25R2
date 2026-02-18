#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// An input collection of monetary values in their respective currencies.
	/// Represents an amount in the shop's currency and the amount as converted to the customer's currency of choice (the presentment currency).
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class MoneyBagInput
	{
		/// <summary>
		/// Amount in presentment currency.
		/// </summary>
		[JsonProperty("presentmentMoney")]
		public MoneyInput? PresentmentMoney { get; set; }

		/// <summary>
		/// Amount in shop currency.
		/// </summary>
		[JsonProperty("shopMoney", Required = Required.Always)]
		public MoneyInput? ShopMoney { get; set; }
	}
}
