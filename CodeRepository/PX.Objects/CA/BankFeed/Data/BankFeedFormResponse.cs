using System.Collections.Generic;

namespace PX.Objects.CA.BankFeed
{
	internal class BankFeedFormResponse
	{
		public string AccessToken { get; set; }
		public string ItemID { get; set; }
		public string InstitutionName { get; set; }
		public string InstitutionID { get; set; }
		public IEnumerable<BankFeedAccount> Accounts { get; set; }
	}
}
