using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.REST
{
	[CommerceDescription(ShopifyCaptions.PriceSet)]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PriceSet
	{
		[JsonProperty("shop_money", NullValueHandling = NullValueHandling.Ignore)]
		[CommerceDescription(ShopifyCaptions.ShopMoney, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public PresentmentPrice ShopMoney { get; set; }

		[JsonProperty("presentment_money", NullValueHandling = NullValueHandling.Ignore)]
		[CommerceDescription(ShopifyCaptions.PresentmentMoney, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
		public PresentmentPrice PresentmentMoney { get; set; }

		///<inheritdoc/>
		[JsonIgnore]
		public PresentmentPrice MoneyToUse { get =>
				string.Equals(ShopMoney?.CurrencyCode, OperationalCurrency) && !string.IsNullOrWhiteSpace(OperationalCurrency) ? ShopMoney : PresentmentMoney; }

		///<inheritdoc/>
		[JsonIgnore]
		public string OperationalCurrency { get; set; }
	}
}
