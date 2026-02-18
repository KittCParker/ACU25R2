using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.SO;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	using POOrderFilter = POReceiptEntry.POOrderFilter;

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class AddTransferDialog : PXGraphExtension<POReceiptEntry>
	{
		#region Initialization
		public override void Initialize()
		{
			_subItemInfo = new(() => new SubItemInfo(Base));

			openTransfers.Cache.AllowInsert = false;
			openTransfers.Cache.AllowDelete = false;
			openTransfers.Cache.AllowUpdate = true;
			openTransfers.Cache.AdjustUIReadonly()
				.ForAllFields(a => a.Enabled = false)
				.For<SOOrderShipment.selected>(a => a.Enabled = true)
				.For<SOOrderShipment.orderType>(a => a.Visible = true)
				.SameFor<SOOrderShipment.orderNbr>()
				.SameFor<SOOrderShipment.shipmentNbr>();
		}
		#endregion

		#region DAC Overrides
		#region INRegister
		[PXMergeAttributes]
		[PXCustomizeBaseAttribute(typeof(SiteAttribute), nameof(SiteAttribute.DisplayName), "From Warehouse")]
		protected virtual void _(Events.CacheAttached<INRegister.siteID> e) { }

		[PXMergeAttributes]
		[PXCustomizeBaseAttribute(typeof(ToSiteAttribute), nameof(ToSiteAttribute.DisplayName), "To Warehouse")]
		protected virtual void _(Events.CacheAttached<INRegister.toSiteID> e) { }
		#endregion
		#region POReceiptToShipmentLink
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXMergeAttributes, PXDefault(typeof(POReceipt.receiptType))]
		protected virtual void _(Events.CacheAttached<POReceiptToShipmentLink.receiptType> e) { }

		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXMergeAttributes, PXDBDefault(typeof(POReceipt.receiptNbr))]
		protected virtual void _(Events.CacheAttached<POReceiptToShipmentLink.receiptNbr> e) { }
		#endregion
		#endregion

		#region Event Handlers
		protected virtual void _(Events.RowSelected<POReceipt> e)
		{
			if (e.Row == null)
				return;

			addTransfer.SetVisible(e.Row.ReceiptType == POReceiptType.TransferReceipt);
			addTransfer.SetEnabled(e.Row.ReceiptType == POReceiptType.TransferReceipt && e.Row.SiteID != null);
		}
		#endregion

		#region Views
		[PXCopyPasteHiddenView]
		public
			SelectFrom<SOOrderShipment>.
			InnerJoin<SOOrder>.On<SOOrderShipment.FK.Order>.
			InnerJoin<INTransferInTransitSO>.On<INTransferInTransitSO.sOShipmentNbr.IsEqual<SOOrderShipment.shipmentNbr>>.
			Where<
				INTransferInTransitSO.origModule.IsEqual<BatchModule.moduleSO>.
				And<SOOrderShipment.invtDocType.IsEqual<INDocType.transfer>>>.
			View openTransfers;

		public IEnumerable OpenTransfers()
		{
			if(Base.Document.Current?.ReceiptType != POReceiptType.TransferReceipt)
				yield break;

			Dictionary<POReceiptLine, int> usedTransfer = new(new SOOrderShipmentComparer());

			int count;
			foreach (POReceiptLine receiptLine in Base.transactions.Cache.Inserted)
			{
				if (receiptLine.OrigRefNbr != null)
				{
					usedTransfer.TryGetValue(receiptLine, out count);
					usedTransfer[receiptLine] = count + 1;
				}
			}

			foreach (POReceiptLine receiptLine in Base.transactions.Cache.Deleted)
			{
				if (receiptLine.OrigRefNbr != null && Base.transactions.Cache.GetStatus(receiptLine) != PXEntryStatus.InsertedDeleted)
				{
					usedTransfer.TryGetValue(receiptLine, out count);
					usedTransfer[receiptLine] = count - 1;
				}
			}

			BqlCommand selectSites = new SelectFrom<INSite>.Where<MatchWithBranch<INSite.branchID>>();
			PXResultset<SOOrderShipment> results;
			using (new PXReadBranchRestrictedScope())
			{
				results =
					SelectFrom<SOOrderShipment>.
					InnerJoin<INTransitLineStatus>.On<
						INTransitLineStatus.sOShipmentNbr.IsEqual<SOOrderShipment.shipmentNbr>.
						And<INTransitLineStatus.sOOrderType.IsEqual<SOOrderShipment.orderType>>.
						And<INTransitLineStatus.sOOrderNbr.IsEqual<SOOrderShipment.orderNbr>>>.
					InnerJoin<INSite>.On<INSite.siteID.IsEqual<INTransitLineStatus.toSiteID>>.
					InnerJoin<SOOrder>.On<SOOrderShipment.FK.Order>.
					LeftJoin<POReceiptLine>.On<
						POReceiptLine.origDocType.IsEqual<INDocType.transfer>.
						And<POReceiptLine.origRefNbr.IsEqual<INTransitLineStatus.transferNbr>>.
						And<POReceiptLine.origLineNbr.IsEqual<INTransitLineStatus.transferLineNbr>>.
					And<
						POReceiptLine.released.IsNotEqual<True>.
						Or<POReceiptLine.iNReleased.IsNotEqual<True>>>>.
					Where<
						POReceiptLine.receiptNbr.IsNull.
						And<INTransitLineStatus.qtyOnHand.IsGreater<decimal0>>.
						And<INTransitLineStatus.origModule.IsEqual<BatchModule.moduleSO>>.
						And<SOOrderShipment.invtDocType.IsEqual<INDocType.transfer>>.
						And<SOOrderShipment.shipmentType.IsEqual<SOShipmentType.transfer>>.
						And<Match<INSite, Current<AccessInfo.userName>>>.
						And<INTransitLineStatus.toSiteID.IsEqual<POReceipt.siteID.FromCurrent>>.
						And<
							POOrderFilter.shipFromSiteID.FromCurrent.IsNull.
							Or<INTransitLineStatus.fromSiteID.IsEqual<POOrderFilter.shipFromSiteID.FromCurrent>>>>.
					AggregateTo<
						GroupBy<SOOrderShipment.shipmentNbr>,
						GroupBy<SOOrderShipment.orderNbr>,
						GroupBy<SOOrderShipment.orderType>,
						Count>.
					View.Select(Base);
			}

			PXCache siteCache = Base.Caches<INSite>();
			foreach (PXResult<SOOrderShipment, INTransitLineStatus, INSite, SOOrder> res in results)
			{
				var (orderShipment, lineStatus, site, order) = res;

				if (selectSites.Meet(siteCache, site))
				{
					INTransferInTransitSO transfer = new()
					{
						FromSiteID = lineStatus?.FromSiteID,
						ToSiteID = lineStatus?.ToSiteID,
						SOOrderType = lineStatus.SOOrderNbr,
						SOOrderNbr = lineStatus.SOOrderType,
						SOShipmentNbr = lineStatus.SOShipmentNbr,
						TranDate = lineStatus.TranDate
					};

					POReceiptLine receiptLine = new()
					{
						SOOrderType = orderShipment.OrderType,
						SOOrderNbr = orderShipment.OrderNbr,
						SOShipmentNbr = orderShipment.ShipmentNbr
					};

					if (usedTransfer.TryGetValue(receiptLine, out count))
					{
						usedTransfer.Remove(receiptLine);

						if (count < res.RowCount)
							yield return new PXResult<SOOrderShipment, INTransferInTransitSO, SOOrder>(orderShipment, transfer, order);
					}
					else
						yield return new PXResult<SOOrderShipment, INTransferInTransitSO, SOOrder>(orderShipment, transfer, order);
				}
			}

			foreach (POReceiptLine deletedTran in usedTransfer.Where(_ => _.Value < 0).Select(_ => _.Key))
			{
				yield return (PXResult<SOOrderShipment, INTransferInTransitSO, SOOrder>)
					SelectFrom<SOOrderShipment>.
					InnerJoin<INTransferInTransitSO>.On<INTransferInTransitSO.sOShipmentNbr.IsEqual<SOOrderShipment.shipmentNbr>>.
					InnerJoin<SOOrder>.On<SOOrderShipment.FK.Order>.
					Where<
						SOOrderShipment.invtRefNbr.IsEqual<@P.AsString>.
						And<SOOrderShipment.invtDocType.IsEqual<INDocType.transfer>>.
						And<SOOrderShipment.orderNbr.IsEqual<@P.AsString>>.
						And<SOOrderShipment.orderType.IsEqual<@P.AsString.Fixed.ASCII>>>.
					View.Select(Base, deletedTran.OrigRefNbr, deletedTran.SOOrderNbr, deletedTran.SOOrderType);
			}
		}

		[PXCopyPasteHiddenView]
		public SelectFrom<INRegister>.View dummyOpenTransfers; // used only for CacheAttached

		public SelectFrom<INCostSubItemXRef>.View costsubitemxref;
		#endregion

		#region Actions
		public PXAction<POReceipt> addTransfer;
		[PXLookupButton, PXUIField(DisplayName = Messages.AddTransfer, MapEnableRights = PXCacheRights.Select)]
		public virtual IEnumerable AddTransfer(PXAdapter adapter)
		{
			if (Base.Document.Current != null &&
				Base.Document.Current.Released != true)
			{
				if (Base.filter.Current.ResetFilter == true)
				{
					Base.filter.Cache.Remove(Base.filter.Current);
					Base.filter.Cache.Insert(new POOrderFilter());
				}
				else
					Base.filter.Cache.RaiseRowSelected(Base.filter.Current);

				if (openTransfers.AskExt(true) == WebDialogResult.OK)
					return AddTransfer2(adapter);
			}

			openTransfers.Cache.Clear();
			return adapter.Get();
		}

		public PXAction<POReceipt> addTransfer2;
		[PXLookupButton, PXUIField(DisplayName = Messages.AddTransfer, MapEnableRights = PXCacheRights.Select)]
		public virtual IEnumerable AddTransfer2(PXAdapter adapter)
		{
			if (Base.Document.Current != null &&
				Base.Document.Current.Released != true)
			{
				bool hasError = false;
				foreach (SOOrderShipment it in openTransfers.Cache.Updated)
				{
					if (it.Selected == true)
					{
						using (new PXReadBranchRestrictedScope())
							AddTransferDoc(it);

						it.Selected = false;
					}
				}

				if (hasError)
					throw new PXException(Messages.SomeOrdersMayNotBeAddedTypeOrShippingDestIsDifferent);
			}

			return adapter.Get();
		}
		#endregion

		public virtual void AddTransferDoc(SOOrderShipment link) => AddTransferDoc(link, itemKey: null);
		public virtual void AddTransferDoc(SOOrderShipment link, (int ID, int SubID)? itemKey) => AddTransferDoc(
			shipmentKey: link.With(o => (o.ShipmentType, o.ShipmentNbr)),
			orderKey: link.With(o => (o.OrderType, o.OrderNbr)),
			transferKey: link.With(o => (o.InvtDocType, o.InvtRefNbr)),
			itemKey);
		public virtual bool AddTransferDoc(
			(string Type, string Nbr)? shipmentKey,
			(string Type, string Nbr)? orderKey,
			(string Type, string Nbr)? transferKey,
			(int ID, int SubID)? itemKey
		)
		{
			if (shipmentKey == null && orderKey == null)
				throw new InvalidOperationException();

			bool lineAdded = false;

			using var skipUIUpdateScope = Base.GetSkipUIUpdateScope();

			List<object> parameters = new();
			PXSelectBase<INTran> query = new
				SelectFrom<INTran>.
				InnerJoin<INTransitLine>.On<
					INTransitLine.transferNbr.IsEqual<INTran.refNbr>.
					And<INTransitLine.transferLineNbr.IsEqual<INTran.lineNbr>>>.
				InnerJoin<INTransitLineStatus>.On<
					INTransitLineStatus.transferNbr.IsEqual<INTransitLine.transferNbr>.
					And<INTransitLineStatus.transferLineNbr.IsEqual<INTransitLine.transferLineNbr>>>.
				LeftJoin<INLotSerialStatusInTransit>.On<INLotSerialStatusInTransit.locationID.IsEqual<INTransitLine.costSiteID>>.
				InnerJoin<INLocationStatusInTransit>.On<INLocationStatusInTransit.locationID.IsEqual<INTransitLine.costSiteID>>.
				InnerJoin<InventoryItem>.On<INLocationStatusInTransit.FK.InventoryItem>.
				LeftJoin<POReceiptLine>.On<
					POReceiptLine.FK.OriginalINTran.
					And< // cannot select intran where already exists unreleased receipt poreceiptlines or intrans.
						POReceiptLine.released.IsNotEqual<True>.
						Or<POReceiptLine.iNReleased.IsNotEqual<True>>>>.
				Where<
					POReceiptLine.receiptNbr.IsNull.
					And<INTransitLineStatus.qtyOnHand.IsGreater<Zero>>>.
				OrderBy<
					INTransitLine.transferNbr.Asc,
					INTransitLine.transferLineNbr.Asc>.
				View(Base);

			if (shipmentKey is { } shKey)
			{
				parameters.Add(shKey.Type);
				parameters.Add(shKey.Nbr);
				query.WhereAnd<Where<
					INTran.sOShipmentType.IsEqual<@P.AsString.Fixed.ASCII>.
					And<INTran.sOShipmentNbr.IsEqual<@P.AsString>>
				>>();
			}

			if (orderKey is { } oKey)
			{
				parameters.Add(oKey.Type);
				parameters.Add(oKey.Nbr);
				query.WhereAnd<Where<
					INTran.sOOrderType.IsEqual<@P.AsString.Fixed.ASCII>.
					And<INTran.sOOrderNbr.IsEqual<@P.AsString>>
				>>();
			}

			if (transferKey is { } trKey)
			{
				parameters.Add(trKey.Type);
				parameters.Add(trKey.Nbr);
				query.WhereAnd<Where<
					INTran.docType.IsEqual<@P.AsString.Fixed.ASCII>.
					And<INTran.refNbr.IsEqual<@P.AsString>>
				>>();
			}

			if (itemKey is { } itKey)
			{
				parameters.Add(itKey.ID);
				parameters.Add(itKey.SubID);
				query.WhereAnd<Where<
					INTran.inventoryID.IsEqual<@P.AsInt>.
					And<INTran.subItemID.IsEqual<@P.AsInt>>
				>>();
			}

			var tranToTransits = query
				.Select(parameters.ToArray())
				.Cast<PXResult<INTran, INTransitLine, INTransitLineStatus, INLotSerialStatusInTransit, INLocationStatusInTransit, InventoryItem>>()
				.ToLookup(
					t => t.GetItem<INTran>(),
					t => new PXResult<INTransitLine, INLotSerialStatusInTransit, INLocationStatusInTransit, InventoryItem, INTransitLineStatus>(t, t, t, t, t),
					Base.Caches<INTran>().GetComparer());

			foreach (var tranToTransit in tranToTransits.Where(r => r.Any()))
			{
				StoreTranForOptimization(tranToTransit.Key);
				StoreStatusForOptimization(tranToTransit.First());

				lineAdded |= AddTransferLine(tranToTransit.Key, tranToTransit) is not null;
			}
			return lineAdded;

			/// <see cref="POReceiptLineSplittingExtension.EventHandler(AbstractEvents.IFieldSelecting{POReceiptLine, POReceiptLine.openOrderQty})"/>
			void StoreStatusForOptimization(INTransitLineStatus status)
			{
				SelectFrom<INTransitLineStatus>.
				Where<
					INTransitLineStatus.transferNbr.IsEqual<POReceiptLine.origRefNbr.FromCurrent>.
					And<INTransitLineStatus.transferLineNbr.IsEqual<POReceiptLine.origLineNbr.FromCurrent>>>.
				View.StoreResult(Base, status);
			}

			/// <see cref="POReceiptLineSplittingExtension.EventHandler(AbstractEvents.IFieldSelecting{POReceiptLine, POReceiptLine.origOrderQty})"/>
			void StoreTranForOptimization(INTran tran)
			{
				SelectFrom<INTran>.
				Where<
					INTran.tranType.IsEqual<INTranType.transfer>.
					And<INTran.refNbr.IsEqual<POReceiptLine.origRefNbr.FromCurrent>>.
					And<INTran.lineNbr.IsEqual<POReceiptLine.origLineNbr.FromCurrent>>.
					And<INTran.docType.IsEqual<POReceiptLine.origDocType.FromCurrent>>>.
				View.StoreResult(Base, tran);
			}
		}

		public virtual POReceiptLine AddTransferLine(INTran inTran)
		{
			IEnumerable<PXResult<INTransitLine, INLotSerialStatusInTransit, INLocationStatusInTransit, InventoryItem>> transitLines =
				SelectFrom<INTransitLine>.
				LeftJoin<INLotSerialStatusInTransit>.On<INLotSerialStatusInTransit.locationID.IsEqual<INTransitLine.costSiteID>>.
				InnerJoin<INLocationStatusInTransit>.On<INLocationStatusInTransit.locationID.IsEqual<INTransitLine.costSiteID>>.
				InnerJoin<InventoryItem>.On<InventoryItem.inventoryID.IsEqual<INLocationStatusInTransit.inventoryID>>.
				Where<
					INTransitLine.transferNbr.IsEqual<@P.AsString>.
					And<INTransitLine.transferLineNbr.IsEqual<@P.AsInt>>>.
				OrderBy<
					INTransitLine.transferNbr.Asc,
					INTransitLine.transferLineNbr.Asc>.
				View.Select(Base, inTran.RefNbr, inTran.LineNbr)
				.Cast<PXResult<INTransitLine, INLotSerialStatusInTransit, INLocationStatusInTransit, InventoryItem>>();

			return AddTransferLine(inTran, transitLines);
		}

		protected virtual POReceiptLine AddTransferLine(INTran inTran, IEnumerable<PXResult<INTransitLine, INLotSerialStatusInTransit, INLocationStatusInTransit, InventoryItem>> transitLines)
		{
			POReceipt receipt = Base.Document.Current;

			if (receipt == null || receipt.ReceiptType != POReceiptType.TransferReceipt)
				return null;

			if (SelectFrom<POReceiptLine>.
				Where<
					POReceiptLine.receiptType.IsEqual<@P.AsString.Fixed.ASCII>.
					And<POReceiptLine.receiptNbr.IsEqual<@P.AsString>>.
					And<POReceiptLine.origDocType.IsEqual<@P.AsString.Fixed.ASCII>>.
					And<POReceiptLine.origRefNbr.IsEqual<@P.AsString>>.
					And<POReceiptLine.origLineNbr.IsEqual<@P.AsInt>>>.
				View.Select(Base, receipt.ReceiptType, receipt.ReceiptNbr, inTran.DocType, inTran.RefNbr, inTran.LineNbr)
				.AsEnumerable().Any())
			{
				return null;
			}

			POReceiptLine newLine = null;
			decimal newLineBaseQty = 0m;
			decimal newLineCost = 0m;

			int? prevLineNbr = null;
			INLocationStatusInTransit prevStat = null;

			foreach (PXResult<INTransitLine, INLotSerialStatusInTransit, INLocationStatusInTransit, InventoryItem> res in transitLines)
			{
				var (transitLine, lotStat, stat, item) = res;

				if (stat.QtyOnHand == 0m || lotStat?.QtyOnHand == 0m)
					continue;

				if (prevLineNbr != transitLine.TransferLineNbr)
				{
					UpdateTranCostQty(newLine, newLineBaseQty, newLineCost);

					newLineBaseQty = 0m;

					newLine = PXCache<POReceiptLine>.CreateCopy(Base.transactions.Insert(new POReceiptLine()));
					Copy(newLine, inTran);

					newLine.InvtMult = 1;
					newLine.OrigPlanType = transitLine.IsFixedInTransit == true ? INPlanConstants.Plan44 : INPlanConstants.Plan42;
					newLine.OrigIsFixedInTransit = transitLine.IsFixedInTransit;
					newLine.OrigIsLotSerial = transitLine.IsLotSerial;
					newLine.OrigToLocationID = transitLine.ToLocationID;
					newLine.OrigNoteID = transitLine.NoteID;

					Base.splits.Current = null;

					newLine.ManualPrice = true;
					newLine = Base.transactions.Update(newLine);

					if (Base.splits.Current != null)
						Base.splits.Delete(Base.splits.Current);

					prevLineNbr = transitLine.TransferLineNbr;
				}

				if (Base.Caches<INLocationStatusInTransit>().ObjectsEqual(prevStat, stat) == false)
				{
					newLineBaseQty += stat.QtyOnHand.Value;
					prevStat = stat;
				}

				decimal newSplitQty;
				POReceiptLineSplit newSplit;
				if (lotStat.QtyOnHand == null)
				{
					newSplit = new()
					{
						InventoryID = stat.InventoryID,
						IsStockItem = true,
						SubItemID = stat.SubItemID,
						LotSerialNbr = null
					};

					newSplitQty = stat.QtyOnHand.Value;
				}
				else
				{
					newSplit = new()
					{
						InventoryID = lotStat.InventoryID,
						IsStockItem = true,
						SubItemID = lotStat.SubItemID,
						LotSerialNbr = lotStat.LotSerialNbr
					};

					newSplitQty = lotStat.QtyOnHand.Value;
				}

				int? costSubItemID = GetCostSubItemID(newSplit, item);
				newSplit.ReceiptType = newLine.ReceiptType;
				newSplit.ReceiptNbr = newLine.ReceiptNbr;
				newSplit.LineNbr = newLine.LineNbr;

				newSplit = PXCache<POReceiptLineSplit>.CreateCopy(Base.splits.Insert(newSplit));
				newSplit.InvtMult = 1;
				newSplit.SiteID = transitLine.ToSiteID;

				newSplit.MaxTransferBaseQty = newSplitQty;
				newSplit.BaseQty = newSplitQty;
				newSplit.Qty = newSplitQty;

				newLineCost += newSplit.BaseQty.Value * GetTransitSplitUnitCost(newLine, newSplit, item, costSubItemID, inTran.RefNbr);

				newSplit = Base.splits.Update(newSplit);
			}

			UpdateTranCostQty(newLine, newLineBaseQty, newLineCost);

			if (newLine != null)
				TryLinkTransferShipment(newLine);

			return newLine;
		}

		public virtual void Copy(POReceiptLine aDest, INTran aSrc)
		{
			aDest.POType = null;
			aDest.PONbr = null;
			aDest.POLineNbr = null;

			aDest.IsStockItem = aSrc.IsStockItem;
			aDest.InventoryID = aSrc.InventoryID;
			aDest.SubItemID = aSrc.SubItemID;

			aDest.SiteID = aSrc.ToSiteID;
			aDest.LocationID = aSrc.ToLocationID;

			aDest.LineType = POLineType.GoodsForInventory;

			aDest.UOM = aSrc.UOM;
			aDest.Qty = 0;
			aDest.BaseQty = 0;

			aDest.OrigDocType = aSrc.DocType;
			aDest.OrigTranType = aSrc.TranType;
			aDest.OrigRefNbr = aSrc.RefNbr;
			aDest.OrigLineNbr = aSrc.LineNbr;

			aDest.SOOrderType = aSrc.SOOrderType;
			aDest.SOOrderNbr = aSrc.SOOrderNbr;
			aDest.SOOrderLineNbr = aSrc.SOOrderLineNbr;

			aDest.SOShipmentType = aSrc.SOShipmentType;
			aDest.SOShipmentNbr = aSrc.SOShipmentNbr;

			aDest.ExpenseAcctID = null;
			aDest.ExpenseSubID = null;
			aDest.ReasonCode = null;

			aDest.TranDesc = aSrc.TranDesc;
			aDest.CuryUnitCost = 0m;

			//aDest.UnitVolume = aSrc.UnitVolume;
			//aDest.UnitWeight = aSrc.UnitWeight;
			//aDest.VendorID = aSrc.VendorID;
			//aDest.AlternateID = aSrc.AlternateID;
			//aDest.CuryUnitCost = aSrc.CuryUnitCost;

			aDest.AllowComplete = true;
			aDest.AllowOpen = true;
			aDest.CostCodeID = aSrc.CostCodeID;
			aDest.AllowEditUnitCost = false;

			if (aDest.LineType != POLineType.GoodsForInventory) // for stock items the project and task is taken from the Location via PODefaultProjectAttribute.
			{
				aDest.ProjectID = aSrc.ProjectID;
				aDest.TaskID = aSrc.TaskID;
			}

			aDest.IsSpecialOrder = aSrc.IsSpecialOrder;

			if (aSrc.DocType == INDocType.Transfer)
			{
				aDest.CostCenterID = aSrc.ToCostCenterID;
			}
		}

		public virtual POReceiptToShipmentLink TryLinkTransferShipment(POReceiptLine receiptLine) => TryLinkTransferShipment(
			shipmentKey: receiptLine.With(o => (o.SOShipmentType, o.SOShipmentNbr)),
			orderKey: receiptLine.With(o => (o.SOOrderType, o.SOOrderNbr)));
		public virtual POReceiptToShipmentLink TryLinkTransferShipment(SOOrderShipment soLink) => TryLinkTransferShipment(
			shipmentKey: soLink.With(o => (o.ShipmentType, o.ShipmentNbr)),
			orderKey: soLink.With(o => (o.OrderType, o.OrderNbr)));
		public virtual POReceiptToShipmentLink TryLinkTransferShipment(
			(string Type, string Nbr) shipmentKey,
			(string Type, string Nbr) orderKey)
		{
			if (Base.Document.Current == null ||
				Base.Document.Current.Released == true ||
				Base.RelatedShipments.Select().RowCast<POReceiptToShipmentLink>().Any(l =>
					(l.SOShipmentType, l.SOShipmentNbr) == shipmentKey &&
					(l.SOOrderType, l.SOOrderNbr) == orderKey))
				return null;

			return Base.RelatedShipments.Insert(new()
			{
				SOShipmentType = shipmentKey.Type,
				SOShipmentNbr = shipmentKey.Nbr,
				SOOrderType = orderKey.Type,
				SOOrderNbr = orderKey.Nbr,
			});
		}


		protected virtual void UpdateTranCostQty(POReceiptLine newLine, decimal newLineBaseQty, decimal newLineCost)
		{
			if (newLine != null)
			{
				newLine.BaseQty = newLineBaseQty;
				newLine.MaxTransferBaseQty = newLineBaseQty;
				newLine.Qty = INUnitAttribute.ConvertFromBase(Base.transactions.Cache, newLine.InventoryID, newLine.UOM, newLine.BaseQty.Value, INPrecision.QUANTITY);
				newLine.CuryUnitCost = PXDBPriceCostAttribute.Round(newLineCost / newLine.Qty.Value);

				string baseCuryID = new PXSetup<Company>(Base).Current.BaseCuryID;

				Base.transactions.Update(newLine);
			}
		}

		protected virtual decimal GetTransitSplitUnitCost(POReceiptLine line, POReceiptLineSplit split, InventoryItem item, int? costSubItemId, string transferNbr)
		{
			if (split.BaseQty == 0m || split.BaseQty == null)
				return 0m;

			PXView cmd = GetCostStatusCommand(line, split, item, transferNbr, costSubItemId, out var parameters);
			INCostStatus layer = (INCostStatus)cmd.SelectSingle(parameters);

			return layer.TotalCost.Value / layer.QtyOnHand.Value;
		}

		protected virtual PXView GetCostStatusCommand(POReceiptLine line, POReceiptLineSplit split, InventoryItem item, string transferNbr, int? costSubItemId, out object[] parameters)
		{
			int? costSiteID = GetCostStatusCommandCostSiteID(line);

			BqlCommand cmd;
			switch (item.ValMethod)
			{
				case INValMethod.Average:
				case INValMethod.Standard:
				case INValMethod.FIFO:

					cmd = new
						SelectFrom<INCostStatus>.
						Where<
							INCostStatus.inventoryID.IsEqual<@P.AsInt>.
							And<INCostStatus.costSiteID.IsEqual<@P.AsInt>>.
							And<INCostStatus.costSubItemID.IsEqual<@P.AsInt>>.
							And<INCostStatus.layerType.IsEqual<INLayerType.normal>>.
							And<INCostStatus.receiptNbr.IsEqual<@P.AsString>>>.
						OrderBy<
							INCostStatus.receiptDate.Asc,
							INCostStatus.receiptNbr.Asc>();
					parameters = new object[] { split.InventoryID, costSiteID, costSubItemId, transferNbr };
					break;

				case INValMethod.Specific:
					cmd = new
						SelectFrom<INCostStatus>.
						Where<
							INCostStatus.inventoryID.IsEqual<@P.AsInt>.
							And<INCostStatus.costSiteID.IsEqual<@P.AsInt>>.
							And<INCostStatus.costSubItemID.IsEqual<@P.AsInt>>.
							And<INCostStatus.lotSerialNbr.IsEqual<@P.AsString>>.
							And<INCostStatus.layerType.IsEqual<INLayerType.normal>>.
							And<INCostStatus.receiptNbr.IsEqual<@P.AsString>>>();
					parameters = new object[] { split.InventoryID, costSiteID, costSubItemId, split.LotSerialNbr, transferNbr };
					break;

				default:
					throw new PXException();
			}

			return new PXView(Base, false, cmd);
		}

		protected virtual int? GetCostStatusCommandCostSiteID(POReceiptLine line) => INTransitSiteID;

		protected Int32? INTransitSiteID => Base.insetup.Current.TransitSiteID ?? throw new PXSetupNotEnteredException<INSetup>();


		protected virtual int? GetCostSubItemID(POReceiptLineSplit split, InventoryItem item)
		{
			INCostSubItemXRef xref = new()
			{
				SubItemID = split.SubItemID,
				CostSubItemID = split.SubItemID
			};

			string subItemCD = (string)GetValueExt<INCostSubItemXRef.costSubItemID>(costsubitemxref.Cache, xref);

			xref.CostSubItemID = null;

			string costSubItemCD = PXAccess.FeatureInstalled<FeaturesSet.subItem>()
				? _subItemInfo.Value.MakeCostSubItemCD(subItemCD)
				: subItemCD;

			costsubitemxref.Cache.SetValueExt<INCostSubItemXRef.costSubItemID>(xref, costSubItemCD);
			xref = costsubitemxref.Update(xref);

			if (costsubitemxref.Cache.GetStatus(xref) == PXEntryStatus.Updated)
				costsubitemxref.Cache.SetStatus(xref, PXEntryStatus.Notchanged);

			return xref.CostSubItemID;

			static object GetValueExt<TField>(PXCache cache, object data)
				where TField : class, IBqlField
			{
				object val = cache.GetValueExt<TField>(data);
				return val is PXFieldState state ? state.Value : val;
			}
		}

		private Lazy<SubItemInfo> _subItemInfo;
		private class SubItemInfo
		{
			public ImmutableList<Segment> Segments { get; }
			public ImmutableDictionary<short?, string> SegmentValues { get; }

			public SubItemInfo(PXGraph graph)
			{
				var segmentValues =
					SelectFrom<SegmentValue>.
					InnerJoin<Segment>.On<
						Segment.dimensionID.IsEqual<SegmentValue.dimensionID>.
						And<Segment.segmentID.IsEqual<SegmentValue.segmentID>>>.
					Where<
						SegmentValue.dimensionID.IsEqual<SubItemAttribute.dimensionName>.
						And<Segment.isCosted.IsEqual<False>>.
						And<SegmentValue.isConsolidatedValue.IsEqual<True>>>.
					View.Select(graph).RowCast<SegmentValue>().ToArray();

				if (segmentValues.GroupBy(s => s.SegmentID).FirstOrDefault(g => g.Count() > 1) is { } problemGroup)
					throw new PXException(IN.Messages.MultipleAggregateChecksEncountred, problemGroup.Key, problemGroup.Skip(1).First().DimensionID);

				SegmentValues = segmentValues.ToImmutableDictionary(v => v.SegmentID, v => v.Value);
				Segments =
					SelectFrom<Segment>.
					Where<Segment.dimensionID.IsEqual<SubItemAttribute.dimensionName>>.
					View.Select(graph).RowCast<Segment>().ToImmutableList();
			}

			public string MakeCostSubItemCD(string subItemCD)
			{
				StringBuilder sb = new();

				int offset = 0;

				foreach (Segment seg in Segments)
				{
					string segval = subItemCD.Substring(offset, seg.Length.Value);

					if (seg.IsCosted == true || segval.TrimEnd() == string.Empty)
					{
						sb.Append(segval);
					}
					else
					{
						if (SegmentValues.TryGetValue(seg.SegmentID, out segval))
							sb.Append(segval.PadRight(seg.Length ?? 0));
						else
							throw new PXException(IN.Messages.SubItemSeg_Missing_ConsolidatedVal);
					}

					offset += seg.Length.Value;
				}

				return sb.ToString();
			}
		}

		public class SOOrderShipmentComparer : IEqualityComparer<POReceiptLine>
		{
			public bool Equals(POReceiptLine x, POReceiptLine y) => x.SOOrderType == y.SOOrderType && x.SOOrderNbr == y.SOOrderNbr && x.SOShipmentNbr == y.SOShipmentNbr;

			public int GetHashCode(POReceiptLine obj)
			{
				unchecked
				{
					return obj.SOShipmentNbr.GetHashCode() + 37 * obj.SOOrderType.GetHashCode() + 109 * obj.SOOrderNbr.GetHashCode();
				}
			}
		}

		/// Overrides <seealso cref="PXGraph.ExecuteUpdate(string, IDictionary, IDictionary, object[])"/>
		[PXOverride]
		public int ExecuteUpdate(string viewName, IDictionary keys, IDictionary values, object[] parameters,
			Func<string, IDictionary, IDictionary, object[], int> base_ExecuteUpdate)
		{
			if (viewName == nameof(openTransfers))
				using (new PXReadBranchRestrictedScope())
					return base_ExecuteUpdate(viewName, keys, values, parameters);

			return base_ExecuteUpdate(viewName, keys, values, parameters);
		}
	}
}
