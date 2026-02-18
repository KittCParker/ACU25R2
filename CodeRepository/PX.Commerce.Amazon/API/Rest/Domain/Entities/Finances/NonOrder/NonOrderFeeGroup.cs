using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API
{
	/// <summary>
	/// Represents the DTO that stores the list of non-order fees.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[CommerceDescription(AmazonCaptions.NonOrderFee, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public class NonOrderFeeGroup : BCAPIEntity
	{
		public FinancialEventGroup FinancialEventGroup { get; set; }

		public List<(NonOrderFinancialEvents Events, DateTime Date)> FinancialEventsByDate { get; set; } = new List<(NonOrderFinancialEvents Events, DateTime Date)>();
	}
}
