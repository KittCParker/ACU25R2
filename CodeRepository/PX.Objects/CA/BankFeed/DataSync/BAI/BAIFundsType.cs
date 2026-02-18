namespace PX.Objects.CA.BankFeed.DataSync
{
	/// <summary>
	/// Code of funds type (record 16, position 4)
	/// </summary>
	public static class BAIFundsType
	{
		public const string Unknown = "Z";
		public const string ImmediateAvailability = "0";
		public const string OneDayAvailability = "1";
		public const string TwoOrMoreDaysAvailability = "2";
		public const string DistributedAvailability = "S";
		public const string ValueDated = "V";
	}
}
