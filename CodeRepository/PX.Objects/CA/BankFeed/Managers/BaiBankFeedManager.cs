using System.Collections.Generic;

using PX.Objects.CA.BankFeed.DataSync;

namespace PX.Objects.CA.BankFeed
{
	public class BaiBankFeedManager : FileBankFeedManager
	{
		protected override (string ProviderType, string[] Extensions) GetProviderTypeAndFileExtension()
		{
			return (typeof(BAISYProvider).FullName, new string[] { ".txt", ".btrs", ".bai2", ".bai" });
		}

		public override string PredefinedAmountFormat => CABankFeedFileAmountFormat.SameColumn;

		public override string FileFormat => CABankFeedFileFormat.Bai;

		public override bool NeedDataSample => false;

		public override bool CanChangeRequiredFieldsMapping => false;

		public override Dictionary<string, string> DefaultFieldMapping => new Dictionary<string, string>
		{
			{ CABankFeedMappingTarget.AccountName, BAISchema.CustomerAccountNumber },
			{ CABankFeedMappingTarget.TransactionID, BAISchema.BankReferenceNumber },
			{ CABankFeedMappingTarget.Date, BAISchema.AsOfDate },
			{ CABankFeedMappingTarget.Amount, BAISchema.Amount },
			{ CABankFeedMappingTarget.Name, $"=Concat( [{BAISchema.TranDesc}], [{BAISchema.AdditionalTranDesc}])" },
			{ CABankFeedMappingTarget.ExtRefNbr, BAISchema.BankReferenceNumber },
			{ CABankFeedMappingTarget.InvoiceInfo, BAISchema.CustomerReferenceNumber },
			{ CABankFeedMappingTarget.TranCode, BAISchema.TypeCode }
		};
	}
}
