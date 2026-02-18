using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using System;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SyncOriginalValuesSOLine : SyncOriginalValues<SOLine2>
	{
		/// Overrides <seealso cref="SOShipmentEntry.UpdateOrigValues(SOShipLine, SOLine, decimal?)"/>
		[PXOverride]
		public void UpdateOrigValues(SOShipLine shipline, SOLine soline, decimal? baseOrigQty,
			Action<SOShipLine, SOLine, decimal?> base_UpdateOrigValues)
		{
			base_UpdateOrigValues(shipline, soline, baseOrigQty);

			shipline.ShipComplete = soline.ShipComplete;
			shipline.CompleteQtyMin = soline.CompleteQtyMin;
			shipline.OrderUOM = soline.UOM;
			shipline.FullOrderQty = soline.LineSign * soline.OrderQty;
			shipline.BaseFullOrderQty = soline.LineSign * soline.BaseOrderQty;
			shipline.FullOpenQty = soline.LineSign * (soline.OrderQty - soline.ShippedQty);
			shipline.BaseFullOpenQty = soline.LineSign * (soline.BaseOrderQty - soline.BaseShippedQty);
			shipline.BaseOrigOrderQty = baseOrigQty;
			shipline.OrigOrderQty = (shipline.UOM == shipline.OrderUOM && baseOrigQty == shipline.BaseFullOrderQty) ? shipline.FullOrderQty
				: INUnitAttribute.ConvertFromBase(Base.Transactions.Cache, shipline.InventoryID, shipline.UOM, baseOrigQty ?? 0m, INPrecision.QUANTITY);
		}

		protected override decimal? GetOpenQty(SOLine2 line)
		{
			return line.LineSign * (line.OrderQty - line.ShippedQty);
		}

		protected override decimal? GetBaseOpenQty(SOLine2 line)
		{
			return line.LineSign * (line.BaseOrderQty - line.BaseShippedQty);
		}

		protected override decimal? GetOriginalBaseShippedQty(SOLine2 line)
		{
			return line.OriginalBaseShippedQty;
		}

		protected override decimal? GetBaseShippedQty(SOLine2 line)
		{
			return line.BaseShippedQty;
		}

		protected override PXResultset<SOShipLine> SelectAffectedSOShipLines(SOLine2 row)
		{
			return SelectFrom<SOShipLine>
				.Where<SOShipLine.FK.Shipment.SameAsCurrent
					.And<SOShipLine.origOrderType.IsEqual<@P.AsString.ASCII>>
					.And<SOShipLine.origOrderNbr.IsEqual<@P.AsString>>
					.And<SOShipLine.origLineNbr.IsEqual<@P.AsInt>>>
				.View.Select(Base, row.OrderType, row.OrderNbr, row.LineNbr);
		}
	}
}
