using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents the DTO that stores cash transaction details information.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[CommerceDescription(AmazonCaptions.NonOrderFee, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public class CashTransactionDetail : CBAPIEntity
	{
		[CommerceDescription("Amount", FieldFilterStatus.Filterable)]
		public DecimalValue Amount { get; set; }

		[CommerceDescription("Amount Description", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
		public StringValue AmountDescription { get; set; }
	}
}
