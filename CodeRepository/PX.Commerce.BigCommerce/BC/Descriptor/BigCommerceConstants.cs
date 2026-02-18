namespace PX.Commerce.BigCommerce
{
	/// <summary>
	/// Contains constant values used throughout the BigCommerce integration.
	/// </summary>
	public static class BigCommerceConstants
	{
		public const string BigCommerceConnector = "BCC";
		public const string BigCommerceName = "Big Commerce";

		//Availability Values
		public const string AvailabilityAvailable = "available";
		public const string AvailabilityDisabled = "disabled";
		public const string AvailabilityPreOrder = "preorder";
		//Inventory Tracking Values
		public const string InventoryTrackingProduct = "product";
		public const string InventoryTrackingVariant = "variant";
		public const string InventoryTrackingNone = "none";
		//Sales Order Constants
		public const string CustomerNotesNoteLabel = "Customer Notes:";
		public const string StaffNotesNoteLabel = "Staff Notes:";

		//HTTP Responses
		/// <summary>
		/// Typically indicates that a partial failure has occurred, such as when a POST or PUT request is successful, but saving the URL has failed.
		/// </summary>
		public const string HttpPartialSuccess = "207";
		/// <summary>
		/// This is the result of missing required fields, or of invalid data.
		/// </summary>
		public const string HttpInvalidData = "422";

		public static class Headers
		{
			public const string RateLimitResetMs = "X-Rate-Limit-Time-Reset-Ms";
			public const string RateLimitWindowMs = "X-Rate-Limit-Time-Window-Ms";
			public const string AuthClient = "X-Auth-Client";
			public const string AuthToken = "X-Auth-Token";
		}
	}
}
