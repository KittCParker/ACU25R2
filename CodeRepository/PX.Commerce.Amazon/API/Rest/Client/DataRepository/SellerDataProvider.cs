using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
	public class SellerDataProvider : RestDataProviderBase
	{
		public SellerDataProvider(IAmazonRestClient restClient)
			: base(restClient)
		{
		}

		protected override string GetListUrl { get; } = "/sellers/v1/marketplaceParticipations";

		protected override string GetSingleUrl => throw new System.NotImplementedException();

		public async Task<string> GetDateTime()
		{
			return await base.GetServerTime();
		}
	}
}
