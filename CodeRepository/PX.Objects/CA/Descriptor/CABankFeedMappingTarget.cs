using PX.Data;
using System.Collections.Generic;

namespace PX.Objects.CA
{
	public class CABankFeedMappingTarget
	{
		public const string ExtRefNbr = "ExtRefNbr";
		public const string TranDesc = "TranDesc";
		public const string UserDesc = "UserDesc";
		public const string CardNumber = "CardNumber";
		public const string InvoiceNbr = "InvoiceNbr";
		public const string PayeeName = "PayeeName";
		public const string TranCode = "TranCode";

		public const string AccountName = "AccountName";
		public const string TransactionID = "TransactionID";
		public const string Date = "Date";
		public const string Amount = "Amount";
		public const string CreditAmount = "CreditAmount";
		public const string DebitAmount = "DebitAmount";
		public const string DebitCreditParameter = "DebitCreditParameter";
		public const string Name = "Name";
		public const string InvoiceInfo = "InvoiceInfo";
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetTargets())
			{ }

			public static (string, string)[] GetTargets()
			{
				return new[] {
					(ExtRefNbr, Messages.ExtRefNbr),
					(TranDesc, Messages.TranDesc),
					(UserDesc, Messages.UserDesc),
					(CardNumber, Messages.CardNumber),
					(InvoiceNbr, Messages.InvoiceNbr),
					(PayeeName, Messages.PayeePayer),
					(TranCode, Messages.TranCode)
				};
			}
		}
	}
}
