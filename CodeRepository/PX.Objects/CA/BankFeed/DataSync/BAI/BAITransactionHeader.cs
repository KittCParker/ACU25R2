using System;

namespace PX.Objects.CA.BankFeed.DataSync
{
	/// <summary>
	/// Information necessary for creating transaction
	/// </summary>
	public class BAITransactionHeader
	{
		public string FileIdentificationNumber { get; set; }
		public string FileCreationDate { get; set; }
		public DateTime CurrentDate { get; set; }
		public string CurrentAccount { get; set; }
		public string AccountCurrencyCode { get; set; }
		public int DecimalPlaces { get; set; }
	}
}
