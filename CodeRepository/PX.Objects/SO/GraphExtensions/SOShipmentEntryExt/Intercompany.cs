using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CM.Extensions;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.Extensions.MultiCurrency;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PO;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	public class Intercompany : PXGraphExtension<CreateShipmentExtension, ConfirmShipmentExtension, SOShipmentEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.interBranch>()
			&& PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();

		public PXAction<SOShipment> generatePOReceipt;
		[PXUIField(DisplayName = "Generate PO Receipt", MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Select)]
		[PXButton]
		protected virtual IEnumerable GeneratePOReceipt(PXAdapter adapter)
		{
			Base.Save.Press();

			SOShipment shipment = Base.Document.Current;
			List<PXResult<SOShipLine, SOLine>> shipLines =
				SelectFrom<SOShipLine>
					.InnerJoin<SOLine>.On<SOShipLine.FK.OrderLine>
					.Where<SOShipLine.FK.Shipment.SameAsCurrent>
					.View.Select(Base).AsEnumerable()
					.Cast<PXResult<SOShipLine, SOLine>>()
					.ToList();

			PXLongOperation.StartOperation(Base, () =>
			{
				var baseGraph = PXGraph.CreateInstance<SOShipmentEntry>();
				var ext = baseGraph.GetExtension<Intercompany>();
				ext.GenerateIntercompanyPOReceipt(shipment, shipLines, null, null);
			});

			yield return shipment;
		}

		public virtual POReceipt GenerateIntercompanyPOReceipt(
			SOShipment shipment,
			List<PXResult<SOShipLine, SOLine>> shipLines,
			bool? holdValue,
			DateTime? receiptDate)
		{
			if (!string.IsNullOrEmpty(shipment.IntercompanyPOReceiptNbr)
				|| shipment.ShipmentType != SOShipmentType.Issue
				|| shipment.Operation != SOOperation.Issue)
			{
				throw new PXInvalidOperationException();
			}
			SOOrder[] salesOrders = SelectFrom<SOOrder>
				.InnerJoin<SOOrderShipment>.On<SOOrderShipment.FK.Order>
				.Where<SOOrderShipment.FK.Shipment.SameAsCurrent>
				.View.SelectMultiBound(Base, new[] { shipment }).RowCast<SOOrder>().ToArray();
			Dictionary<SOOrder, POOrder> purchaseOrders = new Dictionary<SOOrder, POOrder>(Base.Caches<SOOrder>().GetComparer());
			Branch vendorBranch = Branch.PK.Find(Base, shipment.OrderBranchID);
			Vendor vendor = Vendor.PK.Find(Base, vendorBranch?.BAccountID);
			if (vendor == null)
			{
				throw new PXException(Messages.BranchIsNotExtendedToVendor, vendorBranch?.BranchCD.TrimEnd());
			}
			var customerBranch = PXAccess.GetBranchByBAccountID(shipment.CustomerID);

			foreach (SOOrder so in salesOrders)
			{
				POOrder po = null;
				if (so.Behavior == SOBehavior.SO)
				{
					po = POOrder.PK.Find(Base, so.IntercompanyPOType, so.IntercompanyPONbr);
				}
				else if (so.Behavior == SOBehavior.RM)
				{
					po = SelectFrom<POOrder>
						.InnerJoin<POOrderReceipt>
							.On<POOrderReceipt.FK.Order>
						.Where<
							POOrderReceipt.receiptType.IsEqual<POReceiptType.poreturn>
							.And<POOrderReceipt.receiptNbr.IsEqual<@P.AsString>>>
						.View.ReadOnly
						.Select(Base, so.IntercompanyPOReturnNbr);

				}
				if (po != null)
				{
					if (po.Cancelled == true)
					{
						throw new PXException(Messages.POCancelledPRCannotBeCreated, po.OrderNbr);
					}

					if (po.OrderType == POOrderType.DropShip)
					{
						if (po.Status != POOrderStatus.Open)
						{
							var status = POOrderStatus.ListAttribute.GetLocalizedLabel<POOrder.status>(Base.Caches[typeof(POOrder)], po);
							throw new PXException(Messages.CannotCreatePOReceiptWhenPOIsNotOpen, po.OrderNbr, status);
						}

						SOOrder customerSo = SOOrder.PK.Find(Base, po.SOOrderType, po.SOOrderNbr);

						if (customerSo.Hold == true)
						{
							throw new PXException(Messages.CannotCreatePOReceiptWhenCustomerSOIsOnHold, customerSo.OrderNbr);
						}
					}

					purchaseOrders.Add(so, po);
				}
			}

			var graph = PXGraph.CreateInstance<POReceiptEntry>();
			var firstPO = purchaseOrders.Values.FirstOrDefault();
			var firstSO = salesOrders.First();
			CurrencyInfo origCuryInfo = graph.MultiCurrencyExt.GetCurrencyInfo(firstPO?.CuryInfoID ?? firstSO.CuryInfoID);
			CurrencyInfo curyInfo = graph.MultiCurrencyExt.CloneCurrencyInfo(origCuryInfo);

			var doc = new POReceipt
			{
				ReceiptType = POReceiptType.POReceipt,
				ReceiptDate = receiptDate,
				BranchID = customerBranch.BranchID,
				CuryID = curyInfo.CuryID,
				CuryInfoID = curyInfo.CuryInfoID
			};
			doc = PXCache<POReceipt>.CreateCopy(graph.Document.Insert(doc));
			doc.VendorID = vendor.BAccountID;
			doc = PXCache<POReceipt>.CreateCopy(graph.Document.Update(doc));
			doc.BranchID = customerBranch.BranchID;
			doc = PXCache<POReceipt>.CreateCopy(graph.Document.Update(doc));
			curyInfo = graph.MultiCurrencyExt.GetCurrencyInfo(doc.CuryInfoID);

			curyInfo.CuryID = origCuryInfo.CuryID;
			if (string.Equals(origCuryInfo.BaseCuryID, curyInfo.BaseCuryID, StringComparison.OrdinalIgnoreCase))
			{
				curyInfo.CuryRateTypeID = origCuryInfo.CuryRateTypeID;
			}
			curyInfo = graph.MultiCurrencyExt.currencyinfo.Update(curyInfo);

			doc.CuryID = curyInfo.CuryID;
			doc.ProjectID = firstPO?.ProjectID ?? firstSO.ProjectID;
			doc.AutoCreateInvoice = false;
			doc.InvoiceNbr = shipment.ShipmentNbr;
			doc.IntercompanyShipmentNbr = shipment.ShipmentNbr;
			doc = graph.Document.Update(doc);

			foreach (PXResult<SOShipLine, SOLine> shipLine in shipLines)
			{
				SOLine soLine = shipLine;
				SOOrder so = salesOrders.FirstOrDefault(order => order.OrderNbr == soLine.OrderNbr && order.OrderType == soLine.OrderType);
				purchaseOrders.TryGetValue(so, out POOrder po);
				GeneratePOReceiptLine(graph, po, shipLine, so, soLine);
			}

			if (graph.Document.Current != null)
			{
				doc = PXCache<POReceipt>.CreateCopy(graph.Document.Current);
				doc.ControlQty = doc.OrderQty;
				graph.Document.Update(doc);
			}

			var uniquenessChecker = new UniquenessChecker<
				SelectFrom<POReceipt>
				.Where<POReceipt.FK.IntercompanyShipment.SameAsCurrent.
					And<POReceipt.canceled.IsEqual<False>>>>(shipment);
			graph.OnBeforeCommit += uniquenessChecker.OnBeforeCommitImpl;
			try
			{
				graph.Save.Press();

				if (holdValue != null)
				{
					if (holdValue == true)
						graph.putOnHold.Press();
					else
						graph.releaseFromHold.Press();
				}
			}
			finally
			{
				graph.OnBeforeCommit -= uniquenessChecker.OnBeforeCommitImpl;
			}

			return graph.Document.Current;
		}

		protected virtual POReceiptLine GeneratePOReceiptLine(
			POReceiptEntry graph,
			POOrder po,
			SOShipLine shipLine,
			SOOrder so,
			SOLine soLine)
		{
			POReceiptLine line;
			POLine poLine = null;
			if (po != null)
			{
				if (so.Behavior == SOBehavior.SO)
				{
					poLine = POLine.PK.Find(graph, po?.OrderType, po?.OrderNbr, soLine.IntercompanyPOLineNbr);
				}
				else if (so.Behavior == SOBehavior.RM)
				{
					SOLine receiptSOLine = SOLine.FK.OriginalOrderLine.FindParent(graph, soLine);
					if (receiptSOLine != null)
					{
						poLine = SelectFrom<POLine>
							.InnerJoin<POReceiptLine>.On<POReceiptLine.FK.OrderLine>
							.Where<POReceiptLine.receiptType.IsEqual<POReceiptType.poreturn>
								.And<POReceiptLine.receiptNbr.IsEqual<@P.AsString>>
								.And<POReceiptLine.lineNbr.IsEqual<@P.AsInt>>>
							.View.ReadOnly
							.Select(graph, so.IntercompanyPOReturnNbr, receiptSOLine.IntercompanyPOLineNbr);
					}
				}
			}
			if (poLine != null)
			{
				bool isLSEntryBlocked = !POLineType.IsNonStockNonServiceNonDropShip(poLine.LineType);

				line = graph.AddPOLine(poLine, isLSEntryBlocked);
				line.IsLSEntryBlocked = isLSEntryBlocked;
				graph.AddPOOrderReceipt(poLine.OrderType, poLine.OrderNbr);
			}
			else
			{
				line = new POReceiptLine
				{
					IsStockItem = shipLine.IsStockItem,
					InventoryID = shipLine.InventoryID,
					SubItemID = shipLine.SubItemID,
					IsLSEntryBlocked = true,
				};
				line = PXCache<POReceiptLine>.CreateCopy(graph.transactions.Insert(line));
				line.ProjectID = soLine.ProjectID;
				line.TaskID = soLine.TaskID;
				line.CostCodeID = soLine.CostCodeID;
				line = graph.transactions.Update(line);

				line.IsLSEntryBlocked = !POLineType.IsNonStockNonServiceNonDropShip(line.LineType);
			}
			line = PXCache<POReceiptLine>.CreateCopy(line);
			line.UOM = shipLine.UOM;
			line.TranDesc = shipLine.TranDesc;
			line = PXCache<POReceiptLine>.CreateCopy(graph.transactions.Update(line));
			line.Qty = shipLine.ShippedQty;
			line = PXCache<POReceiptLine>.CreateCopy(graph.transactions.Update(line));

			CurrencyInfo curyInfo = graph.FindImplementation<IPXCurrencyHelper>().GetDefaultCurrencyInfo();

			line.CuryUnitCost = soLine.CuryUnitPrice;
			line.ManualPrice = true;
			line = PXCache<POReceiptLine>.CreateCopy(graph.transactions.Update(line));
			decimal? ratio = soLine.BaseQty == 0m ? 1m : shipLine.BaseQty / soLine.BaseQty;
			line.CuryExtCost = curyInfo.RoundCury((soLine.CuryExtPrice * ratio) ?? 0m);
			line = PXCache<POReceiptLine>.CreateCopy(graph.transactions.Update(line));
			line.DiscPct = soLine.DiscPct;
			line = PXCache<POReceiptLine>.CreateCopy(graph.transactions.Update(line));
			line.CuryDiscAmt = curyInfo.RoundCury((soLine.CuryDiscAmt * ratio) ?? 0m);
			line = PXCache<POReceiptLine>.CreateCopy(graph.transactions.Update(line));

			line.IsLSEntryBlocked = false;
			line.IntercompanyShipmentLineNbr = shipLine.LineNbr;
			line = graph.transactions.Update(line);
			graph.transactions.Cache.SetDefaultExt<POReceiptLine.locationID>(line);

			if (line.IsStockItem == true && (line.LineType != POLineType.GoodsForDropShip || IsLotSerNumberedRequiredForDropship(line)))
			{
				List<SOShipLineSplit> shipLineSplits = SelectFrom<SOShipLineSplit>
					.Where<SOShipLineSplit.FK.ShipmentLine.SameAsCurrent>
					.View.SelectMultiBound(graph, new[] { shipLine })
					.RowCast<SOShipLineSplit>().ToList();
				foreach (SOShipLineSplit shipLineSplit in shipLineSplits)
				{
					var split = new POReceiptLineSplit
					{
						InventoryID = shipLineSplit.InventoryID,
						SubItemID = shipLineSplit.SubItemID,
						LotSerialNbr = shipLineSplit.LotSerialNbr,
						ExpireDate = shipLineSplit.ExpireDate,
					};
					split = PXCache<POReceiptLineSplit>.CreateCopy(graph.splits.Insert(split));
					split.Qty = shipLineSplit.Qty;
					split = graph.splits.Update(split);
				}
			}

			return line;
		}

		private bool IsLotSerNumberedRequiredForDropship(POReceiptLine line)
		{
			var item = InventoryItem.PK.Find(Base, line.InventoryID);
			if (item?.StkItem == false)
			{
				return false;
			}
			var lotSerClass = INLotSerClass.PK.Find(Base, item.LotSerClassID);
			return lotSerClass.LotSerTrack.IsIn(INLotSerTrack.SerialNumbered, INLotSerTrack.LotNumbered) && lotSerClass.RequiredForDropship == true;
		}

		/// Overrides <seealso cref="CreateShipmentExtension.SetShipmentFieldsFromOrigDocument(SOShipment, CreateShipmentArgs, bool)"/>
		[PXOverride]
		public bool SetShipmentFieldsFromOrigDocument(SOShipment shipment, CreateShipmentArgs args,bool newlyCreated,
			Func<SOShipment, CreateShipmentArgs, bool, bool> base_SetShipmentFieldsFromOrigDocument)
		{
			bool result = base_SetShipmentFieldsFromOrigDocument(shipment, args, newlyCreated);
			if (args.Order == null)
			{
				return result;
			}
			bool? isIntercompany = (bool?) PXFormulaAttribute.Evaluate<SOShipment.isIntercompany>(Base.Document.Cache, shipment);
			if (isIntercompany == true)
			{
				if (shipment.OrderBranchID == null)
				{
					shipment.OrderBranchID = args.Order.BranchID;
				}
				else if (shipment.OrderBranchID != args.Order.BranchID)
				{
					throw new PXException(Messages.IntercompanyShipmentAlreadyContainsOrderWithDifferentBranchID);
				}
			}

			return result;
		}

		/// Overrides <seealso cref="CreateShipmentExtension.GetShipmentFieldLookups(CreateShipmentArgs)"/>
		[PXOverride]
		public FieldLookup[] GetShipmentFieldLookups(CreateShipmentArgs args,
			Func<CreateShipmentArgs, FieldLookup[]> base_GetShipmentFieldLookups)
		{
			if (args.Order == null)
			{
				return base_GetShipmentFieldLookups(args);
			}

			var list = new List<FieldLookup>(base_GetShipmentFieldLookups(args));
			bool isIntercompany = SOShipmentType.Issue == args.ShipmentType &&
								  Customer.PK.Find(Base, args.Order.CustomerID)?.IsBranch == true;
			if (isIntercompany)
			{
				list.Add(new FieldLookup<SOShipment.orderBranchID>(args.Order.BranchID));
			}

			return list.ToArray();
		}

		/// Overrides <seealso cref="ConfirmShipmentExtension.GroupShipLinesForInvoicing(SOShipment)"/>
		[PXOverride]
		public void GroupShipLinesForInvoicing(SOShipment ship,
			Action<SOShipment> base_GroupShipLinesForInvoicing)
		{
			if (ship.IsIntercompany != true)
			{
				base_GroupShipLinesForInvoicing(ship);
			}
			else
			{
				foreach (var shipGroupBySOLine in Base.Transactions.Cache.Updated.RowCast<SOShipLine>()
					.Where(sl => sl.ShipmentNbr == ship.ShipmentNbr && sl.ShipmentType == ship.ShipmentType)
					.GroupBy(sl => new { sl.OrigOrderType, sl.OrigOrderNbr, sl.OrigLineNbr }))
				{
					int cnt = 0;
					shipGroupBySOLine.ForEach(sl => sl.InvoiceGroupNbr = ++cnt);
				}
			}
		}

		protected virtual void _(Events.RowSelecting<SOShipment> eventArgs)
		{
			if (eventArgs.Row == null
				|| eventArgs.Row.ShipmentType != SOShipmentType.Issue
				|| eventArgs.Row.Operation != SOOperation.Issue)
				return;

			if (eventArgs.Row.IsIntercompany == true)
			{
				using (new PXReadBranchRestrictedScope())
				{
					// Acuminator disable once PX1042 DatabaseQueriesInRowSelecting [false positive]
					POReceipt intercompanyPOReceipt =
						SelectFrom<POReceipt>.
						Where<POReceipt.FK.IntercompanyShipment.SameAsCurrent.
							And<POReceipt.canceled.IsEqual<False>>>
						.View.SelectSingleBound(Base, new[] { eventArgs.Row });
					eventArgs.Row.IntercompanyPOReceiptNbr = intercompanyPOReceipt?.ReceiptNbr;
				}
			}
		}

		protected virtual void _(Events.RowSelected<SOShipment> eventArgs)
		{
			if (eventArgs.Row == null)
				return;

			bool isIntercompanyIssue =
				eventArgs.Row.ShipmentType == SOShipmentType.Issue
				&& eventArgs.Row.IsIntercompany == true;
			eventArgs.Cache.Adjust<PXUIFieldAttribute>(eventArgs.Row)
				.For<SOShipment.intercompanyPOReceiptNbr>(a =>
				{
					a.Visible = isIntercompanyIssue;
					a.Enabled = false;
				})
				.For<SOShipment.excludeFromIntercompanyProc>(a =>
				{
					a.Visible = isIntercompanyIssue;
					a.Enabled = true;
				});

			if (isIntercompanyIssue)
			{
				eventArgs.Cache.AllowUpdate = true; // needed to enable ExcludeFromIntercompanyProc
				PXUIFieldAttribute.SetEnabled<SOShipment.shipmentNbr>(eventArgs.Cache, eventArgs.Row);
			}
		}

		protected virtual void _(Events.RowInserted<SOOrderShipment> eventArgs)
		{
			if (Base.Document.Current != null)
			{
				if (Base.Document.Current.IsIntercompany == true && Base.Document.Current.OrderBranchID == null)
				{
					SOOrder order = SOOrder.PK.Find(Base, eventArgs.Row.OrderType, eventArgs.Row.OrderNbr);
					Base.Document.Current.OrderBranchID = order.BranchID;
				}
			}
		}

		protected virtual void _(Events.RowDeleted<SOOrderShipment> eventArgs)
		{
			if (Base.Document.Current != null)
			{
				if (Base.Document.Current.IsIntercompany == true && !Base.Transactions.Any())
				{
					Base.Document.Current.OrderBranchID = null;
				}
			}
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<Current<SOShipment.orderBranchID>, IsNull, Or<SOOrder.branchID, Equal<Current<SOShipment.orderBranchID>>>>),
			Messages.IntercompanyShipmentAlreadyContainsOrderWithDifferentBranchID)]
		protected virtual void _(Events.CacheAttached<AddSOFilter.orderNbr> e)
		{
		}
	}
}
