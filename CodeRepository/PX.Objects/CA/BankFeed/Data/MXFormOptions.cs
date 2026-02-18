using PX.Data;

namespace PX.Objects.CA.BankFeed
{
	internal class MXFormOptions : PXPluginRedirectOptions
	{
		public const string ConnectMode = "Connect";
		public const string UpdateMode = "Update";

		public override string Path
		{
			get { return "plugins/bank-feed/qp-mx"; }
		}
		public override string TagName
		{
			get { return "qp-mx"; }
		}
		public string Url { get; set; }

		public string Mode { get; set; }
	}
}
