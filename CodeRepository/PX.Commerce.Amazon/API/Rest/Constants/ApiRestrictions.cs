namespace PX.Commerce.Amazon.API.Rest.Constants
{
	/// <summary>
	/// Holds the values for Amazon API restrictions.
	/// </summary>
	public static class ApiRestrictions
	{
		/// <summary>
		/// Holds a constant value number of minutes from now we can fetch the financial event groups.
		/// </summary>
		public const int FinancialGroupMinutesLimit = -3;

		/// <summary>
		/// Holds a constant value for a number of days for finacial event group filtering.
		/// </summary>
		public const int FinancialGroupDaysLimit = 180;
	}
}
