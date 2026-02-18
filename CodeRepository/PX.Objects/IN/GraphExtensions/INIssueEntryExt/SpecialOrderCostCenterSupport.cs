using PX.Data;
using PX.Objects.GL;

namespace PX.Objects.IN.GraphExtensions.INIssueEntryExt
{
	public class SpecialOrderCostCenterSupport : INRegisterEntryBaseExt.SpecialOrderCostCenterSupport<INIssueEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[SpecialOrderCostCenterSelector(typeof(INTran.inventoryID), typeof(INTran.siteID), typeof(INTran.invtMult),
			SOOrderTypeField = typeof(INTran.sOOrderType), SOOrderNbrField = typeof(INTran.sOOrderNbr),
			SOOrderLineNbrField = typeof(INTran.sOOrderLineNbr), IsSpecialOrderField = typeof(INTran.isSpecialOrder),
			CostCenterIDField = typeof(INTran.costCenterID), CostLayerTypeField = typeof(INTran.costLayerType),
			OrigModuleField = typeof(INTran.origModule), ReleasedField = typeof(INTran.released),
			ProjectIDField = typeof(INTran.projectID), TaskIDField = typeof(INTran.taskID),
			CostCodeIDField = typeof(INTran.costCodeID), InventorySourceField = typeof(INTran.inventorySource))]
		protected virtual void _(Events.CacheAttached<INTran.specialOrderCostCenterID> e) { }

		protected override void _(Events.RowSelected<INTran> e)
		{
			base._(e);

			if (e.Row == null)
				return;

			if (Base.CurrentDocument.Current?.OrigModule == BatchModule.IN && Base.CurrentDocument.Current.Released != true)
			{
				e.Cache.AdjustUI().For<INTran.uOM>(a => a.Enabled = e.Row.CostLayerType != CostLayerType.Special);
			}
		}

		protected virtual void _(Events.FieldVerifying<INTran, INTran.tranType> e)
			=> VerifyTranType(e.Row?.CostLayerType, e.NewValue as string, e.Row);

		protected virtual void _(Events.FieldVerifying<INTran, INTran.costLayerType> e)
			=> VerifyTranType(e.NewValue as string, e.Row?.TranType, e.Row);

		protected virtual void VerifyTranType(string costLayerType, string tranType, INTran row)
		{
			if (costLayerType == CostLayerType.Special && tranType != INTranType.Issue && row.OrigModule == BatchModule.IN)
			{
				throw new PXSetPropertyException(Messages.SpecialCostLayerIssueType);
			}
		}
	}
}
