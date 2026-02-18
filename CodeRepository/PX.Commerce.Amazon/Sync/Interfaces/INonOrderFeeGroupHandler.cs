using PX.Commerce.Amazon.API;
using System.Threading.Tasks;
using System.Threading;

namespace PX.Commerce.Amazon.Sync.Interfaces
{
	public interface INonOrderFeeGroupHandler
	{
		Task<NonOrderFeeGroup> PrepareNonOrderFeeGroupAsync(string statementPeriod, string storeCurrency, CancellationToken cancellationToken);
	}
}
