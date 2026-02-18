#nullable enable
using Newtonsoft.Json;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;

public class GetTransactionResponse : IEntityPayloadResponse<TransactionList>
{
	[JsonProperty("payload")]
	TransactionList IEntityPayloadResponse<TransactionList>.Payload { get; set; }
}
