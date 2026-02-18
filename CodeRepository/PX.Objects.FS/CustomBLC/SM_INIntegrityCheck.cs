using System;
using System.Linq;
using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.FS
{
	[Serializable]
	public class SM_INIntegrityCheck : PXGraphExtension<INIntegrityCheck>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.serviceManagementModule>();
		}

		public delegate void DeleteOrphanedItemPlansDelegate(INItemSiteSummary itemsite);

		/// Overrides <seealso cref="INIntegrityCheck.DeleteOrphanedItemPlans(INItemSiteSummary)"/>
		[PXOverride]
		public void DeleteOrphanedItemPlans(INItemSiteSummary itemsite,
			DeleteOrphanedItemPlansDelegate base_DeleteOrphanedItemPlans) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_DeleteOrphanedItemPlans(itemsite);

			foreach (INItemPlan p in PXSelectReadonly2<INItemPlan,
			InnerJoin<FSServiceOrder, On<FSServiceOrder.noteID, Equal<INItemPlan.refNoteID>>,
			LeftJoin<FSSODetSplit, On<FSSODetSplit.srvOrdType, Equal<FSServiceOrder.srvOrdType>
				, And<FSSODetSplit.refNbr, Equal<FSServiceOrder.refNbr>
				, And<FSSODetSplit.planID, Equal<INItemPlan.planID>>>>>>,
				Where<FSSODetSplit.refNbr, IsNull,
					And<INItemPlan.refEntityType, Equal<Common.Constants.DACName<FSServiceOrder>>,
					And<INItemPlan.inventoryID, Equal<Current<INItemSiteSummary.inventoryID>>,
					And<INItemPlan.siteID, Equal<Current<INItemSiteSummary.siteID>>>>>>>
				.SelectMultiBound(Base, new object[] { itemsite }))
			{
				PXDatabase.Delete<INItemPlan>(new PXDataFieldRestrict<INItemPlan.planID>(PXDbType.BigInt, 8, p.PlanID, PXComp.EQ));
			}

			foreach (INItemPlan p in PXSelectReadonly2<INItemPlan,
				InnerJoin<FSAppointment, On<FSAppointment.noteID, Equal<INItemPlan.refNoteID>>,
				LeftJoin<FSApptLineSplit, On<FSApptLineSplit.srvOrdType, Equal<FSAppointment.srvOrdType>
					, And<FSApptLineSplit.apptNbr, Equal<FSAppointment.refNbr>
					, And<FSApptLineSplit.planID, Equal<INItemPlan.planID>>>>>>,
					Where<FSApptLineSplit.apptNbr, IsNull,
						And<INItemPlan.refEntityType, Equal<Common.Constants.DACName<FSAppointment>>,
						And<INItemPlan.inventoryID, Equal<Current<INItemSiteSummary.inventoryID>>,
						And<INItemPlan.siteID, Equal<Current<INItemSiteSummary.siteID>>>>>>>
					.SelectMultiBound(Base, new object[] { itemsite }))
			{
				PXDatabase.Delete<INItemPlan>(new PXDataFieldRestrict<INItemPlan.planID>(PXDbType.BigInt, 8, p.PlanID, PXComp.EQ));
			}
		}

		/// Overrides <seealso cref="INIntegrityCheck.GetParentDocumentsNoteFields"/>
		[PXOverride]
		public Type[] GetParentDocumentsNoteFields(
			Func<Type[]> base_GetParentDocumentsNoteFields)
		{
			var result = base_GetParentDocumentsNoteFields();
			if (result == null)
			{
				return result;
			}

			var list = result.ToList();
			list.Add(typeof(FSServiceOrder.noteID));
			list.Add(typeof(FSAppointment.noteID));
			return list.ToArray();
		}
	}
}
