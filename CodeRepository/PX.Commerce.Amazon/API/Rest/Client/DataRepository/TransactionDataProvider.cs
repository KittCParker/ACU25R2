#nullable enable
using PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;
using PX.Commerce.Core;
using System.Collections.Generic;
using System.Threading;

namespace PX.Commerce.Amazon.API.Rest;

public class TransactionDataProvider : RestDataProviderBase, ITransactionDataProvider
{
	private const string OrderPaymentDescription = "Order Payment";

	public TransactionDataProvider(IAmazonRestClient restClient)
		: base(restClient)
	{ }

	protected override string GetListUrl { get; } = "/finances/2024-06-19/transactions";

	protected override string GetSingleUrl => throw new System.NotSupportedException();

	public virtual async IAsyncEnumerable<Transaction> GetAllOrderPayment(Filter filter, CancellationToken cancellationToken)
	{
		await foreach (var item in base.GetAll<Transaction, GetTransactionResponse, TransactionList>(filter, cancellationToken: cancellationToken)
			.Where(trans => trans.Description == OrderPaymentDescription))
		{
			yield return item;
		}
	}
}
