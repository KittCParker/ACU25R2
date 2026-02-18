using System;

namespace PX.Objects.CA.BankFeed
{
	public class LoadTransactionsData
	{
		public enum Order { AscDate, DescDate, CustomAccountAscDate} 
		public DateTime StartDate { get; set; }
		public DateTime EndDate { get; set; }
		public string[] AccountsID { get; set; }
		public int? TransactionsLimit { get; set; }
		public bool TestMode { get; set; }
		public bool IgnoreDates { get; set; }
		public Order TransactionsOrder { get; set; } = Order.AscDate;
		public CABankFeedDetail[] Details { get; set; }
	}
}
