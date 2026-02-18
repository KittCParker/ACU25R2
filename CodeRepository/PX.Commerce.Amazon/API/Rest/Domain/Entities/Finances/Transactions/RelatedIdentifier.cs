#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;

public class RelatedIdentifier
{
	[JsonProperty("relatedIdentifierName")]
	public string RelatedIdentifierName { get; set; }

	[JsonProperty("relatedIdentifierValue")]
	public string RelatedIdentifierValue { get; set; }
}
