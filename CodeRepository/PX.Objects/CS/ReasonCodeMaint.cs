using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.IN;

namespace PX.Objects.CS
{
	public class ReasonCodeMaint : PXGraph<ReasonCodeMaint, ReasonCode>
	{
		[PXCopyPasteHiddenFields(typeof(ReasonCode.subMaskFinance), typeof(ReasonCode.subMaskInventory))]
		public PXSelect<ReasonCode> reasoncode;
        public PXSelect<INSetup> INSetup;

        protected virtual void ReasonCode_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			ReasonCode row = e.Row as ReasonCode;
			if (row == null) return;

			PXUIFieldAttribute.SetVisible<ReasonCode.accountID>(sender, row, !row.Usage.IsIn(ReasonCodeUsages.Sales, ReasonCodeUsages.VendorReturn, ReasonCodeUsages.Transfer));
			PXUIFieldAttribute.SetVisible<ReasonCode.subID>(sender, row, !row.Usage.IsIn(ReasonCodeUsages.Sales, ReasonCodeUsages.VendorReturn, ReasonCodeUsages.Transfer));
			PXUIFieldAttribute.SetVisible<ReasonCode.salesAcctID>(sender, row, row.Usage.IsIn(ReasonCodeUsages.Sales, ReasonCodeUsages.Issue));
			PXUIFieldAttribute.SetVisible<ReasonCode.salesSubID>(sender, row, row.Usage.IsIn(ReasonCodeUsages.Sales, ReasonCodeUsages.Issue));

			var subMaskInventoryVisible = false;

			if (row.Usage.IsIn(ReasonCodeUsages.Sales, ReasonCodeUsages.VendorReturn, ReasonCodeUsages.Transfer))
			{
				subMaskInventoryVisible = false;
				PXUIFieldAttribute.SetVisible<ReasonCode.subMaskFinance>(sender, row, false);
			}
			else if (row.Usage == ReasonCodeUsages.CreditWriteOff || row.Usage == ReasonCodeUsages.BalanceWriteOff)
			{
				subMaskInventoryVisible = false;
				PXUIFieldAttribute.SetVisible<ReasonCode.subMaskFinance>(sender, row, true);
			}
			else
			{
				subMaskInventoryVisible = true;
				PXUIFieldAttribute.SetVisible<ReasonCode.subMaskFinance>(sender, row, false);
			}

			var projectsAreVisible = PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>() && row.Usage.IsIn(ReasonCodeUsages.Issue, ReasonCodeUsages.Adjustment);
			PXUIFieldAttribute.SetVisible<ReasonCode.subMaskInventory>(sender, row, subMaskInventoryVisible && projectsAreVisible);
			PXUIFieldAttribute.SetVisible<ReasonCode.subMaskInventoryShort>(sender, row, subMaskInventoryVisible && !projectsAreVisible);
		}

		protected virtual void _(Events.FieldVerifying<ReasonCode, ReasonCode.usage> e)
		{
			ARSetup aRSetup = PXSetup<ARSetup>.Select(this);
			ReasonCode row = e.Row;

			if (row.ReasonCodeID != null && row.ReasonCodeID == aRSetup?.BalanceWriteOff)
			{
				throw new PXSetPropertyException(Messages.ReasonCodeInUseARBalanceWriteOff, row.ReasonCodeID);
			}
			if (row.ReasonCodeID != null && row.ReasonCodeID == aRSetup?.CreditWriteOff)
			{
				throw new PXSetPropertyException(Messages.ReasonCodeInUseARCreditWriteOff, row.ReasonCodeID);
			}
		}

		protected virtual void ReasonCode_Usage_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			ReasonCode row = e.Row as ReasonCode;
			if (row == null) return;

			if (row.Usage == ReasonCodeUsages.Sales)
			{
				//not applicable
			}
			else if (row.Usage == ReasonCodeUsages.CreditWriteOff || row.Usage == ReasonCodeUsages.BalanceWriteOff)
			{
				sender.SetDefaultExt<ReasonCode.subMaskFinance>(e.Row);
			}
			else
			{
				sender.SetDefaultExt<ReasonCode.subMaskInventory>(e.Row);
				sender.SetDefaultExt<ReasonCode.subMaskInventoryShort>(e.Row);
			}

			if (e.OldValue != null && e.OldValue.ToString().IsIn(ReasonCodeUsages.Issue, ReasonCodeUsages.Adjustment) && row.Usage.IsNotIn(ReasonCodeUsages.Issue, ReasonCodeUsages.Adjustment))
			{
				sender.SetDefaultExt<ReasonCode.subMaskInventory>(e.Row);
				sender.SetDefaultExt<ReasonCode.subMaskInventoryShort>(e.Row);
			}
		}


        protected virtual void ReasonCode_RowDeleting(PXCache sender, PXRowDeletingEventArgs e)
        {
            INSetup inSetup = INSetup.Select();
            var rc = (ReasonCode)e.Row;
            if(rc!=null&&inSetup!=null)
            {                
                if(inSetup.ReceiptReasonCode == rc.ReasonCodeID || inSetup.PIReasonCode == rc.ReasonCodeID || inSetup.IssuesReasonCode == rc.ReasonCodeID || inSetup.AdjustmentReasonCode == rc.ReasonCodeID)
                    throw new PXException(Messages.ReasonCodeInUse);
            }
        }


        protected virtual void ReasonCode_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert || (e.Operation & PXDBOperation.Command) == PXDBOperation.Update)
			{
				bool allowEmptyAccount = ((ReasonCode)e.Row).Usage.IsIn(ReasonCodeUsages.Sales, ReasonCodeUsages.VendorReturn, ReasonCodeUsages.Transfer);
				PXDefaultAttribute.SetPersistingCheck<ReasonCode.accountID>(sender, e.Row, allowEmptyAccount ? PXPersistingCheck.Nothing : PXPersistingCheck.NullOrBlank);
				PXDefaultAttribute.SetPersistingCheck<ReasonCode.subID>(sender, e.Row, allowEmptyAccount ? PXPersistingCheck.Nothing : PXPersistingCheck.NullOrBlank);
			}
		}
	}
}
