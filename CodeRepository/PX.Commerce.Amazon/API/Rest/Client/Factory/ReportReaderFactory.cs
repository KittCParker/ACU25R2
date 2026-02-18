#nullable enable
using PX.Commerce.Amazon.API.Rest.Client.Interface;

namespace PX.Commerce.Amazon.API.Rest.Client.Factory
{
	public class ReportReaderFactory : IAmazonReportReaderFactory
	{
		public IAmazonReportReader CreateInstance() => new ReportReader();
	}
}
