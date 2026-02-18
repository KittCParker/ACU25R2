#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;

public class TransactionItem
{
	[JsonProperty("contexts")]
	public List<Context> Contexts { get; set; }
}
