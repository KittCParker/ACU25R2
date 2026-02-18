using PX.Data;

namespace PX.Objects.PM
{
	public class PMProjectAPHistoryAccumAttribute : PXAccumulatorAttribute
	{
		public PMProjectAPHistoryAccumAttribute()
		{
			base._SingleRecord = true;
		}
		protected override bool PrepareInsert(PXCache sender, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(sender, row, columns))
			{
				return false;
			}

			PMProjectAPHistory item = (PMProjectAPHistory)row;

			columns.Update<PMProjectAPHistory.committedQty>(item.CommittedQty, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.billedQty>(item.BilledQty, PXDataFieldAssign.AssignBehavior.Summarize);

			columns.Update<PMProjectAPHistory.committedAmt>(item.CommittedAmt, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.committedRetainage>(item.CommittedRetainage, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.extCost>(item.ExtCost, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.aPRetainageHeld>(item.APRetainageHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.aPRetainedTaxHeld>(item.APRetainedTaxHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.aPAmount>(item.APAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.paidAPAmount>(item.PaidAPAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.aPCashDiscount>(item.APCashDiscount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.billedExclusiveTax>(item.BilledExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.paidExclusiveTax>(item.PaidExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.useTax>(item.UseTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.withheldTax>(item.WithheldTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.billedInclusiveTax>(item.BilledInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.paidInclusiveTax>(item.PaidInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.rGOL>(item.RGOL, PXDataFieldAssign.AssignBehavior.Summarize);

			columns.Update<PMProjectAPHistory.projectCuryCommittedAmt>(item.ProjectCuryCommittedAmt, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryCommittedRetainage>(item.ProjectCuryCommittedRetainage, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryExtCost>(item.ProjectCuryExtCost, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryAPRetainageHeld>(item.ProjectCuryAPRetainageHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryAPRetainedTaxHeld>(item.ProjectCuryAPRetainedTaxHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryAPAmount>(item.ProjectCuryAPAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryPaidAPAmount>(item.ProjectCuryPaidAPAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryAPCashDiscount>(item.ProjectCuryAPCashDiscount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryBilledExclusiveTax>(item.ProjectCuryBilledExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryPaidExclusiveTax>(item.ProjectCuryPaidExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryUseTax>(item.ProjectCuryUseTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryWithheldTax>(item.ProjectCuryWithheldTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryBilledInclusiveTax>(item.ProjectCuryBilledInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryPaidInclusiveTax>(item.ProjectCuryPaidInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.projectCuryRGOL>(item.ProjectCuryRGOL, PXDataFieldAssign.AssignBehavior.Summarize);

			columns.Update<PMProjectAPHistory.tranCuryCommittedAmt>(item.TranCuryCommittedAmt, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryCommittedRetainage>(item.TranCuryCommittedRetainage, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryExtCost>(item.TranCuryExtCost, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryAPRetainageHeld>(item.TranCuryAPRetainageHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryAPRetainedTaxHeld>(item.TranCuryAPRetainedTaxHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryAPAmount>(item.TranCuryAPAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryPaidAPAmount>(item.TranCuryPaidAPAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryAPCashDiscount>(item.TranCuryAPCashDiscount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryBilledExclusiveTax>(item.TranCuryBilledExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryPaidExclusiveTax>(item.TranCuryPaidExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryUseTax>(item.TranCuryUseTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryWithheldTax>(item.TranCuryWithheldTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryBilledInclusiveTax>(item.TranCuryBilledInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectAPHistory.tranCuryPaidInclusiveTax>(item.TranCuryPaidInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);

			columns.Update<PMProjectAPHistory.curyID>(item.CuryID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectAPHistory.uOM>(item.UOM, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectAPHistory.baseCuryInfoID>(item.BaseCuryInfoID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectAPHistory.projectCuryInfoID>(item.ProjectCuryInfoID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectAPHistory.vendorID>(item.VendorID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectAPHistory.isRetainageDocument>(item.IsRetainageDocument, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectAPHistory.entityType>(item.EntityType, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectAPHistory.entityDocType>(item.EntityDocType, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectAPHistory.entityRefNbr>(item.EntityRefNbr, PXDataFieldAssign.AssignBehavior.Initialize);

			return true;
		}
	}
}
