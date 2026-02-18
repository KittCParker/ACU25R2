#nullable enable
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest.Client.Interface
{
	public interface IReportRunnerFactory
	{ 
		IReportRunner<TOut> CreateInstance<TOut>(IAmazonReportDataProvider dataProvider, IAmazonReportConverter reportConverter, IAmazonReportReader reportReader)
			where TOut : IExternEntity, new ();
	}
}
