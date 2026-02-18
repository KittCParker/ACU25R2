using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	[JsonObject("header")]
	public class Header
	{
		private const string DocVersion = "1.01";

		private const string Issuelocale = "en_US";

		[JsonProperty("version")]
		public string DocumentVersion { get; set; }

		[JsonProperty("sellerId")]
		public string MerchantIdentifier { get; set; }


		[JsonProperty("issueLocale")]
		public string IssueLocale { get; set; }

		public Header(string merchantIdentifier)
		{
			this.DocumentVersion = DocVersion;
			this.MerchantIdentifier =  merchantIdentifier ;
		}
		public Header(string merchantIdentifier, string docVersion)
		{
			this.DocumentVersion = docVersion;
			this.MerchantIdentifier = merchantIdentifier;
			this.IssueLocale = Issuelocale;

		}

		private Header()
		{

		}
	}
}
