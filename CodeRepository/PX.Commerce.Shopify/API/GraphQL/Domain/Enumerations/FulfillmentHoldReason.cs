namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The reason for a fulfillment hold.
	/// https://shopify.dev/docs/api/admin-graphql/2024-10/mutations/fulfillmentOrderHold
	/// </summary>
	public class FulfillmentHoldReason
	{
		/// <summary>
		/// The fulfillment hold is applied because payment is pending.
		/// </summary>
		public const string AwaitingPayment = "AWAITING_PAYMENT";

		/// <summary>
		/// The fulfillment hold is applied because of return items not yet received during an exchange.
		/// </summary>
		public const string AwaitingReturnItems = "AWAITING_RETURN_ITEMS";

		/// <summary>
		/// The fulfillment hold is applied because of a high risk of fraud.
		/// </summary>
		public const string HighRiskOfFraud = "HIGH_RISK_OF_FRAUD";

		/// <summary>
		/// The fulfillment hold is applied because of an incorrect address.
		/// </summary>
		public const string IncorrectAddress = "INCORRECT_ADDRESS";

		/// <summary>
		/// The fulfillment hold is applied because inventory is out of stock.
		/// </summary>
		public const string InventoryOutOfStock = "INVENTORY_OUT_OF_STOCK";

		/// <summary>
		/// The fulfillment hold is applied because of a post purchase upsell offer.
		/// </summary>
		public const string OnlineStorePostPurchaseCrossSell = "ONLINE_STORE_POST_PURCHASE_CROSS_SELL";

		/// <summary>
		/// The fulfillment hold is applied for another reason.
		/// </summary>
		public const string Other = "OTHER";

		/// <summary>
		/// The fulfillment hold is applied because of an unknown delivery date.
		/// </summary>
		public const string UnknownDeliveryDate = "UNKNOWN_DELIVERY_DATE";
	}
}

