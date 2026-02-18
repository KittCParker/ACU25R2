#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;

public class TransactionList : IEntityListResponse<Transaction>
{
	[JsonProperty("transactions")]
	public IEnumerable<Transaction> Data { get; set; }

	[JsonProperty("nextToken")]
	public string NextToken { get; set; }
}
