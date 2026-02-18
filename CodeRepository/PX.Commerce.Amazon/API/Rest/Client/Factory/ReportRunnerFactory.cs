#nullable enable
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest.Client.Factory
{
	public class ReportRunnerFactory : IReportRunnerFactory
	{
		public IReportRunner<TOut> CreateInstance<TOut>(IAmazonReportDataProvider dataProvider, IAmazonReportConverter reportConverter, IAmazonReportReader reportReader) where TOut : IExternEntity, new()
			=> new ReportRunner<TOut>(dataProvider, reportConverter, reportReader);
	}
}
