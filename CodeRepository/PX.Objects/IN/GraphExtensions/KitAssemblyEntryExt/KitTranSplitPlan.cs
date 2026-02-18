using System.Collections.Generic;
using PX.Common;
using PX.Data;
using PX.Objects.IN.GraphExtensions.INRegisterEntryBaseExt;

namespace PX.Objects.IN.GraphExtensions.KitAssemblyEntryExt
{
	public class KitTranSplitPlan : INTranSplitPlanBase<KitAssemblyEntry, INKitRegister, INKitTranSplit>
	{
		protected override void PrefetchDocumentPlansToCache()
		{
			PXSelect<INItemPlan, Where<INItemPlan.refNoteID, Equal<Current<INKitRegister.noteID>>>>.Select(Base).Consume();
		}

		protected override IEnumerable<INKitTranSplit> GetDocumentSplits()
		{
			return PXSelect<INKitTranSplit,
				Where<INKitTranSplit.docType, Equal<Current<INKitRegister.docType>>,
					And<INKitTranSplit.refNbr, Equal<Current<INKitRegister.refNbr>>>>>
				.Select(Base)
				.RowCast<INKitTranSplit>();
		}

		public override void _(Events.RowUpdated<INKitRegister> e)
		{
			base._(e);

			if (e.Row.KitRequestDate != e.OldRow.KitRequestDate)
			{
				PrefetchDocumentPlansToCache();

				foreach (INKitTranSplit split in GetDocumentSplits())
				{
					foreach (INItemPlan plan in PlanCache.Cached)
					{
						if (plan.PlanID == split.PlanID && PlanCache.GetStatus(plan).IsNotIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted))
						{
							INItemPlan copy = PXCache<INItemPlan>.CreateCopy(plan);
							copy.PlanDate = e.Row.KitRequestDate;
							PlanCache.Update(copy);
						}
					}
				}
			}
		}

		public override INItemPlan DefaultValues(INItemPlan planRow, INKitTranSplit origRow)
		{
			planRow = base.DefaultValues(planRow, origRow);
			if (planRow == null)
				return null;

			INKitRegister parent = PXParentAttribute.SelectParent<INKitRegister>(ItemPlanSourceCache, origRow);
			planRow.ProjectID = parent.ProjectID;
			planRow.TaskID = parent.TaskID;
			planRow.CostCenterID = parent.CostCenterID;
			planRow.UOM = parent.UOM;
			planRow.PlanDate = parent.KitRequestDate;
			return planRow;
		}
	}
}
