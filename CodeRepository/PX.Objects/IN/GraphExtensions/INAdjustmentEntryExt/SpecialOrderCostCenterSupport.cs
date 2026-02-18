using System;
using PX.Data;
using PX.Objects.IN.Attributes;

namespace PX.Objects.IN.GraphExtensions.INAdjustmentEntryExt
{
	public class SpecialOrderCostCenterSupport : INRegisterEntryBaseExt.SpecialOrderCostCenterSupport<INAdjustmentEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(SpecialOrderCostCenterSelectorAttribute))]
		[AdjustmentSpecialOrderCostCenterSelector]
		protected virtual void _(Events.CacheAttached<INTran.specialOrderCostCenterID> e) { }

		protected virtual void _(Events.FieldVerifying<INTran, INTran.qty> e)
			=> VerifyQty(e.Row?.CostLayerType, e.NewValue as decimal?);

		protected virtual void _(Events.FieldVerifying<INTran, INTran.costLayerType> e)
			=> VerifyQty(e.NewValue as string, e.Row?.Qty);

		protected virtual void VerifyQty(string costLayerType, decimal? qty)
		{
			if (costLayerType == CostLayerType.Special && qty > 0m)
				throw new PXSetPropertyException(Messages.SpecialCostLayerPositiveAdjustment);
		}

		/// Overrides <seealso cref="INAdjustmentEntry.GetUOMEnabled(bool, INTran)"/>
		[PXOverride]
		public bool GetUOMEnabled(bool isPIAdjustment, INTran tran,
			Func<bool, INTran, bool> base_GetUOMEnabled)
		{
			return base_GetUOMEnabled(isPIAdjustment, tran) && tran?.CostLayerType != CostLayerType.Special;
		}
	}
}
