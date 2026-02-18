using PX.Data;

namespace PX.Objects.PM
{
	public class PMProjectARHistoryAccumAttribute : PXAccumulatorAttribute
	{
		public PMProjectARHistoryAccumAttribute()
		{
			base._SingleRecord = true;
		}
		protected override bool PrepareInsert(PXCache sender, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(sender, row, columns))
			{
				return false;
			}

			PMProjectARHistory item = (PMProjectARHistory)row;

			columns.Update<PMProjectARHistory.invoicedQty>(item.InvoicedQty, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryExtPrice>(item.TranCuryExtPrice, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryExtPrice>(item.ProjectCuryExtPrice, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryInvoicedExclusiveTax>(item.TranCuryInvoicedExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryInvoicedExclusiveTax>(item.ProjectCuryInvoicedExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryARRetainageHeld>(item.TranCuryARRetainageHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryARRetainageHeld>(item.ProjectCuryARRetainageHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryARRetainedTaxHeld>(item.TranCuryARRetainedTaxHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryARRetainedTaxHeld>(item.ProjectCuryARRetainedTaxHeld, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryARAmount>(item.TranCuryARAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryARAmount>(item.ProjectCuryARAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryPaidARAmount>(item.TranCuryPaidARAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryPaidARAmount>(item.ProjectCuryPaidARAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryARCashDiscount>(item.TranCuryARCashDiscount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryARCashDiscount>(item.ProjectCuryARCashDiscount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryPaidExclusiveTax>(item.TranCuryPaidExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryPaidExclusiveTax>(item.ProjectCuryPaidExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryPaidInclusiveTax>(item.TranCuryPaidInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryPaidInclusiveTax>(item.ProjectCuryPaidInclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryInvoicedExclusiveTax>(item.TranCuryInvoicedExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryInvoicedExclusiveTax>(item.ProjectCuryInvoicedExclusiveTax, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.tranCuryWriteOff>(item.TranCuryWriteOff, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryWriteOff>(item.ProjectCuryWriteOff, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.projectCuryRGOL>(item.ProjectCuryRGOL, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectARHistory.rGOL>(item.RGOL, PXDataFieldAssign.AssignBehavior.Summarize);

			columns.Update<PMProjectARHistory.curyID>(item.CuryID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectARHistory.uOM>(item.UOM, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectARHistory.baseCuryInfoID>(item.BaseCuryInfoID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectARHistory.projectCuryInfoID>(item.ProjectCuryInfoID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectARHistory.customerID>(item.CustomerID, PXDataFieldAssign.AssignBehavior.Replace);
			columns.Update<PMProjectARHistory.isRetainageDocument>(item.IsRetainageDocument, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectARHistory.entityType>(item.EntityType, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectARHistory.entityDocType>(item.EntityDocType, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectARHistory.entityRefNbr>(item.EntityRefNbr, PXDataFieldAssign.AssignBehavior.Initialize);

			return true;
		}
	}
}
