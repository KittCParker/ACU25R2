namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// https://shopify.dev/docs/api/admin-graphql/2024-10/enums/OrderCancelReason
	/// </summary>
	public static class OrderCancelReason
	{
		public const string Customer = "CUSTOMER";

		public const string Declined = "DECLINED";

		public const string Fraud = "FRAUD";

		public const string Inventory = "INVENTORY";

		public const string Other = "OTHER";

		public const string Staff = "STAFF";
	}
}

