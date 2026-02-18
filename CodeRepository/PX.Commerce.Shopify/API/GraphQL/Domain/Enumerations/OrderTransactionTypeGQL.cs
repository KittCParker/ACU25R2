namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the different kinds of order transactions.
	/// For more information, visit: <see href="https://shopify.dev/docs/api/admin-graphql/latest/enums/OrderTransactionKind">This link</see>.
	/// </summary>
	public static class OrderTransactionTypeGQL
	{
		/// <summary>
		/// An amount reserved against the cardholder's funding source. Money does not change hands until the authorization is captured.
		/// </summary>
		public const string Authorization = "AUTHORIZATION";

		/// <summary>
		/// A transfer of the money that was reserved by an authorization.
		/// </summary>
		public const string Capture = "CAPTURE";

		/// <summary>
		/// The money returned to the customer when they've paid too much during a cash transaction.
		/// </summary>
		public const string Change = "CHANGE";

		/// <summary>
		/// An authorization for a payment taken with an EMV credit card reader.
		/// </summary>
		public const string EmvAuthorization = "EMV_AUTHORIZATION";

		/// <summary>
		/// A partial or full return of captured funds to the cardholder. A refund can happen only after a capture is processed.
		/// </summary>
		public const string Refund = "REFUND";

		/// <summary>
		/// An authorization and capture performed together in a single step.
		/// </summary>
		public const string Sale = "SALE";

		/// <summary>
		/// A suggested refund transaction that can be used to create a refund.
		/// </summary>
		public const string SuggestedRefund = "SUGGESTED_REFUND";

		/// <summary>
		/// A cancellation of an authorization transaction.
		/// </summary>
		public const string Void = "VOID";
	}
}
