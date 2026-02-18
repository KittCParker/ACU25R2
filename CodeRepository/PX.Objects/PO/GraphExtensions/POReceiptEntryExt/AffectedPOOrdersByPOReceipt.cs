using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class AffectedPOOrdersByPOReceipt : AffectedPOOrdersByPOLine<AffectedPOOrdersByPOReceipt, POReceiptEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();
		}

		protected override bool EntityIsAffected(POOrder entity)
		{
			if (entity.OrderType == POOrderType.RegularSubcontract)
				return false;
			return base.EntityIsAffected(entity);
		}

		#region POLine fields overriding (POLine is updating in edit mode)

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(null, typeof(SumCalc<POLine.baseReceivedQty>), ValidateAggregateCalculation = true)]
		protected virtual void _(Events.CacheAttached<POLine.baseReceivedQty> e) { }

		#endregion
	}
}
