namespace PX.Objects.CA.BankFeed
{
	public class ImportResult
	{
		public bool IsOk { get; set; }
		public int TransactionIndex { get; set; }
		public string LastUpdatedStatementRefNbr { get; set; }
		public BankFeedImportException ImportException { get; set; }
	}
}
