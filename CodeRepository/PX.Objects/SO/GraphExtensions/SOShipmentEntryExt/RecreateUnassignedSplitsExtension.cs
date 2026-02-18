using System;
using System.Collections.Generic;
using System.Linq;
using PX.Api;
using PX.Common;
using PX.Data;
using PX.Objects.Common;
using PX.Objects.IN;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class RecreateUnassignedSplitsExtension : PXGraphExtension<CreateShipmentExtension, SOShipmentEntry>
	{
		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride]
		public void Persist( // TODO: override PrePersist instead
			Action base_Persist)
		{
			foreach (SOShipLine line in Base.Transactions.Cache.Deleted.
				Concat_(Base.Transactions.Cache.Updated).
				Concat_(Base.Transactions.Cache.Inserted))
			{
				SyncUnassigned(line);
			}

			base_Persist();
		}

		public virtual void SyncUnassigned(SOShipLine line)
		{
			if (line.IsUnassigned != true && line.UnassignedQty == 0m || line.Operation != SOOperation.Issue)
			{
				return;
			}

			var item = InventoryItem.PK.Find(Base, line.InventoryID.Value);
			INLotSerClass lotSerClass = null;
			if (item != null && item.StkItem == true)
			{
				lotSerClass = INLotSerClass.PK.Find(Base, item.LotSerClassID);
			}
			if (lotSerClass == null || lotSerClass.IsManualAssignRequired != true)
			{
				return;
			}

			bool deleteUnassigned = false;
			bool recreateUnassigned = false;
			int? deletedLocation = null;
			decimal? deletedQuantity = null;

			List<PXResult<Unassigned.SOShipLineSplit>> unassignedSplitRows = null;
			var linesCache = Base.Transactions.Cache;
			if (linesCache.GetStatus(line) == PXEntryStatus.Deleted || line.UnassignedQty == 0m)
			{
				deleteUnassigned = true;
			}
			else if (
				Base.unassignedSplits.Cache.Updated.RowCast<Unassigned.SOShipLineSplit>().Any(s => s.LineNbr == line.LineNbr) ||
				Base.unassignedSplits.Cache.Deleted.RowCast<Unassigned.SOShipLineSplit>().Any(s => s.LineNbr == line.LineNbr))
			{
				recreateUnassigned = true;
			}
			else if (
				Base.splits.Cache.Deleted.RowCast<SOShipLineSplit>().Any(s => s.LineNbr == line.LineNbr) ||
				Base.splits.Cache.Updated.RowCast<SOShipLineSplit>().Any(s => s.LineNbr == line.LineNbr &&
					!Base.splits.Cache.ObjectsEqual<SOShipLineSplit.locationID, SOShipLineSplit.lotSerialNbr, SOShipLineSplit.qty>(s, Base.splits.Cache.GetOriginal(s) as SOShipLineSplit)))
			{
				if (Base.IsPPS && lotSerClass?.LotSerTrack == INLotSerTrack.SerialNumbered)
				{
					deletedQuantity = Base.splits.Cache.Deleted.RowCast<SOShipLineSplit>().Sum(s => s.BaseQty);
					if (deletedQuantity == 0)
					{
						deletedQuantity = null;
					}

					var locations = Base.splits.Cache.Deleted.RowCast<SOShipLineSplit>().Where(s => s.LineNbr == line.LineNbr).Select(s => s.LocationID).Distinct();
					if (locations.Count() == 1)
					{
						deletedLocation = locations.First();
					}
				}
				recreateUnassigned = true;
			}
			else if (!Equals(line.LocationID, linesCache.GetValueOriginal<SOShipLine.locationID>(line)) && line.LocationID != null)
			{
				recreateUnassigned = true;
			}
			else
			{
				var insertedSplits = Base.splits.Cache.Inserted.RowCast<SOShipLineSplit>().ToList();
				decimal? insertedSplitsQty = insertedSplits.Sum(s => s.BaseQty ?? 0m);

				unassignedSplitRows =
					PXSelectJoin<Unassigned.SOShipLineSplit,
					LeftJoin<INLocation, On<INLocation.locationID, Equal<Unassigned.SOShipLineSplit.locationID>>>,
					Where<Unassigned.SOShipLineSplit.shipmentNbr, Equal<Required<Unassigned.SOShipLineSplit.shipmentNbr>>,
						And<Unassigned.SOShipLineSplit.lineNbr, Equal<Required<Unassigned.SOShipLineSplit.lineNbr>>>>,
					OrderBy<Asc<INLocation.pickPriority>>>.
					Select(Base, line.ShipmentNbr, line.LineNbr).ToList();
				decimal? unassignedSplitsQty = unassignedSplitRows.Sum(r => ((Unassigned.SOShipLineSplit)r).BaseQty);

				decimal? qtyToReduceUnassigned = unassignedSplitsQty - line.UnassignedQty;
				if (insertedSplitsQty <= qtyToReduceUnassigned)
				{
					var locations = new List<int>();
					var locationsAssignedQty = new Dictionary<int, decimal?>();
					foreach (SOShipLineSplit split in insertedSplits)
					{
						int locationID = split.LocationID ?? -1;
						if (!locationsAssignedQty.ContainsKey(locationID))
						{
							locations.Add(locationID);
							locationsAssignedQty.Add(locationID, 0m);
						}
						locationsAssignedQty[locationID] += split.BaseQty;
					}
					locations.Add(int.MinValue);
					locationsAssignedQty[int.MinValue] = qtyToReduceUnassigned - insertedSplitsQty;

					ApplyAssignedQty(locations, locationsAssignedQty, unassignedSplitRows, true);
					ApplyAssignedQty(locations, locationsAssignedQty, unassignedSplitRows, false);
				}
				else
				{
					recreateUnassigned = true;
				}
			}

			if (deleteUnassigned || recreateUnassigned && deletedQuantity == null)
			{
				DeleteUnassignedSplits(line, unassignedSplitRows);
			}
			line.IsUnassigned = line.UnassignedQty != 0m;

			if (recreateUnassigned && line.IsUnassigned == true)
			{
				decimal? remainQty = null;
				using (new CreateShipmentExtension.SyncUnassignedScope(Base1, line.LocationID ?? deletedLocation, deletedQuantity))
				{
					remainQty = RecreateUnassignedSplits(line, lotSerClass);
				}

				if (remainQty > 0 && line.LocationID != null)
				{
					var pars = new object[]
					{
						linesCache.GetStateExt<SOShipLine.inventoryID>(line),
						linesCache.GetStateExt<SOShipLine.subItemID>(line),
						linesCache.GetStateExt<SOShipLine.siteID>(line),
						linesCache.GetStateExt<SOShipLine.locationID>(line)
					};

					linesCache.RaiseExceptionHandling<SOShipLine.locationID>(line,
						linesCache.GetStateExt<SOShipLine.locationID>(line),
						new PXSetPropertyException(line, IN.Messages.StatusCheck_QtyLocationNegative, PXErrorLevel.Error, pars));

					throw new PXException(IN.Messages.StatusCheck_QtyLocationNegative, pars);
				}
			}
		}

		private void ApplyAssignedQty(
			List<int> locations, Dictionary<int, decimal?> locationsAssignedQty,
			List<PXResult<Unassigned.SOShipLineSplit>> unassignedSplitRows,
			bool onlyCoincidentLocation)
		{
			foreach (int locationID in locations)
			{
				decimal? qtyToAssign = locationsAssignedQty[locationID];
				while (qtyToAssign > 0m && unassignedSplitRows.Count > 0)
				{
					var coincidentLocIndexes = unassignedSplitRows.
						SelectIndexesWhere(r => ((Unassigned.SOShipLineSplit)r).LocationID == locationID);
					int? selectedIndex = coincidentLocIndexes.Any() ? coincidentLocIndexes.First()
						: !onlyCoincidentLocation ? unassignedSplitRows.Count - 1 : null;
					if (!selectedIndex.HasValue)
					{
						break;
					}

					var selectedUnassigned = unassignedSplitRows[selectedIndex.Value];
					var split = (Unassigned.SOShipLineSplit)selectedUnassigned;

					if (qtyToAssign >= split.BaseQty)
					{
						qtyToAssign -= split.BaseQty;
						Base.unassignedSplits.Delete(split);
						unassignedSplitRows.RemoveAt(selectedIndex.Value);
					}
					else
					{
						split.BaseQty -= qtyToAssign;
						split.Qty = INUnitAttribute.ConvertFromBase(Base.unassignedSplits.Cache, split.InventoryID, split.UOM, (decimal)split.BaseQty, INPrecision.QUANTITY);
						qtyToAssign = 0m;
						Base.unassignedSplits.Update(split);
					}
				}
				locationsAssignedQty[locationID] = qtyToAssign;
			}
		}

		public virtual void DeleteUnassignedSplits(SOShipLine line, IEnumerable<PXResult<Unassigned.SOShipLineSplit>> unassignedSplitRows)
		{
			if (unassignedSplitRows == null)
			{
				unassignedSplitRows =
					PXSelect<Unassigned.SOShipLineSplit,
					Where<Unassigned.SOShipLineSplit.shipmentNbr, Equal<Required<Unassigned.SOShipLineSplit.shipmentNbr>>,
						And<Unassigned.SOShipLineSplit.lineNbr, Equal<Required<Unassigned.SOShipLineSplit.lineNbr>>>>>.
					Select(Base, line.ShipmentNbr, line.LineNbr).AsEnumerable();
			}
			foreach (Unassigned.SOShipLineSplit s in unassignedSplitRows)
			{
				Base.unassignedSplits.Cache.Delete(s);
			}
		}

		public virtual decimal? RecreateUnassignedSplits(SOShipLine line, INLotSerClass lotSerClass)
		{
			Base.Transactions.Current = line;

			if (lotSerClass.LotSerAssign == INLotSerAssign.WhenReceived)
			{
				SOLineSplit origSplit =
					PXSelectReadonly<SOLineSplit,
					Where<SOLineSplit.orderType, Equal<Required<SOLineSplit.orderType>>,
						And<SOLineSplit.orderNbr, Equal<Required<SOLineSplit.orderNbr>>,
						And<SOLineSplit.lineNbr, Equal<Required<SOLineSplit.lineNbr>>,
						And<SOLineSplit.splitLineNbr, Equal<Required<SOLineSplit.splitLineNbr>>>>>>>.
					Select(Base, line.OrigOrderType, line.OrigOrderNbr, line.OrigLineNbr, line.OrigSplitLineNbr);

				if (!string.IsNullOrEmpty(origSplit?.LotSerialNbr))
				{
					return Base1.CreateSplitsForAvailableLots(Base1.QuantityToCreate ?? line.UnassignedQty, line.OrigPlanType, origSplit?.LotSerialNbr, line, lotSerClass);
				}
			}

			return Base1.CreateSplitsForAvailableNonLots(Base1.QuantityToCreate ?? line.UnassignedQty, line.OrigPlanType, line, lotSerClass);
		}
	}
}
