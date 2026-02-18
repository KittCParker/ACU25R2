using System.Collections.Generic;
using PX.Common;
using PX.Data;
using PX.Objects.IN.GraphExtensions.INRegisterEntryBaseExt;

namespace PX.Objects.IN.GraphExtensions.KitAssemblyEntryExt
{
	public class ComponentTranSplitPlan : INTranSplitPlanBase<KitAssemblyEntry, INKitRegister, INComponentTranSplit>
	{
		protected override void PrefetchDocumentPlansToCache()
		{
			PXSelect<INItemPlan, Where<INItemPlan.refNoteID, Equal<Current<INKitRegister.noteID>>>>.Select(Base).Consume();
		}

		protected override IEnumerable<INComponentTranSplit> GetDocumentSplits()
		{
			return PXSelect<INComponentTranSplit,
				Where<INComponentTranSplit.docType, Equal<Current<INKitRegister.docType>>,
					And<INComponentTranSplit.refNbr, Equal<Current<INKitRegister.refNbr>>>>>
				.Select(Base)
				.RowCast<INComponentTranSplit>();
		}

		public override INItemPlan DefaultValues(INItemPlan planRow, INComponentTranSplit origRow)
		{
			planRow = base.DefaultValues(planRow, origRow);
			if (planRow == null)
				return null;

			INComponentTran parent = PXParentAttribute.SelectParent<INComponentTran>(ItemPlanSourceCache, origRow);
			INKitRegister register = Base.Document.Current;
			planRow.ProjectID = parent.ProjectID;
			planRow.TaskID = parent.TaskID;
			planRow.CostCenterID = parent.CostCenterID;
			planRow.UOM = parent.UOM;
			planRow.BAccountID = parent.BAccountID;
			planRow.PlanDate = register != null ? register.KitRequestDate : planRow.PlanDate;

			return planRow;
		}
	}
}
