using PX.Common;
using PX.Data;
using System;
using System.Linq;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SyncOriginalValues : PXGraphExtension<SOShipmentEntry>
	{
		protected virtual void _(Events.FieldSelecting<SOShipLine, SOShipLine.fullOrderQty> e)
		{
			if (e.Row?.UOM == e.Row?.OrderUOM)
				return;

			e.ReturnValue = e.Row.BaseFullOrderQty;
		}

		protected virtual void _(Events.FieldSelecting<SOShipLine, SOShipLine.fullOpenQty> e)
		{
			if (e.Row?.UOM == e.Row?.OrderUOM)
				return;

			e.ReturnValue = e.Row.BaseFullOpenQty;
		}
	}

	public abstract class SyncOriginalValues<TOrigLine> : PXGraphExtension<SOShipmentEntry> where TOrigLine : class, IBqlTable, new()
	{
		protected virtual void _(Events.RowUpdated<TOrigLine> e)
		{
			if (!CalculateFullOpenQtyCalculationOnTheFly()
				|| Base.Document.Cache.GetStatus(Base.Document.Current).IsIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted))
				return;

			ShippedQtyUpdated(e.Row, GetBaseShippedQty(e.OldRow), refreshUI: true);
		}

		protected virtual bool CalculateFullOpenQtyCalculationOnTheFly()
		{
			return !Base.UnattendedMode && !Base.IsContractBasedAPI;
		}

		protected virtual void ShippedQtyUpdated(TOrigLine row, decimal? originalBaseShippedQty, bool refreshUI = false)
		{
			if (GetBaseShippedQty(row) != originalBaseShippedQty)
			{
				decimal? openQty = GetOpenQty(row);
				decimal? baseOpenQty = GetBaseOpenQty(row);

				var affectedLines = SelectAffectedSOShipLines(row)
					.RowCast<SOShipLine>()
					.ToList();

				foreach (var line in affectedLines)
				{
					Base.Transactions.Cache.SetValue<SOShipLine.fullOpenQty>(line, openQty);
					Base.Transactions.Cache.SetValue<SOShipLine.baseFullOpenQty>(line, baseOpenQty);
					Base.Transactions.Cache.MarkUpdated(line);
				}

				if (refreshUI)
					Base.Transactions.View.RequestRefresh();
			}
		}

		/// Overrides <seealso cref="PXGraph.PrePersist"/>
		[PXOverride]
		public virtual bool PrePersist(
			Func<bool> base_PrePersist)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (CalculateFullOpenQtyCalculationOnTheFly())
				return base_PrePersist();

			foreach (var line in Base.Caches<TOrigLine>().Rows.Updated)
			{
				ShippedQtyUpdated(line, GetOriginalBaseShippedQty(line));
			}

			return base_PrePersist();
		}

		protected abstract decimal? GetOpenQty(TOrigLine line);
		protected abstract decimal? GetBaseOpenQty(TOrigLine line);
		protected abstract decimal? GetOriginalBaseShippedQty(TOrigLine line);
		protected abstract decimal? GetBaseShippedQty(TOrigLine line);
		protected abstract PXResultset<SOShipLine> SelectAffectedSOShipLines(TOrigLine row);
	}
}
