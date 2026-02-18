using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.CA.GraphExtensions
{
	public class CABankTransactionsImportBankFeed : CABankFeedBase<CABankTransactionsImport, CABankTranHeader>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();

		protected virtual void RowSelected(Events.RowSelected<CABankTranHeader> e)
		{
			var row = e?.Row;
			if (row == null) return;

			var hasBankFeed = BankFeedDetail.SelectSingle(row.CashAccountID) != null;
			var processWithBankFeed = hasBankFeed && row.CashAccountID.HasValue;

			Base.uploadFile.SetVisible(!processWithBankFeed);
			retrieveTransactions.SetVisible(processWithBankFeed);
		}

		public override int? GetCashAccountId() => Base.Header.Current?.CashAccountID;
	}
}
