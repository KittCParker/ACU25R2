using PX.Commerce.Core;
using PX.Commerce.Core.API;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a DTO that stores the list of cash transactions.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[CommerceDescription(AmazonCaptions.NonOrderFee, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public class CashTransactionGroup : CBAPIEntity
	{
		public IEnumerable<CashTransaction> CashTransactions { get; set; }
	}
}