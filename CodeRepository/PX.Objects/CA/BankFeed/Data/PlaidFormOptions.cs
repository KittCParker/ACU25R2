using PX.Data;

namespace PX.Objects.CA.BankFeed
{
	internal class PlaidFormOptions : PXPluginRedirectOptions
	{
		public const string ConnectMode = "Connect";
		public const string UpdateMode = "Update";

		public override string Path
		{
			get { return "plugins/bank-feed/qp-plaid"; }
		}
		public override string TagName
		{
			get { return "qp-plaid"; }
		}
		public string Token { get; set; }
		public string Mode { get; set; }
	}

}
