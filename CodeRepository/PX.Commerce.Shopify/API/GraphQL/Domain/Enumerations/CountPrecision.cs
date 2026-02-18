namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Precision of count, how exact is the value.
	/// </summary>
	public static class CountPrecision
	{
		/// <summary>
		/// The count is at least the value. A limit was imposed and reached.
		/// </summary>
		public const string AtLeast = "AT_LEAST";

		/// <summary>
		/// The count is exactly the value.
		/// </summary>
		public const string Exact = "EXACT";
	}
}
