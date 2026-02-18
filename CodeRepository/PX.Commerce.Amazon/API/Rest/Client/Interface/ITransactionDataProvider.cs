#nullable enable
using PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;
using System.Collections.Generic;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest;

public interface ITransactionDataProvider
{
	IAsyncEnumerable<Transaction> GetAllOrderPayment(Filter filter, CancellationToken cancellationToken);
}
