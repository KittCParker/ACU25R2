namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the different statuses of order transactions.
	/// For more information, visit: <see href="https://shopify.dev/docs/api/admin-graphql/latest/enums/OrderTransactionStatus">This link</see>.
	/// </summary>
	public static class OrderTransactionStatusGQL
	{
		/// <summary>
		/// Awaiting a response.
		/// </summary>
		public const string AwaitingResponse = "AWAITING_RESPONSE";

		/// <summary>
		/// There was an error while processing the transaction.
		/// </summary>
		public const string Error = "ERROR";

		/// <summary>
		/// The transaction failed.
		/// </summary>
		public const string Failure = "FAILURE";

		/// <summary>
		/// The transaction is pending.
		/// </summary>
		public const string Pending = "PENDING";

		/// <summary>
		/// The transaction succeeded.
		/// </summary>
		public const string Success = "SUCCESS";

		/// <summary>
		/// The transaction status is unknown.
		/// </summary>
		public const string Unknown = "UNKNOWN";
	}
}
