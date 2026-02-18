#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;

public class Context
{
	[JsonProperty("fulfillmentNetwork")]
	public string FulfillmentNetwork { get; set; }
}
