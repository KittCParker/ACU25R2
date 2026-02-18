using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.CA.GraphExtensions
{
	public class CashAccountMaintBankFeed : PXGraphExtension<CashAccountMaint>
	{
		public PXSelectJoin<CABankFeed,
				InnerJoin<CABankFeedDetail, On<CABankFeedDetail.bankFeedID, Equal<CABankFeed.bankFeedID>>>,
					Where<CABankFeedDetail.cashAccountID, Equal<Current<CashAccount.cashAccountID>>,
						And<Where<CABankFeed.status, Equal<CABankFeedStatus.active>>>>> BankFeed;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();
		}

		protected virtual void _(Events.FieldSelecting<CABankFeed.statementImportSource> e)
		{
			var bankFeed = e.Row as CABankFeed;
			if (bankFeed == null) return;

			e.ReturnValue = PXMessages.LocalizeNoPrefix(Messages.BankFeedLabel) + " : " + bankFeed.BankFeedID;
		}

		protected virtual void _(Events.RowSelected<CABankFeed> e)
		{
			var bankFeed = e.Row;
			if (bankFeed == null) return;

			PXUIFieldAttribute.SetVisible<CABankFeed.statementImportSource>(e.Cache, bankFeed, true);
		}

		protected virtual void _(Events.RowSelected<CashAccount> e)
		{
			var cashAccount = e.Row;
			if (cashAccount == null) return;

			bool withoutBankFeed = BankFeed.SelectSingle() == null;
			PXUIFieldAttribute.SetVisible<CashAccount.statementImportTypeName>(e.Cache, cashAccount, withoutBankFeed);
		}
	}
}
