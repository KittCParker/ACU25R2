using PX.Common;
using PX.Data;
using PX.Objects.Common.DAC;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;
using System;
using System.Collections.Generic;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class DropShipLinksExt : PXGraphExtension<POReceiptEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.dropShipments>();
		}

		[PXCopyPasteHiddenView()]
		public PXSelect<DropShipLink,
			Where<DropShipLink.pOOrderType, Equal<Required<POLine.orderType>>,
				And<DropShipLink.pOOrderNbr, Equal<Required<POLine.orderNbr>>,
				And<DropShipLink.pOLineNbr, Equal<Required<POLine.lineNbr>>>>>> DropShipLinks;
		
		[PXCopyPasteHiddenView()]
		public PXSelect<SOTax> SOTaxes;

		[PXCopyPasteHiddenView()]
		public PXSelect<SOTaxTran> SOTaxTrans;

		#region CacheAttached
		[PXCustomizeBaseAttribute(typeof(PXDBStringAttribute), nameof(PXDBFieldAttribute.IsKey), false)]
		public virtual void _(Events.CacheAttached<DropShipLink.sOOrderType> e)
		{
		}

		[PXCustomizeBaseAttribute(typeof(PXDBStringAttribute), nameof(PXDBFieldAttribute.IsKey), false)]
		public virtual void _(Events.CacheAttached<DropShipLink.sOOrderNbr> e)
		{
		}

		[PXCustomizeBaseAttribute(typeof(PXDBIntAttribute), nameof(PXDBFieldAttribute.IsKey), false)]
		public virtual void _(Events.CacheAttached<DropShipLink.sOLineNbr> e)
		{
		}

		[PXCustomizeBaseAttribute(typeof(PXDBStringAttribute), nameof(PXDBFieldAttribute.IsKey), true)]
		public virtual void _(Events.CacheAttached<DropShipLink.pOOrderType> e)
		{
		}


		[PXCustomizeBaseAttribute(typeof(PXDBStringAttribute), nameof(PXDBFieldAttribute.IsKey), true)]
		public virtual void _(Events.CacheAttached<DropShipLink.pOOrderNbr> e)
		{
		}

		[PXCustomizeBaseAttribute(typeof(PXDBIntAttribute), nameof(PXDBFieldAttribute.IsKey), true)]
		public virtual void _(Events.CacheAttached<DropShipLink.pOLineNbr> e)
		{
		}
		#endregion

		#region CreateReceipt

		/// Overrides <seealso cref="POReceiptEntry.PrefetchDropShipLinks(POOrder)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void PrefetchDropShipLinks(POOrder order)
		{
			if (order == null || order.OrderType != POOrderType.DropShip || order.IsLegacyDropShip == true)
				return;

			var linesWithLinksQuery = new PXSelectReadonly2<POLine,
				LeftJoin<DropShipLink, On<DropShipLink.FK.POLine>>,
				Where<POLine.orderType, Equal<Required<POOrder.orderType>>,
					And<POLine.orderNbr, Equal<Required<POOrder.orderNbr>>>>>(Base);

			var fieldsAndTables = new[]
			{
				typeof(POLine.orderType), typeof(POLine.orderNbr), typeof(POLine.lineNbr), typeof(DropShipLink)
			};
			using (new PXFieldScope(linesWithLinksQuery.View, fieldsAndTables))
			{
				int startRow = PXView.StartRow;
				int totalRows = 0;
				foreach (PXResult<POLine, DropShipLink> record in linesWithLinksQuery.View.Select(
					PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns,
					PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows))
				{
					POLine line = record;
					var key = new PXCommandKey(new object[] { line.OrderType, line.OrderNbr, line.LineNbr });

					DropShipLinkStoreCached(record, record);
				}
			}
		}

		/// Overrides <seealso cref="POReceiptEntry.ValidatePOOrder(POOrder)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void ValidatePOOrder(POOrder order)
		{
			if (order.OrderType != POOrderType.DropShip || order.IsLegacyDropShip == true)
				return;

			if (order.SOOrderNbr != null)
			{
				DemandSOOrder soOrder = POOrder.FK.DemandSOOrder.FindParent(Base, order);
				if (!IsDemandOrderReadyForReceipt(soOrder))
				{
					string status = Base.Caches<SO.SOOrder>().GetStateExt<SO.SOOrder.status>(new SO.SOOrder { Status = soOrder.Status })?.ToString();
					throw new PXException(Messages.DropShipReceiptSOStatus, status);
				}
			}
		}

		/// Overrides <seealso cref="POReceiptEntry.ValidatePOLine(POLine, POReceipt)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void ValidatePOLine(POLine poline, POReceipt receipt)
		{
			POOrder order = POLine.FK.Order.FindParent(Base, poline);
			if (order.OrderType != POOrderType.DropShip || order.IsLegacyDropShip == true || receipt.ReceiptType != POReceiptType.POReceipt)
				return;

			if (!IsDropShipOrderReadyForReceipt(order))
			{
				string status = Base.Caches<POOrder>().GetStateExt<POOrder.status>(order)?.ToString();
				throw new FailedToAddPOOrderException(Messages.DropShipPOHasStatus, poline.LineNbr, order.OrderNbr, status);
			}

			if (poline.LineType.IsIn(POLineType.GoodsForDropShip, POLineType.NonStockForDropShip))
			{
				DemandSOOrder soOrder = POOrder.FK.DemandSOOrder.FindParent(Base, order);
				if (!IsDemandOrderReadyForReceipt(soOrder))
				{
					string status = Base.Caches<SO.SOOrder>().GetStateExt<SO.SOOrder.status>(new SO.SOOrder { Status = soOrder.Status })?.ToString();
					throw new FailedToAddPOOrderException(Messages.DropShipReceiptAddPOSOStatus, order.OrderNbr, status);
				}
			}
		}

		/// Overrides <seealso cref="POReceiptEntry.InsertReceiptLine(POReceiptLine, POReceipt, POLine)"/>
		[PXOverride]
		public POReceiptLine InsertReceiptLine(POReceiptLine line, POReceipt receipt, POLine poline,
			Func<POReceiptLine, POReceipt, POLine, POReceiptLine> base_InsertReceiptLine)
		{
			POReceiptLine insertedLine = base_InsertReceiptLine(line, receipt, poline);
			if (line.ReceiptQty < Decimal.Zero || receipt.ReceiptType != POReceiptType.POReceipt)
				return insertedLine;

			POOrder order = POLine.FK.Order.FindParent(Base, poline);
			if (order.OrderType != POOrderType.DropShip || order.IsLegacyDropShip == true)
				return insertedLine;

			var link = GetDropShipLink(poline.OrderType, poline.OrderNbr, poline.LineNbr);
			if (link == null)
				return insertedLine;

			link.InReceipt = true;
			DropShipLinks.Update(link);
			return insertedLine;
		}

		#endregion CreateReceipt

		#region ReleaseReceipt

		/// Overrides <seealso cref="POReceiptEntry.GetLinesToReleaseQuery"/>
		[PXOverride]
		public PXSelectBase<POReceiptLine> GetLinesToReleaseQuery(
			Func<PXSelectBase<POReceiptLine>> base_GetLinesToReleaseQuery)
		{
			PXSelectBase<POReceiptLine> query = base_GetLinesToReleaseQuery();

			query.Join<
				LeftJoin<DropShipLink,
					On<DropShipLink.pOOrderType, Equal<POReceiptLine.pOType>,
						And<DropShipLink.pOOrderNbr, Equal<POReceiptLine.pONbr>,
						And<DropShipLink.pOLineNbr, Equal<POReceiptLine.pOLineNbr>>>>,
				LeftJoin<SO.SOLineSplit,
					On<SO.SOLineSplit.pOType, Equal<POReceiptLine.pOType>,
						And<SO.SOLineSplit.pONbr, Equal<POReceiptLine.pONbr>,
						And<SO.SOLineSplit.pOLineNbr, Equal<POReceiptLine.pOLineNbr>,
						And<SO.SOLineSplit.pOSource, Equal<INReplenishmentSource.dropShipToOrder>>>>>,
				LeftJoin<DemandSOOrder,
					On<DemandSOOrder.orderType, Equal<SO.SOLineSplit.orderType>,
						And<DemandSOOrder.orderNbr, Equal<SO.SOLineSplit.orderNbr>>>>>>>();

			return query;
		}

		/// Overrides <seealso cref="POReceiptEntry.ValidateReceiptLineOnRelease(PXResult{POReceiptLine})"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void ValidateReceiptLineOnRelease(PXResult<POReceiptLine> row)
		{
			POReceiptLine receiptLine = row;
			POOrder order = row.GetItem<POOrder>();
			DropShipLink link = row.GetItem<DropShipLink>();
			SO.SOLineSplit soLineSplit = row.GetItem<SO.SOLineSplit>();
			DemandSOOrder soOrder = row.GetItem<DemandSOOrder>();

			if (order == null || receiptLine.ReceiptType != POReceiptType.POReceipt
				|| receiptLine.LineType.IsNotIn(POLineType.GoodsForDropShip, POLineType.NonStockForDropShip))
				return;

			if (soLineSplit.OrderNbr == null || order.IsLegacyDropShip != true && link.Active != true)
				throw new PXException(Messages.DropShipReceiptLinesNotLinked, order.OrderNbr);

			if (!IsDemandOrderReadyForReceipt(soOrder))
			{
				string status = Base.Caches<SO.SOOrder>().GetStateExt<SO.SOOrder.status>(new SO.SOOrder { Status = soOrder.Status })?.ToString();
				throw new PXException(Messages.DropShipReceiptReleaseWrongSOStatus, receiptLine.ReceiptNbr, soOrder.OrderNbr, status);
			}
		}

		/// Overrides <seealso cref="POReceiptEntry.UpdateReceiptLineOnRelease(PXResult{POReceiptLine}, POLine)"/>
		[PXOverride]
		public POLine UpdateReceiptLineOnRelease(PXResult<POReceiptLine> row, POLine poLine,
			Func<PXResult<POReceiptLine>, POLine, POLine> base_UpdateReceiptLineOnRelease)
		{
			poLine = base_UpdateReceiptLineOnRelease(row, poLine);

			POReceiptLine receiptLine = row;
			POOrder order = row.GetItem<POOrder>();
			if (order == null || receiptLine.ReceiptType != POReceiptType.POReceipt
				|| receiptLine.LineType.IsNotIn(POLineType.GoodsForDropShip, POLineType.NonStockForDropShip))
				return poLine;

			DropShipLink link = row.GetItem<DropShipLink>();
			if (link?.POOrderNbr == null)
				return poLine;

			link = DropShipLinks.Locate(link) ?? link;
			link.BaseReceivedQty += receiptLine.BaseQty;
			link.InReceipt = HasOtherUnreleasedReceipts(receiptLine);
			DropShipLinks.Update(link);

			return poLine;
		}

		public virtual bool HasOtherUnreleasedReceipts(POReceiptLine receiptLine)
		{
			int? otherLinesCount = PXSelectGroupBy<POReceiptLine,
				Where<POReceiptLine.released, NotEqual<True>,
					And<POReceiptLine.pOType, Equal<Required<POReceiptLine.pOType>>,
					And<POReceiptLine.pONbr, Equal<Required<POReceiptLine.pONbr>>,
					And<POReceiptLine.pOLineNbr, Equal<Required<POReceiptLine.pOLineNbr>>,
					And<Where<POReceiptLine.receiptType, NotEqual<Required<POReceiptLine.receiptType>>,
						Or<POReceiptLine.receiptNbr, NotEqual<Required<POReceiptLine.receiptNbr>>,
						Or<POReceiptLine.lineNbr, NotEqual<Required<POReceiptLine.lineNbr>>>>>>>>>>,
				Aggregate<Count>>.Select(Base, receiptLine.POType, receiptLine.PONbr, receiptLine.POLineNbr,
					receiptLine.ReceiptType, receiptLine.ReceiptNbr, receiptLine.LineNbr)
				.RowCount;
			return otherLinesCount > 0;
		}

		#endregion ReleaseReceipt

		protected HashSet<string> prefetched = new HashSet<string>();

		/// Overrides <seealso cref="POReceiptEntry.PrefetchWithDetails"/>
		[PXOverride]  // TODO: use full overriding (include base method)
		public void PrefetchWithDetails()
		{
			POReceipt receipt = Base.Document.Current;
			if (receipt == null || receipt.ReceiptType != POReceiptType.POReceipt || receipt.LineCntr == 0
				|| prefetched.Contains(Base.Document.Current.ReceiptType + Base.Document.Current.ReceiptNbr)
				|| PXView.MaximumRows == 1)
				return;

			var linesWithLinksQuery = new PXSelectReadonly2<POReceiptLine,
				LeftJoin<DropShipLink,
					On<DropShipLink.pOOrderType, Equal<POReceiptLine.pOType>,
					And<DropShipLink.pOOrderNbr, Equal<POReceiptLine.pONbr>,
					And<DropShipLink.pOLineNbr, Equal<POReceiptLine.pOLineNbr>>>>>,
				Where<POReceiptLine.receiptType, Equal<Current<POReceipt.receiptType>>,
					And<POReceiptLine.receiptNbr, Equal<Current<POReceipt.receiptNbr>>,
					And<POReceiptLine.pOLineNbr, IsNotNull>>>>(Base);

			var fieldsAndTables = new[]
			{
				typeof(POReceiptLine.receiptType), typeof(POReceiptLine.receiptNbr), typeof(POReceiptLine.lineNbr),
				typeof(POReceiptLine.pOType), typeof(POReceiptLine.pONbr), typeof(POReceiptLine.pOLineNbr),
				typeof(DropShipLink)
			};
			using (new PXFieldScope(linesWithLinksQuery.View, fieldsAndTables))
			{
				int startRow = PXView.StartRow;
				int totalRows = 0;
				foreach (PXResult<POReceiptLine, DropShipLink> record in linesWithLinksQuery.View.Select(
					PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns,
					PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows)) 
				{
					DropShipLinkStoreCached(record, record);
				}
			}

			prefetched.Add(Base.Document.Current.ReceiptType + Base.Document.Current.ReceiptNbr);
		}


		public virtual DropShipLink GetDropShipLink(string orderType, string orderNbr, int? lineNbr)
		{
			if (orderType == null || orderNbr == null || lineNbr == null)
				return null;

			return DropShipLinks.SelectWindowed(0, 1, orderType, orderNbr, lineNbr);
		}

		public virtual void DropShipLinkStoreCached(DropShipLink link, POReceiptLine line)
		{
			var list = new List<object>(1);

			if (link?.POOrderType != null)
				list.Add(link);

			DropShipLinks.StoreResult(list, PXQueryParameters.ExplicitParameters(line.POType, line.PONbr, line.POLineNbr));
		}

		public virtual void DropShipLinkStoreCached(DropShipLink link, POLine line)
		{
			var list = new List<object>(1);

			if (link?.POOrderType != null)
				list.Add(link);

			DropShipLinks.StoreResult(list, PXQueryParameters.ExplicitParameters(line.OrderType, line.OrderNbr, line.LineNbr));
		}

		public virtual bool IsDemandOrderReadyForReceipt(DemandSOOrder soOrder)
		{
			return soOrder.Hold != true && soOrder.Approved == true && soOrder.PrepaymentReqSatisfied == true;
		}

		public virtual bool IsDropShipOrderReadyForReceipt(POOrder order)
		{
			return order.Hold != true && order.Approved == true && order.PrintedExt == true && order.EmailedExt == true && order.Cancelled != true
				&& order.LinesToCloseCntr > 0 && order.LinesToCompleteCntr > 0 && (order.DropShipOpenLinesCntr == 0 || order.DropShipNotLinkedLinesCntr == 0);
		}

		protected virtual void _(Events.RowDeleted<POReceiptLine> e)
		{
			var link = GetDropShipLink(e.Row.POType, e.Row.PONbr, e.Row.POLineNbr);
			if (link != null)
			{
				link.InReceipt = HasOtherUnreleasedReceipts(e.Row);
				DropShipLinks.Update(link);
			}
		}

		protected virtual void _(Events.RowUpdated<POLine> e)
		{
			if (e.Row.Completed == e.OldRow.Completed)
				return;

			var link = GetDropShipLink(e.Row.OrderType, e.Row.OrderNbr, e.Row.LineNbr);
			if (link != null)
			{
				link.POCompleted = e.Row.Completed;
				DropShipLinks.Update(link);
			}
		}

		private bool IsGoodsForDropShipOrProject(POReceiptLine poReceiptLine)
		{
			return (poReceiptLine != null &&
					poReceiptLine.LineType.IsIn(POLineType.GoodsForDropShip, POLineType.GoodsForProject));
		}

		protected virtual void _(Events.FieldUpdated<POReceiptLine, POReceiptLine.inventoryID> e)
		{
			if (IsGoodsForDropShipOrProject(e.Row))
				e.Cache.SetDefaultExt<POReceiptLine.lotSerialNbrRequiredForDropship>(e.Row);
		}

		protected virtual void _(Events.FieldDefaulting<POReceiptLine, POReceiptLine.lotSerialNbrRequiredForDropship> e)
		{
			if (IsGoodsForDropShipOrProject(e.Row))
			{
				var inventoryItem = InventoryItem.PK.Find(Base, e.Row.InventoryID);

				if (inventoryItem != null)
				{
					var lotSerClass = INLotSerClass.PK.Find(Base, inventoryItem.LotSerClassID);
					e.NewValue = lotSerClass?.RequiredForDropship == true;
					e.Cancel = true;
				}
			}
		}
	}
}
