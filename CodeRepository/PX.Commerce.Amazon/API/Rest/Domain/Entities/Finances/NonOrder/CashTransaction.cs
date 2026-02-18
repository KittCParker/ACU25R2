using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a DTO that stores cash transaction information.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[CommerceDescription(AmazonCaptions.NonOrderFee, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public class CashTransaction : CBAPIEntity
	{
		public StringValue Description { get; set; }

		public DateTimeValue PostedDate { get; set; }

		public StringValue ExternalReferenceNumber { get; set; }

		public StringValue CashAccountCD { get; set; }

		public List<CashTransactionDetail> Details { get; set; }

		public StringValue EntryTypeCD { get; set; }

        public BooleanValue Hold { get; set; }

		public BooleanValue Approved { get; set; }
	}
}
