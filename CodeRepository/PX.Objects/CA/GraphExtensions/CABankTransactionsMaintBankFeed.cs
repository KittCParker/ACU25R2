using PX.Data;
using PX.Objects.CS;
using System;
using System.Collections;

namespace PX.Objects.CA.GraphExtensions
{
	public class CABankTransactionsMaintBankFeed : CABankFeedBase<CABankTransactionsMaint, CABankTransactionsMaint.Filter>
	{ 
		public delegate IEnumerable UploadFileDelegate(PXAdapter adapter);

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();

		/// Overrides <seealso cref="CABankTransactionsMaint.UploadFile(PXAdapter)"/>
		[PXOverride]
		public IEnumerable UploadFile(PXAdapter adapter,
			UploadFileDelegate base_UploadFile) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			var cashAccountId = GetCashAccountId();
			if (cashAccountId != null && Base.CASetup.Current.ImportToSingleAccount == true)
			{
				var bankFeed = BankFeedDetail.SelectSingle(cashAccountId);
				if (bankFeed != null)
				{
					CashAccount acct = PXSelect<CashAccount, Where<CashAccount.cashAccountID, Equal<Required<CashAccount.cashAccountID>>>>
						.Select(Base, cashAccountId);
					throw new PXException(Messages.CashAccountAlreadyLinked, acct?.CashAccountCD, bankFeed.AccountName + ":" + bankFeed.AccountMask, bankFeed.BankFeedID);
				}
			}
			return base_UploadFile(adapter);
		}

		protected virtual void RowSelected(Events.RowSelected<CABankTransactionsMaint.Filter> e)
		{
			var row = e?.Row;

			var status = PXLongOperation.GetStatus(Base.UID, out TimeSpan timespan, out Exception ex);
			var enableButton = (status == PXLongRunStatus.NotExists) && row != null && row.CashAccountID.HasValue;
			retrieveTransactions.SetEnabled(enableButton);

			if (row == null) return; 


			var hasBankFeed = BankFeedDetail.SelectSingle(row.CashAccountID) != null;
			Base.uploadFile.SetVisible(!hasBankFeed);
			retrieveTransactions.SetVisible(hasBankFeed);
		}

		public override int? GetCashAccountId() => Base.TranFilter.Current?.CashAccountID;
	}
}
