using PX.Data;
using PX.Objects.GL;


namespace PX.Objects.CA
{
	#region ExpenseCashTranIDAttribute
	public class ExpenseCashTranIDAttribute : CashTranIDAttribute
	{
		protected bool _IsIntegrityCheck = false;

		public override CATran DefaultValues(PXCache sender, CATran catran_Row, object orig_Row)
		{
			CAExpense parentDoc = (CAExpense)orig_Row;

			if ((parentDoc.Released == true) && (catran_Row.TranID != null))
			{
				return null;
			}

			catran_Row.OrigModule = BatchModule.CA;
			catran_Row.OrigTranType = parentDoc.DocType;
			catran_Row.OrigRefNbr = parentDoc.RefNbr;
			catran_Row.OrigLineNbr = parentDoc.LineNbr;

			catran_Row.CashAccountID = parentDoc.CashAccountID;
			catran_Row.ExtRefNbr = parentDoc.ExtRefNbr;
			catran_Row.CuryID = parentDoc.CuryID;
			catran_Row.CuryInfoID = parentDoc.CuryInfoID;
			catran_Row.CuryTranAmt = parentDoc.CuryTranAmt * (parentDoc.DrCr == DrCr.Debit ? 1 : -1);
			catran_Row.TranAmt = parentDoc.TranAmt * (parentDoc.DrCr == DrCr.Debit ? 1 : -1);
			catran_Row.DrCr = parentDoc.DrCr;
			catran_Row.TranDate = parentDoc.TranDate;
			catran_Row.TranDesc = parentDoc.TranDesc;
			catran_Row.ReferenceID = null;
			catran_Row.Released = parentDoc.Released;
			catran_Row.Hold = false;
		    SetPeriodsByMaster(sender, catran_Row, parentDoc.TranPeriodID);
            catran_Row.Cleared = parentDoc.Cleared;
			catran_Row.ClearDate = parentDoc.ClearDate;

			PXSelectBase<CashAccount> selectStatement = new PXSelectReadonly<CashAccount, Where<CashAccount.cashAccountID, Equal<Required<CashAccount.cashAccountID>>>>(sender.Graph);
			CashAccount cashacc = (CashAccount)selectStatement.View.SelectSingle(catran_Row.CashAccountID);
			if (cashacc != null && cashacc.Reconcile == false && (catran_Row.Cleared != true || catran_Row.TranDate == null))
			{
				catran_Row.Cleared = true;
				catran_Row.ClearDate = catran_Row.TranDate;
			}

			return catran_Row;
		}

		public static CATran DefaultValues<Field>(PXCache sender, object data)
		where Field : IBqlField
		{
			foreach (PXEventSubscriberAttribute attr in sender.GetAttributes<Field>(data))
			{
				if (attr is ExpenseCashTranIDAttribute)
				{
					((ExpenseCashTranIDAttribute)attr)._IsIntegrityCheck = true;
					return ((ExpenseCashTranIDAttribute)attr).DefaultValues(sender, new CATran(), data);
				}
			}
			return null;
		}

		public override void RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (_IsIntegrityCheck == false)
			{
				base.RowPersisting(sender, e);
			}
		}

		public override void RowPersisted(PXCache sender, PXRowPersistedEventArgs e)
		{
			if (_IsIntegrityCheck == false)
			{
				base.RowPersisted(sender, e);
			}
		}
	}
	#endregion
}
