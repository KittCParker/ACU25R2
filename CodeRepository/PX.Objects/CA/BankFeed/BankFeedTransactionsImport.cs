using PX.Data;
using PX.Common;

namespace PX.Objects.CA.BankFeed
{
	[PXHidden]
	[PXInternalUseOnly]
	public class BankFeedTransactionsImport : CABankTransactionsImport
	{
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDefault]
		[CashAccountDisabledBranchRestrictions(branchID: null, search: typeof(Search<CashAccount.cashAccountID,
			Where<CashAccount.active, Equal<True>,
				And<Match<Current<AccessInfo.userName>>>>>), IsKey = true, DisplayName = "Cash Account",
		Visibility = PXUIVisibility.SelectorVisible, DescriptionField = typeof(CashAccount.descr), Required = true)]
		protected override void CABankTranHeader_CashAccountID_CacheAttached(PXCache sender)
		{
		}
	}
}
