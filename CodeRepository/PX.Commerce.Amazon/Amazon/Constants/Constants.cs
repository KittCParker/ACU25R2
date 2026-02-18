#nullable enable

namespace PX.Commerce.Amazon
{
	public class AmazonConstants
	{
		public const string Tax = "Tax";
		public const string Principal = "Principal";
		public const string FBAReturn = "FBA Return";
		public const int MaxReturnReportDays = 60;
		public const int MaxLedgerReportDays = 547; //18 months for ledgerReport
		public const string ReceiptEventType = "Receipts";
		public const string BankTransactionDateTimeFormat = "yyyyMMdd HHmmss";
		public const string OpenEndPeriod = "Open";
		public const int CaBankTranExtRefNbrLength = 40;
		public const string BeginingBalanceAdjustmentType = "ReserveCredit";
		public const string DebtPaymentDebtRecoveryType = "DebtPayment";

		public const string AmazonPaymentsFetchDaysBack = "AmazonPaymentsFetchDaysBack";
		public const int AmazonPaymentsFetchDaysBackDefaultValue = 2;
	}
}
