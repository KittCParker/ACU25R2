using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// A collection of monetary values in their respective currencies.
	/// Typically used in the context of multi-currency pricing and transactions, when an amount in the shop's currency is converted to the customer's currency of choice (the presentment currency).
	/// </summary>
	[CommerceDescription(ShopifyCaptions.MoneyBag)]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class MoneyBag
	{
		/// <summary>
		/// Amount in presentment currency.
		/// </summary>
		[JsonProperty("presentmentMoney")]
		[GraphQLField("presentmentMoney", GraphQLConstants.DataType.Object, typeof(Money))]
		[CommerceDescription(ShopifyCaptions.PresentmentMoney, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public Money PresentmentMoney { get; set; } = new Money();

		/// <summary>
		/// Amount in shop currency.
		/// </summary>
		[JsonProperty("shopMoney")]
		[GraphQLField("shopMoney", GraphQLConstants.DataType.Object, typeof(Money))]
		[CommerceDescription(ShopifyCaptions.ShopMoney, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public Money ShopMoney { get; set; } = new Money();

		///<inheritdoc/>
		[JsonIgnore]
		public Money MoneyToUse {
			get => string.Equals(ShopMoney?.CurrencyCode, OperationalCurrency) && !string.IsNullOrWhiteSpace(OperationalCurrency) ? ShopMoney : PresentmentMoney;
		}

		///<inheritdoc/>
		[JsonIgnore]
		public string OperationalCurrency { get; set; }

		/// <summary>
		/// Create the MoneyBag with Presentment currency
		/// </summary>
		/// <param name="amount">Amount</param>
		/// <param name="currencyCode">Currency code</param>
		/// <returns>The MoneyBag instance</returns>
		public MoneyBag SetPresentmentMoney(decimal? amount, string currencyCode)
		{
			UpdateOrCreateMoneyBag(PresentmentMoney, amount, currencyCode);
			return this;
		}

		/// <summary>
		/// Create the MoneyBag with Shop currency
		/// </summary>
		/// <param name="amount">Amount</param>
		/// <param name="currencyCode">Currency code</param>
		/// <returns>The MoneyBag instance</returns>
		public MoneyBag SetShopMoney(decimal? amount, string currencyCode)
		{
			UpdateOrCreateMoneyBag(ShopMoney, amount, currencyCode);
			return this;
		}

		private void UpdateOrCreateMoneyBag(Money moneyBag, decimal? amount, string currencyCode)
		{
			moneyBag ??= new();
			moneyBag.CurrencyCode = currencyCode;
			moneyBag.Amount = amount ?? decimal.Zero;
		}
	}
}
