using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using PX.Objects.SO;

namespace PX.Objects.IN.GraphExtensions.SOOrderEntryExt
{
	public class AddLotSerialPanelExt : AddLotSerialPanelExtBase<SOOrderEntry, SOOrder, SOLine, SOLineSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Selector<Current<SOOrder.orderType>, SOOrderType.requireLocation>))]
		protected virtual void _(Events.CacheAttached<AddLotSerialHeader.showLocation> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(SOOrder.branchID))]
		protected virtual void _(Events.CacheAttached<AddLotSerialHeader.branchID> e) { }

		protected override bool IsDocumentReadonly(SOOrder document)
		{
			return !Base.Transactions.AllowInsert || !IsAddLotSerialNbrButtonVisibleForDocument(document);
		}

		protected override SOLine InsertLine(SOLine newLine, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			SOOrderType orderType = Base.soordertype.Current;

			newLine.InventoryID = lotSerial.InventoryID;
			newLine.SiteID = lotSerial.SiteID;
			newLine.UOM = lotSerial.BaseUnit;

			// fill in these fields only when we need all the information to create an IN document to be present in SO line
			if (orderType == null || orderType.RequireLocation == true || orderType.RequireLotSerial == true)
			{
				newLine.LocationID = lotSerial.LocationID;
			}

			newLine.TranDesc = lotSerial.Descr;

			return Base.Transactions.Insert(newLine);
		}

		protected override SOLineSplit InsertSplit(SOLineSplit newSplit, SOLine line, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			var split = Base.splits.Insert(newSplit);

			split.LotSerialNbr = lotSerial.LotSerialNbr;
			split.IsAllocated = true;
			split = Base.splits.Update(split);

			split.Qty = lotSerial.QtySelected;
			split = Base.splits.Update(split);

			return split;
		}

		protected override void _(Events.RowSelected<SOOrder> e)
		{
			base._(e);

			if (e.Row == null) return;
			showAddLotSerialNbrPanel.SetVisible(IsAddLotSerialNbrButtonVisibleForDocument(e.Row));
		}

		protected virtual bool IsAddLotSerialNbrButtonVisibleForDocument(SOOrder document)
		{
			return document.OrderType.IsNotIn(SOBehavior.BL, SOBehavior.QT);
		}
	}
}
