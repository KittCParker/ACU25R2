using PX.Data;

namespace PX.Objects.PM
{
	public class PMProjectBudgetHistoryAccumAttribute : PXAccumulatorAttribute
	{
		public PMProjectBudgetHistoryAccumAttribute()
		{
			base._SingleRecord = true;
		}
		protected override bool PrepareInsert(PXCache sender, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(sender, row, columns))
			{
				return false;
			}

			PMProjectBudgetHistory item = (PMProjectBudgetHistory)row;

			columns.Update<PMProjectBudgetHistory.revisedBudgetQty>(item.RevisedBudgetQty, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectBudgetHistory.curyRevisedBudgetAmt>(item.CuryRevisedBudgetAmt, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMProjectBudgetHistory.revisedBudgetAmt>(item.RevisedBudgetAmt, PXDataFieldAssign.AssignBehavior.Summarize);

			columns.Update<PMProjectBudgetHistory.type>(item.Type, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectBudgetHistory.curyInfoID>(item.CuryInfoID, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMProjectBudgetHistory.uOM>(item.UOM, PXDataFieldAssign.AssignBehavior.Replace);

			return true;
		}
	}
}
