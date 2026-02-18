using System;
using System.Collections.Generic;
using PX.Common;
using PX.Data;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.IN.Exceptions;

namespace PX.Objects.IN.InventoryRelease.Accumulators.CostStatuses.Abstraction
{
	using static PXDataFieldAssign.AssignBehavior;

	public class CostStatusAccumulatorAttribute : PXAccumulatorAttribute
	{
		protected Type _QuantityField;
		protected Type _CostField;
		protected Type _InventoryIDField;
		protected Type _SubItemIDField;
		protected Type _SiteIDField;
		protected Type _SpecificNumberField;
		protected Type _LayerTypeField;
		protected Type _ReceiptNbr;

		public CostStatusAccumulatorAttribute(Type quantityField, Type costField, Type inventoryIDField, Type subItemIDField, Type siteIDField, Type specificNumberField, Type layerTypeField, Type receiptNbr)
			: this()
		{
			_QuantityField = quantityField;
			_CostField = costField;
			_InventoryIDField = inventoryIDField;
			_SubItemIDField = subItemIDField;
			_SiteIDField = siteIDField;
			_SpecificNumberField = specificNumberField;
			_LayerTypeField = layerTypeField;
			_ReceiptNbr = receiptNbr;
			PersistOrder = PersistOrder.Regular;
		}

		public CostStatusAccumulatorAttribute(Type quantityField, Type costField, Type inventoryIDField, Type subItemIDField, Type siteIDField, Type layerTypeField, Type receiptNbr)
			: this(quantityField, costField, inventoryIDField, subItemIDField, siteIDField, null, layerTypeField, receiptNbr)
		{
		}

		protected CostStatusAccumulatorAttribute()
		{
			SingleRecord = true;
		}

		protected override bool PrepareInsert(PXCache cache, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(cache, row, columns))
				return false;

			INCostStatus bal = (INCostStatus)row;
			if (bal.LayerType != INLayerType.Unmanaged)
			{
				columns.AppendException(_SpecificNumberField == null ? Messages.StatusCheck_QtyNegative : Messages.StatusCheck_QtyNegative2,
					new PXAccumulatorRestriction(_QuantityField.Name, PXComp.GE, 0m),
					new PXAccumulatorRestriction(_LayerTypeField.Name, PXComp.EQ, INLayerType.Oversold));
				columns.AppendException(_SpecificNumberField == null ? Messages.StatusCheck_QtyNegative : Messages.StatusCheck_QtyNegative2,
					new PXAccumulatorRestriction(_QuantityField.Name, PXComp.LE, 0m),
					new PXAccumulatorRestriction(_LayerTypeField.Name, PXComp.EQ, INLayerType.Normal));
				columns.AppendException(Messages.StatusCheck_QtyCostImblance,
					new PXAccumulatorRestriction(_QuantityField.Name, PXComp.NE, 0m),
					new PXAccumulatorRestriction(_CostField.Name, PXComp.EQ, 0m));
				columns.AppendException(Messages.StatusCheck_QtyCostImblance,
					new PXAccumulatorRestriction(_QuantityField.Name, PXComp.LE, 0m),
					new PXAccumulatorRestriction(_CostField.Name, PXComp.GE, 0m));
				columns.AppendException(Messages.StatusCheck_QtyCostImblance,
					new PXAccumulatorRestriction(_QuantityField.Name, PXComp.GE, 0m),
					new PXAccumulatorRestriction(_CostField.Name, PXComp.LE, 0m));
			}

			columns.Update<INCostStatus.unitCost>(Replace);
			columns.Update<INCostStatus.origQty>(bal.OverrideOrigQty == true ? Replace : Initialize);
			columns.Update<INCostStatus.qtyOnHand>(Summarize);
			columns.Update<INCostStatus.totalCost>(Summarize);

			return true;
		}

		public override bool PersistInserted(PXCache cache, object row)
		{
			try
			{
				return base.PersistInserted(cache, row);
			}
			catch (PXRestrictionViolationException e)
			{
				List<object> pars = new List<object>();

				int? inventoryID = null, subitemID = null, siteID = null;
				if (cache.BqlKeys.Contains(_InventoryIDField))
				{
					inventoryID = (int?)cache.GetValue(row, _InventoryIDField.Name);
					pars.Add(PXForeignSelectorAttribute.GetValueExt(cache, row, _InventoryIDField.Name));
				}

				if (cache.BqlKeys.Contains(_SubItemIDField))
				{
					subitemID = (int?)cache.GetValue(row, _SubItemIDField.Name);
				}

				if (cache.BqlKeys.Contains(_SiteIDField))
				{
					siteID = (int?)cache.GetValue(row, _SiteIDField.Name);
				}

				bool useDefaultQtyCostImbalanceError = ShouldUseDefaultQtyCostImbalanceError(cache, inventoryID, siteID);

				if (cache.BqlKeys.Contains(_SubItemIDField) && useDefaultQtyCostImbalanceError)
				{
					pars.Add(PXForeignSelectorAttribute.GetValueExt(cache, row, _SubItemIDField.Name));
				}

				if (cache.BqlKeys.Contains(_SiteIDField))
				{
					pars.Add(PXForeignSelectorAttribute.GetValueExt(cache, row, _SiteIDField.Name));
				}

				if (e.Index.IsIn(0, 1) && _SpecificNumberField != null && cache.BqlKeys.Contains(_SpecificNumberField))
					pars.Add(PXForeignSelectorAttribute.GetValueExt(cache, row, _SpecificNumberField.Name));

				throw new UpdateQtyCostStatusImbalanceException(
					inventoryID, subitemID, siteID,
					e.Index.IsIn(0, 1)
						? _SpecificNumberField == null
							? Messages.StatusCheck_QtyNegative
							: Messages.StatusCheck_QtyNegative2
						: useDefaultQtyCostImbalanceError
							? Messages.StatusCheck_QtyCostImblance
							: Messages.StatusCheck_StandardCostExceedsBaseCurrencyPrecision,
					pars.ToArray());
			}
		}

		private bool ShouldUseDefaultQtyCostImbalanceError(PXCache cache, int? inventoryID, int? siteID)
		{
			var inventory = InventoryItem.PK.Find(cache.Graph, inventoryID);
			if (inventory == null || inventory.ValMethod != INValMethod.Standard) return true;

			var commonSetup = (CommonSetup)PXSelect<CommonSetup>.Select(cache.Graph);
			var inSite = INSite.PK.Find(cache.Graph, siteID);
			var baseCurrency = CurrencyCollection.GetCurrency(inSite?.BaseCuryID);

			if (commonSetup == null || baseCurrency == null || commonSetup.DecPlPrcCst <= baseCurrency.DecimalPlaces) return true;

			var inItemSite = INItemSite.PK.Find(cache.Graph, inventoryID, siteID);
			if (inItemSite == null) return true;

			var curySettings = InventoryItemCurySettings.PK.Find(cache.Graph, inventoryID, baseCurrency.CuryID);
			if (curySettings == null) return true;

			var standardCost = inItemSite.StdCostOverride == true ? inItemSite.StdCost ?? decimal.Zero : curySettings.StdCost ?? decimal.Zero;
			// does the value of Standard Cost contain non-zero digits after the precision of the base currency ?
			// if yes, we should advise a user to recalculate item cost to reconcile this discrepancy;
			return Math.Round(standardCost, baseCurrency.DecimalPlaces ?? 0) == standardCost;
		}
	}
}
