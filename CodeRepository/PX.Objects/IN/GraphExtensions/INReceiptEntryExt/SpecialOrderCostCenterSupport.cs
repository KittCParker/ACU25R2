using System.Linq;
using PX.Data;
using PX.Objects.GL;
using PX.Objects.PM;

namespace PX.Objects.IN.GraphExtensions.INReceiptEntryExt
{
	public class SpecialOrderCostCenterSupport : INRegisterEntryBaseExt.SpecialOrderCostCenterSupport<INReceiptEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(SpecialOrderCostCenterSelectorAttribute),
			nameof(SpecialOrderCostCenterSelectorAttribute.AllowEnabled), false)]
		protected virtual void _(Events.CacheAttached<INTran.specialOrderCostCenterID> e) { }


		protected virtual void _(Events.RowSelected<INRegister> e)
		{
			if (e.Row == null)
				return;

			bool inModule = (e.Row.OrigModule == BatchModule.IN);
			bool transfer = (e.Row.TransferNbr != null);

			Base.transactions.Cache.AdjustUI()
				.For<INTran.specialOrderCostCenterID>(a => a.Visible = !inModule || transfer);
		}

		protected override void _(Events.RowSelected<INTran> e)
		{
			base._(e);

			if (e.Row == null)
				return;

			var doc = Base.CurrentDocument.Current;
			bool inModule = (doc?.OrigModule == BatchModule.IN);
			bool released = (doc?.Released == true);

			e.Cache.Adjust<InventorySourceType.ListAttribute>(e.Row)
				.For<INTran.inventorySource>(a => a.AllowSpecialOrders = !inModule);
			var numberOfValues = e.Cache.GetAttributes<INTran.inventorySource>(e.Row).OfType<InventorySourceType.ListAttribute>()
				.FirstOrDefault()?.SetValues(e.Cache, e.Row);

			e.Cache.AdjustUI(e.Row)
				.For<INTran.inventorySource>(a => a.Enabled = (numberOfValues > 1 && !released && inModule));
		}
	}
}
