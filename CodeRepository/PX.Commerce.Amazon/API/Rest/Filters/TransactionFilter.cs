#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace PX.Commerce.Amazon.API.Rest;

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class TransactionFilter : Filter
{
	[Description("postedAfter")]
	[UTCKindQueryParams]
	public DateTime? PostedAfter { get; set; }

	[Description("postedBefore")]
	[UTCKindQueryParams]
	public DateTime? PostedBefore { get; set; }

	[Description("transactionStatus")]
	public string TransactionStatus { get; set; }

	[Description("marketplaceId")]
	public string MarketplaceId { get; set; }

	[Description("NextToken")]
	public string NextToken { get; set; }
}

public class UTCKindQueryParamsAttribute : Attribute { }
