namespace PX.Commerce.BigCommerce.API.REST
{
	public class OrderPaymentEvent
	{
		/// <summary>
		/// The authorization and capture of a payment performed in one single step.
		/// </summary>
		public const string Purchase = "purchase";

		/// <summary>
		/// Money that the customer has agreed to pay.
		/// </summary>
		public const string Authorization = "authorization";

		/// <summary>
		/// A transfer of money that was reserved during the authorization of a shop.
		/// </summary>
		public const string Capture = "capture";

		/// <summary>
		/// The partial or full return of captured money to the customer.
		/// </summary>
		public const string Refund = "refund";

		/// <summary>
		/// The cancellation of a pending authorization or capture.
		/// </summary>
		public const string Void = "void";

		public const string Pending = "pending";
		public const string Finalization = "finalization";
	}
}
