namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// https://shopify.dev/docs/api/admin-graphql/2023-04/enums/RefundLineItemRestockType
	/// </summary>
	public static class OrderRefundRestockTypeGQL
	{
		public const string Cancel = "CANCEL";
		public const string LegacyRestock = "LEGACY_RESTOCK";
		public const string NoRestock = "NO_RESTOCK";
		public const string Return = "RETURN";
	}
}

