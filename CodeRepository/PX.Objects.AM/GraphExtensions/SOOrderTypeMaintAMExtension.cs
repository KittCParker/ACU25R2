using PX.Api;
using PX.Common;
using PX.Data;
using PX.Objects.SO;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM.CacheExtensions
{
	public class SOOrderTypeMaintAMExtension : PXGraphExtension<SOOrderTypeMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>() || Features.MRPOrDRPEnabled();
		}

		protected virtual void _(Events.RowSelected<SOOrderType> e)
		{
			if (e.Row == null)
			{
				return;
			}

			bool isBlanket = e.Row.Behavior == SOBehavior.BL;
			if (isBlanket)
			{
				e.Cache.Adjust<PXUIFieldAttribute>(e.Row)
					.For<SOOrderTypeExt.aMEstimateEntry>(a =>
					{
						a.Visible = a.Enabled = false;
					})
					.SameFor<SOOrderTypeExt.aMEnableWarehouseLinkedProduction>()
					.SameFor<SOOrderTypeExt.aMMTOOrder>()
					.SameFor<SOOrderTypeExt.aMConfigurationEntry>()
					.SameFor<SOOrderTypeExt.aMEnableLinkingProdOrders>();
			}

			var rowExt = PXCache<SOOrderType>.GetExtension<SOOrderTypeExt>(e.Row);

			bool productionAllowed = e.Row.RequireShipping.GetValueOrDefault();
			PXUIFieldAttribute.SetEnabled<SOOrderTypeExt.aMEnableLinkingProdOrders>(e.Cache, e.Row, productionAllowed);

			bool shipableProductionOrderType = rowExt?.AMEnableLinkingProdOrders == true && productionAllowed;
			PXUIFieldAttribute.SetEnabled<SOOrderTypeExt.aMMTOOrder>(e.Cache, e.Row, shipableProductionOrderType || e.Row.Behavior == SOBehavior.QT);

			var hasAnyReceiptOperation = Base.operations.View.SelectMultiBound(new object[] { e.Row })
					.RowCast<SOOrderTypeOperation>()
					.Any(t => t.Operation == SOOperation.Receipt && t.OrderPlanType != null);

			PXUIFieldAttribute.SetVisible<SOOrderTypeExt.aMIncludeSupplyPlan>(e.Cache, e.Row, hasAnyReceiptOperation);
			PXUIFieldAttribute.SetVisible<SOOrderTypeExt.aMLinkableSOStatuses>(e.Cache, e.Row, rowExt?.AMEnableLinkingProdOrders ?? false);
		}

		protected virtual void _(Events.RowUpdated<SOOrderType> e)
		{
			if (e.Row == null || e.Row.Behavior == SOBehavior.QT)
			{
				return;
			}

			var rowExt = PXCache<SOOrderType>.GetExtension<SOOrderTypeExt>(e.Row);
			var productionAllowed = e.Row.RequireShipping.GetValueOrDefault();

			if (!productionAllowed) rowExt.AMEnableLinkingProdOrders = false;

			if (rowExt.AMEnableLinkingProdOrders != true)
			{
				rowExt.AMMTOOrder = false;
			}
		}


		protected virtual void _(Events.FieldVerifying<SOOrderType, SOOrderTypeExt.aMEstimateEntry> e)
		{
			if (e.Row == null)
				return;

			if ((bool?)e.NewValue == true && e.Row.DisableAutomaticTaxCalculation == true)
			{
				throw new PXSetPropertyException(Messages.EstimatesAndDisableTaxCalculationConflictSOOrderType);
			}
		}

		protected virtual void _(Events.FieldVerifying<SOOrderType, SOOrderType.disableAutomaticTaxCalculation> e)
		{
			if (e.Row == null)
				return;

			var row = PXCache<SOOrderType>.GetExtension<SOOrderTypeExt>(e.Row);
			if ((bool?)e.NewValue == true && row.AMEstimateEntry == true && Features.EstimatingEnabled())
			{
				throw new PXSetPropertyException(Messages.EstimatesAndDisableTaxCalculationConflictSOOrderType);
			}
		}
	}
}
