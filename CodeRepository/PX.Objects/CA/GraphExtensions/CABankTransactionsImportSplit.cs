using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.CA
{
	public class CABankTransactionsImportSplit : PXGraphExtension<CABankTransactionsImport>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.bankTransactionSplits>();
		}

		public PXSelect<CABankTran,
			Where<CABankTran.headerRefNbr, Equal<Current<CABankTranHeader.refNbr>>,
			And<CABankTran.tranType, Equal<Current<CABankTranHeader.tranType>>,
				And<CABankTranSplit.parentTranID, IsNull>>>> Details;

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Disbursement", Visibility = PXUIVisibility.Invisible, Visible = false)]
		public virtual void _(Events.CacheAttached<CABankTran.curyCreditAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Receipt", Visibility = PXUIVisibility.Invisible, Visible = false)]
		public virtual void _(Events.CacheAttached<CABankTran.curyDebitAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Processed", Visibility = PXUIVisibility.Invisible, Visible = false)]
		public virtual void _(Events.CacheAttached<CABankTran.processed> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Matched", Visibility = PXUIVisibility.Invisible, Visible = false)]
		public virtual void _(Events.CacheAttached<CABankTran.documentMatched> e) { }

		/// Overrides <seealso cref="CABankTransactionsImport.CABankTran_RowSelected(PXCache, PXRowSelectedEventArgs)"/>
		[PXOverride] // TODO: use full overriding (include base method), or a regular event handler
		public void CABankTran_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			var row = (CABankTran)e.Row;

			CABankTranSplit currentExt = Base.Details.Current?.GetExtension<CABankTranSplit>();
			bool isSplitted = currentExt?.Splitted == true;
			if (isSplitted)
			{
				PXUIFieldAttribute.SetEnabled(sender, row, false);
			}
		}

		/// Overrides <seealso cref="CABankTransactionsImport.CABankTran_RowDeleting(PXCache, PXRowDeletingEventArgs)"/>
		[PXOverride] // TODO: use full overriding (include base method), or a regular event handler
		public void CABankTran_RowDeleting(PXCache sender, PXRowDeletingEventArgs e)
		{
			CABankTran row = e.Row as CABankTran;
			CABankTranSplit currentExt = Base.Details.Current?.GetExtension<CABankTranSplit>();

			if (currentExt?.Splitted == true)
				throw new PXSetPropertyException(Messages.TransactionCanBeDeletedBecauseItHasBeenSplit);
		}
	}
}
