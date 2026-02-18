namespace PX.Objects.CA.BankFeed.DataSync
{
	/// <summary>
	/// Record code (position 1 in every line)
	/// </summary>
	public static class BAIRecordType
	{
		public const int FileHeader = 1;
		public const int GroupHeader = 2;
		public const int AccountAndSummary = 3;
		public const int TransactionDetail = 16;
		public const int Continuation = 88;
		public const int AccountTrailer = 49;
		public const int GroupTrailer = 98;
		public const int FileTrailer = 99;
	}
}
