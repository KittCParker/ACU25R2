using PX.Common;
using PX.Data;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.SO;
using PX.Objects.SO.GraphExtensions.SOOrderEntryExt;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Manufacturing extension to <see cref="SOOrderLineSplittingAllocatedExtension"/>
	/// </summary>
	[PXProtectedAccess(typeof(SOOrderLineSplittingAllocatedExtension))]
	public abstract class SOOrderLineSplittingAllocatedExtensionAMExtension : PXGraphExtension<SOOrderLineSplittingAllocatedExtension, SOOrderLineSplittingExtension, SOOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturing>();


		/// Uses <seealso cref="SOOrderLineSplittingAllocatedExtension.IsSplitRequired(SOLine)"/>
		[PXProtectedAccess]
		protected abstract bool IsSplitRequired(SOLine line);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.SelectSplits(TLine, bool)"/>
		[PXProtectedAccess]
		protected abstract SOLineSplit[] SelectSplits(SOLineSplit split, bool compareInventoryID = true);

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.SplitCache"/>
		[PXProtectedAccess]
		protected abstract PXCache<SOLineSplit> SplitCache { get; }

		/// Overrides <seealso cref="SOOrderLineSplittingAllocatedExtension.SchedulesEqual(SOLineSplit, SOLineSplit, PXDBOperation)"/>
		[PXOverride]
		public bool SchedulesEqual(SOLineSplit a, SOLineSplit b, PXDBOperation operation,
			Func<SOLineSplit, SOLineSplit, PXDBOperation, bool> base_SchedulesEqual)
		{
			var result = base_SchedulesEqual(a, b, operation);

			if (a != null && b != null && (a.AMProdCreate == true || b.AMProdCreate == true) && (a.RefNoteID != null || b.RefNoteID != null))
			{
				result = result && a.RefNoteID != b.RefNoteID;
			}

			return operation == PXDBOperation.Insert ? result : (result && a.AMProdCreate == b.AMProdCreate);
		}

		/// Overrides <seealso cref="SOOrderLineSplittingExtension.EventHandler(AbstractEvents.IRowUpdated{SOLine})"/>
		[PXOverride]
		public void EventHandlerInternal(AbstractEvents.IRowUpdated<SOLine> e,
			Action<AbstractEvents.IRowUpdated<SOLine>> base_EventHandler)
		{
			if (CanSyncProdCreateSplits(e.Cache, e.Row, e.OldRow))
			{
				var split = SelectFirstSplit(e.Row);
				if (split != null)
				{
					// Must sync before base to make sure increase of line qty will also update existing splits correctly
					SyncProdCreateSplit(e.Row, split);
				}
			}

			base_EventHandler(e);
		}

		/// <summary>
		/// Selection of Mark for Production <see cref="SOLineSplit"/> first. If one doesn't exist then select first available open <see cref="SOLineSplit"/>.
		/// </summary>
		protected virtual SOLineSplit SelectFirstSplit(SOLine soLine)
		{
			return SelectFirstSplit(SelectSplits(SOLineSplit.FromSOLine(soLine)));
		}

		public delegate SOLineSplit[] SelectSplitsDel(SOLineSplit split, bool compareInventoryID);
		/// Overrides <seealso cref="SOOrderLineSplittingExtension.SelectSplits(SOLineSplit, bool)"/>
		[PXOverride]
		public SOLineSplit[] SelectSplits(SOLineSplit split, bool compareInventoryID,
			SelectSplitsDel base_SelectSplits) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			SOLineSplit[] splits = base_SelectSplits(split, compareInventoryID);
			SOLineSplit original = Base.Caches<SOLineSplit>().GetOriginal(split);
			if (split.IsAllocated == false && original != null && original.IsAllocated == true)
				return splits.Where(s => s.GetExtension<SOLineSplitExt>().AMProdOrdID == null).ToArray();
			return splits;
		}

		/// <summary>
		/// Selection of expected first <see cref="SOLineSplit"/>.
		/// </summary>
		/// <param name="splits">Collection of <see cref="SOLineSplit"/> to select from.</param>
		/// <param name="selectFirstProdCreate">when true, find the first mark for production <see cref="SOLineSplit"/>, else will find the first non mark for production <see cref="SOLineSplit"/>.</param>
		protected virtual SOLineSplit SelectFirstSplit(IEnumerable<SOLineSplit> splits, bool selectFirstProdCreate = true)
		{
			if (splits == null)
			{
				return null;
			}

			var firstProdCreate = (SOLineSplit)null;
			var firstNonProdCreate = (SOLineSplit)null;

			foreach (SOLineSplit split in splits)
			{
				if (!IsOpenSplit(split))
				{
					continue;
				}

				if (firstProdCreate == null && selectFirstProdCreate && split.AMProdCreate == true)
				{
					firstProdCreate = split;
				}

				if (firstNonProdCreate == null && split.AMProdCreate != true)
				{
					firstNonProdCreate = split;
				}

				if (firstProdCreate != null && firstNonProdCreate != null)
				{
					break;
				}
			}

			return firstProdCreate ?? firstNonProdCreate;
		}

		protected virtual bool CanSyncProdCreateSplits(PXCache cache, SOLine currentRow, SOLine oldRow)
		{
			//rows not null, not completed, allocation enabled, linetype is inventory or NS
			var notnull = currentRow != null && !currentRow.Completed.GetValueOrDefault() && Base2.IsAllocationEntryEnabled && oldRow != null && currentRow.LineType.IsIn(SOLineType.Inventory, SOLineType.NonInventory);
			if (!notnull)
				return false;

			//key fields match but AM fields do not match
			var keymatch =  cache.ObjectsEqual<SOLine.inventoryID, SOLine.subItemID, SOLine.siteID, SOLine.invtMult, SOLine.uOM, SOLine.projectID, SOLine.taskID>(currentRow, oldRow)
				&& !cache.ObjectsEqual<SOLineExt.aMProdCreate, SOLineExt.aMProdStatusID, SOLineExt.aMOrderType, SOLineExt.aMProdOrdID, SOLineExt.aMProdQtyComplete, SOLineExt.aMProdBaseQtyComplete>(currentRow, oldRow);

			if (keymatch)
				return true;

			//if siteid was the only thing that changed, sync the splits
			var sitechange = cache.ObjectsEqual<SOLine.inventoryID, SOLine.subItemID, SOLine.invtMult, SOLine.uOM, SOLine.projectID, SOLine.taskID>(currentRow, oldRow)
				&& !cache.ObjectsEqual<SOLine.siteID>(currentRow, oldRow);

			return sitechange;
		}

		protected virtual bool IsOpenSplit(SOLineSplit split) => split != null && !split.IsAllocated.GetValueOrDefault() && !split.Completed.GetValueOrDefault();

		protected virtual SOLineSplit SyncProdCreateSplit(SOLine soLine, SOLineSplit split)
		{
			if (!IsOpenSplit(split))
			{
				return null;
			}

			SOLineSplit splitUpd = PXCache<SOLineSplit>.CreateCopy(split);
			var soLineExt = PXCache<SOLine>.GetExtension<SOLineExt>(soLine);
			if (soLine == null || soLineExt == null || soLine.Completed.GetValueOrDefault())
			{
				return null;
			}

			var splitExt = PXCache<SOLineSplit>.GetExtension<SOLineSplitExt>(splitUpd);
			if (splitExt == null)
			{
				return null;
			}

			splitUpd.AMProdCreate = soLineExt.AMProdCreate.GetValueOrDefault();
			splitExt.AMOrderType = soLineExt.AMOrderType;
			splitExt.AMProdOrdID = soLineExt.AMProdOrdID;
			splitExt.AMProdStatusID = soLineExt.AMProdStatusID;
			splitExt.AMProdQtyComplete = soLineExt.AMProdQtyComplete;
			splitExt.AMProdBaseQtyComplete = soLineExt.AMProdBaseQtyComplete;
			return (SOLineSplit)SplitCache.Update(splitUpd);
		}

		/// Overrides <seealso cref="SOOrderLineSplittingExtension.EventHandler(AbstractEvents.IRowInserting{SOLineSplit})"/>
		[PXOverride]
		public void EventHandler(AbstractEvents.IRowInserting<SOLineSplit> e,
			Action<AbstractEvents.IRowInserting<SOLineSplit>> base_EventHandler)
		{
			if (e.Row != null && e.Row.IsAllocated == false)
			{
				var parent = PXParentAttribute.SelectParent<SOLine>(e.Cache, e.Row);
				if (parent != null && PXCache<SOLine>.GetExtension<SOLineExt>(parent)?.AMProdCreate == true)
				{
					var siblingSplit = SelectFirstSplit(PXParentAttribute.SelectSiblings(e.Cache, e.Row, typeof(SOLine)).OfType<SOLineSplit>());
					if (siblingSplit == null || siblingSplit.AMProdCreate != true)
					{
						e.Row.AMProdCreate = true;
					}
				}
			}

			base_EventHandler(e);
		}

		[Obsolete] // Released only for 23r207 & 23r208
		public bool IsSplitEqual(SOLineSplit split, IEnumerable<SOLineSplit> splits)
		{
			if (split == null || splits == null)
			{
				return false;
			}

			return splits.Any(s => s != null
							&& s.OrderNbr == split.OrderNbr
							&& s.OrderType == split.OrderType
							&& s.LineNbr == split.LineNbr
							&& s.InventoryID == split.InventoryID
							&& s.UOM == split.UOM);
		}

		protected virtual void _(Events.RowDeleted<SOLineSplit> e)
		{
			if (e.Row == null)
			{
				return;
			}

			var parent = PXParentAttribute.SelectParent<SOLine>(e.Cache, e.Row);
			if (parent == null)
			{
				return;
			}

			var parentExt = PXCache<SOLine>.GetExtension<SOLineExt>(parent);
			if (!Base.Transactions.Cache.GetStatus(parent).IsDeleted() && parentExt?.AMProdCreate == true)
			{
				var existingNonProdCreateSplit = SelectFirstSplit(PXParentAttribute.SelectSiblings(e.Cache, e.Row, typeof(SOLine)).OfType<SOLineSplit>(), false);
				if (existingNonProdCreateSplit != null)
				{
					existingNonProdCreateSplit.AMProdCreate = true;
					Base.splits.Cache.SetStatus(existingNonProdCreateSplit, PXEntryStatus.Updated);
				}
			}
		}
	}
}
