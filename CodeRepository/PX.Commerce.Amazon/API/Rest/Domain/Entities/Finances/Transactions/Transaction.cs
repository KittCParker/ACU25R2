#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances.Transactions;

public class Transaction : BCAPIEntity
{
	[JsonProperty("transactionId")]
	[CommerceDescription("transactionId", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string TransactionId { get; set; }

	[JsonProperty("transactionStatus")]
	[CommerceDescription("transactionStatus", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string TransactionStatus { get; set; }

	[JsonProperty("description")]
	[CommerceDescription("description", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string Description { get; set; }

	[JsonProperty("postedDate")]
	[CommerceDescription("postedDate", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public DateTime? PostedDate { get; set; }

	[JsonProperty("transactionType")]
	[CommerceDescription("transactionType", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string TransactionType { get; set; }

	[JsonProperty("relatedIdentifiers")]
	public List<RelatedIdentifier> RelatedIdentifiers { get; set; }

	[JsonProperty("items")]
	public List<TransactionItem> Items { get; set; }

	[JsonIgnore]
	public string FulfillmentNetwork =>
		Items.SelectMany(item => item.Contexts).Select(context => context.FulfillmentNetwork).FirstOrDefault();
}
