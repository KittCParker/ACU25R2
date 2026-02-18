using System;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.BQLConstants;
using PX.Objects.Common;
using PX.Objects.CM.Extensions;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.IN;
using PX.Objects.SO;
using SOLineSplit3 = PX.Objects.PO.POOrderEntry.SOLineSplit3;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	/// <summary>
	/// An extension of the <see cref="POReceiptEntry"/> graph.
	/// It contains base functionality for synchronization of sales orders and purchase orders.
	/// Its main purpose is to synchronize demand and supply plans between sales orders and purchase orders
	/// when purchase receipts are processed.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SO2POSync : SO.GraphExtensions.SO2PO.SO2POSyncFromPOReceiptExtension<POReceiptEntry>, IDisposable
	{
		//public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.sOToPOLink>();

		private PXCache<SOAddress> _soAddressCache;
		public PXCache<SOAddress> SOAddressCache => _soAddressCache ??= Base.Caches<SOAddress>();

		private PXCache<SOOrderShipment> _soOrderShipmentCache;
		public PXCache<SOOrderShipment> SOOrderShipmentCache => _soOrderShipmentCache ??= Base.Caches<SOOrderShipment>();

		public override void Initialize()
		{
			base.Initialize();
			Base.EnsureCachePersistence<SOAddress>();
			Base.EnsureCachePersistence<SOOrderShipment>(makeLast: true); // the order of SOAddress and SOOrderShipment caches is crucial, since the second one depends on the first one
			Base.EnsureCachePersistence<SOOrderSite>(); // SOLine might be completed as a result of Drop-ship Receipt Release and it will affect counters on SOOrderSite
		}

		#region DAC Overrides
		#region SOLineSplit
		[PXRemoveBaseAttribute(typeof(PXDBDefaultAttribute))]
		[PXMergeAttributes, PXDefault]
		protected virtual void _(Events.CacheAttached<SOLineSplit.orderNbr> e) { }

		[PXRemoveBaseAttribute(typeof(PXDBDefaultAttribute))]
		[PXMergeAttributes, PXDefault]
		protected virtual void _(Events.CacheAttached<SOLineSplit.orderDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Replace), PXDBInt]
		protected virtual void _(Events.CacheAttached<SOLineSplit.siteID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Replace), PXDBInt]
		protected virtual void _(Events.CacheAttached<SOLineSplit.locationID> e) { }
		#endregion
		#region SOOrderShipment
		[PXRemoveBaseAttribute(typeof(PXDBDefaultAttribute))]
		[PXMergeAttributes, PXDBDefault(typeof(SOAddress.addressID))] // we don't have a reliable SOShipment in this PO context, so we use SOAddress instead
		protected virtual void _(Events.CacheAttached<SOOrderShipment.shipAddressID> e) { }
		#endregion
		#endregion

		#region ReleasingContext
		protected List<INItemPlan> POSupply { get; private set; }
		protected HashSet<PXResult<INItemPlan, INPlanType>> PODemand { get; private set; }

		public virtual SO2POSync InitReleasingContext()
		{
			POSupply = new();
			PODemand = new();

			return this;
		}

		protected virtual void DisposeReleasingContext()
		{
			POSupply = null;
			PODemand = null;
		}

		void IDisposable.Dispose() => DisposeReleasingContext();
		#endregion

		#region Event Handlers
		protected virtual void _(Events.FieldVerifying<POReceiptLine, POReceiptLine.siteID> e)
		{
			if (e.NewValue is int newSiteId && e.Row.LineType != null)
			{
				if (POLineType.IsDropShip(e.Row.LineType))
				{
					var newSite = INSite.PK.Find(Base, newSiteId);
					if (newSite != null && newSite.DropShipLocationID == null)
					{
						throw new PXSetPropertyException(e.Row, Messages.SiteWithoutDropShipLocation)
						{
							ErrorValue = newSite.SiteCD
						};
					}
				}
				else if (e.Row.LineType.IsIn(POLineType.GoodsForSalesOrder, POLineType.NonStockForSalesOrder) && !string.IsNullOrEmpty(e.Row.PONbr))
				{
					SOLineSplit linkedBlanketSplit =
						SelectFrom<SOLineSplit>.
						Where<
							SOLineSplit.pOType.IsEqual<@P.AsString.ASCII>.
							And<SOLineSplit.pONbr.IsEqual<@P.AsString>>.
							And<SOLineSplit.pOLineNbr.IsEqual<@P.AsInt>>.
							And<SOLineSplit.behavior.IsEqual<SOBehavior.bL>>.
							And<SOLineSplit.siteID.IsNotEqual<@P.AsInt>>>.
						View.ReadOnly.Select(Base, e.Row.POType, e.Row.PONbr, e.Row.POLineNbr, newSiteId);

					if (linkedBlanketSplit != null)
					{
						var newSite = INSite.PK.Find(Base, newSiteId);
						throw new PXSetPropertyException(e.Row, SO.Messages.WarehouseFixedBecauseLinkedToBlanket, linkedBlanketSplit.OrderNbr)
						{
							ErrorValue = newSite?.SiteCD ?? e.NewValue
						};
					}
				}
			}
		}
		#endregion

		public virtual void ProcessDemandsOnRelease(POReceiptLine line, POLine poLine, POAddress poAddress)
		{
			CollectDemandOrdersMarkedForPO(line, poLine);
			UpdateDemandOrdersMarkedForDropship(line, poLine, poAddress);
			CollectDemandForTransferOrders(line);
		}

		protected virtual void CollectDemandOrdersMarkedForPO(POReceiptLine line, POLine poLine)
		{
			if (poLine == null || poLine.LineType.IsNotIn(
				POLineType.GoodsForSalesOrder,
				POLineType.NonStockForSalesOrder,
				POLineType.GoodsForManufacturing,
				POLineType.NonStockForManufacturing,
				POLineType.GoodsForServiceOrder,
				POLineType.NonStockForServiceOrder))
			{
				return;
			}

			decimal? restSupplyQty = line.BaseReceiptQty;

			foreach (PXResult<INItemPlan, INPlanType> demandRes in
				SelectFrom<INItemPlan>.
				InnerJoin<INPlanType>.On<INItemPlan.FK.PlanType>.
				LeftJoin<SOLineSplit>.On<SOLineSplit.planID.IsEqual<INItemPlan.planID>>.
				Where<
					INItemPlan.planQty.IsGreater<decimal0>.
					And<INPlanType.isDemand.IsEqual<True>>.
					And<INPlanType.isFixed.IsEqual<True>>.
					And<
						INItemPlan.supplyPlanID.IsEqual<POLine.planID.FromCurrent>.
						And<SOLineSplit.pONbr.IsNull>.
						Or<SOLineSplit.FK.POLine.SameAsCurrent.
						And<SOLineSplit.pOCreate.IsEqual<True>>>>>.
				//OrderBy<Desc<TestIf<SOLineSplit.behavior.IsEqual<SOBehavior.bL>>>>. // Why not to use SQL sorting instead of linq?
				View.SelectMultiBound(Base, new[] { poLine }).AsEnumerable()
				.OrderBy(res => PXResult.Unwrap<SOLineSplit>(res).Behavior == SOBehavior.BL))
			// TODO: BlanketSO: revise the sorting - Child Orders should go before parent Blankets
			{
				SOLineSplit soLineSplit = demandRes.GetItem<SOLineSplit>();
				//SOLineSplit may have changed in the cache and needs to be re-read
				soLineSplit = SOSplitCache.Locate(soLineSplit) ?? soLineSplit;
				INItemPlan demand = demandRes;

				if (!(demand.SupplyPlanID == poLine.PlanID && string.IsNullOrEmpty(soLineSplit.PONbr)) && soLineSplit.Completed == true)
				{
					continue;
				}

				bool lineIsFromServiceModule = poLine.LineType.IsIn(POLineType.GoodsForServiceOrder, POLineType.NonStockForServiceOrder);
				INItemPlan supply = new()
				{
					InventoryID = line.InventoryID,
					SiteID = line.SiteID,
					SubItemID = line.SubItemID,
					DemandPlanID = demand.PlanID,
					PlanDate = demand.PlanDate,
					PlanType = lineIsFromServiceModule
						? INPlanConstants.PlanF5
						: INPlanConstants.Plan64,
					RefNoteID = demand.RefNoteID,
					RefEntityType = demand.RefEntityType,
					Hold = false,
					CostCenterID = line.CostCenterID,
					BAccountID = !lineIsFromServiceModule ? demand.BAccountID : null,
					LocationID = lineIsFromServiceModule ? line.LocationID : null,
					FixedSource = line.SiteID != demand.SiteID
						? INReplenishmentSource.Transfer
						: INReplenishmentSource.None,
					SourceSiteID = line.SiteID,
					ProjectID = line.ProjectID,
					TaskID = line.TaskID,
				};

				if (restSupplyQty >= demand.PlanQty)
				{
					supply.PlanQty = demand.PlanQty;

					POSupply.Add(supply);
					restSupplyQty -= demand.PlanQty;
					PODemand.Add(demandRes);
				}
				else if (restSupplyQty > 0m)
				{
					supply.PlanQty = restSupplyQty;

					POSupply.Add(supply);
					restSupplyQty = 0m;
				}

				if ((line.IsCorrection != true || demand.PlanType != INPlanConstants.Plan66) && poLine.Completed == true)
				{
					PODemand.Add(demandRes);
				}
			}
		}

		protected virtual void UpdateDemandOrdersMarkedForDropship(POReceiptLine line, POLine poLine, POAddress poAddress)
		{
			if (poLine == null || poLine.LineType.IsNotIn(POLineType.GoodsForDropShip, POLineType.NonStockForDropShip))
				return;

			var demand = GetRelatedDemand(line);
			if (!demand.Any())
				return;

			if (line.IsCorrection == true)
				RevertDemandOrdersOrigReceipt(line, poLine, demand);

			CurrencyInfo currencyInfo = Base.MultiCurrencyExt.GetDefaultCurrencyInfo();

			decimal? baseReceivedQtyUndistributed = null;
			decimal? receivedQtyUndistributed = null;

			for (int i = 0; i < demand.Length; i++)
			{
				SOLine4 soline = demand[i];
				SOOrder order = PXParentAttribute.SelectParent<SOOrder>(SOLineCache, soline);
				if (order == null)
					throw new Common.Exceptions.RowNotFoundException(SOOrderCache, soline.OrderType, soline.OrderNbr);

				if (soline.Completed == true && line.IsCorrection != true)
				{
					var item = InventoryItem.PK.Find(Base, soline.InventoryID);

					EPEmployee employee =
						PXSelectReadonly<EPEmployee,
						Where<EPEmployee.defContactID, Equal<Required<SOOrder.ownerID>>>>
						.SelectWindowed(Base, 0, 1, order.OwnerID);
					if (employee == null)
						throw new PXException(Messages.SalesOrderLineHasAlreadyBeenCompleted, soline.OrderType, soline.OrderNbr, item.InventoryCD);

					throw new PXException(Messages.SalesOrderLineHasAlreadyBeenCompletedContactForDetails,
						soline.OrderType, soline.OrderNbr, item.InventoryCD, employee.AcctName);
				}

				PopulateDropshipFields(order);

				SOLineSplit sosplit = PXCache<SOLineSplit>.CreateCopy(demand[i]);
				SOLine4 solineCopy = PXCache<SOLine4>.CreateCopy(soline);

				bool samePOReceiptUOM = line.UOM == solineCopy.UOM;

				//distributing received qty. in situation when multiple SOLineSplits linked with one POLine
				if (baseReceivedQtyUndistributed == null)
				{
					baseReceivedQtyUndistributed = line.BaseReceiptQty;
					receivedQtyUndistributed = samePOReceiptUOM
						? line.ReceiptQty
						: INUnitAttribute.ConvertFromBase<SOLine4.inventoryID, SOLine4.uOM>(SOLineCache, solineCopy, baseReceivedQtyUndistributed ?? 0m, INPrecision.QUANTITY);
				}

				decimal? baseSplitReceivedQty = null, splitReceivedQty = null;
				if (i == demand.Length - 1 || baseReceivedQtyUndistributed < sosplit.BaseOpenQty)
				{
					baseSplitReceivedQty = baseReceivedQtyUndistributed;
					splitReceivedQty = receivedQtyUndistributed;

					baseReceivedQtyUndistributed = 0m;
					receivedQtyUndistributed = 0m;
				}
				else if (baseReceivedQtyUndistributed >= sosplit.BaseOpenQty)
				{
					baseSplitReceivedQty = sosplit.BaseOpenQty;
					splitReceivedQty = sosplit.OpenQty;

					baseReceivedQtyUndistributed -= baseSplitReceivedQty;
					receivedQtyUndistributed -= INUnitAttribute.ConvertFromBase<SOLine4.inventoryID, SOLine4.uOM>(SOLineCache, solineCopy, baseSplitReceivedQty ?? 0m, INPrecision.QUANTITY);
				}

				solineCopy.BaseShippedQty += solineCopy.LineSign * baseSplitReceivedQty;
				if (samePOReceiptUOM)
					solineCopy.ShippedQty += solineCopy.LineSign * splitReceivedQty;
				else
					PXDBQuantityAttribute.CalcBaseQty<SOLine4.baseShippedQty>(SOLineCache, solineCopy);

				if (poLine.Completed == true)
				{
					//Updating UnbilledQty on original SOLine with unreceived/overreceived quantity
					bool samePOOrderUOM = solineCopy.UOM == poLine.UOM;
					decimal? baseOrderedToReceivedQtyDifference = ((sosplit.BaseQty ?? 0m) - (sosplit.BaseShippedQty ?? 0m)) - (baseSplitReceivedQty ?? 0m);
					decimal? orderedToReceivedQtyDifference = ((sosplit.Qty ?? 0m) - (sosplit.ShippedQty ?? 0m)) - (splitReceivedQty ?? 0m);
					solineCopy.BaseUnbilledQty -= solineCopy.LineSign * baseOrderedToReceivedQtyDifference;
					if (samePOOrderUOM)
						solineCopy.UnbilledQty -= solineCopy.LineSign * orderedToReceivedQtyDifference;
					else
						PXDBQuantityAttribute.CalcTranQty<SOLine4.unbilledQty>(SOLineCache, solineCopy);

					bool closeLine = (solineCopy.OpenLine == true)
						 && PXParentAttribute.SelectSiblings(SOSplitCache, sosplit, typeof(SOLine))
						.Cast<SOLineSplit>()
						.Where(s => s.SplitLineNbr != sosplit.SplitLineNbr)
						.All(s => s.Completed == true);

					if (closeLine)
					{
						solineCopy.OpenQty = 0m;
						solineCopy.CuryOpenAmt = 0m;
						solineCopy.Completed = true;
						solineCopy.OpenLine = false;
					}
					SOLineCache.Update(solineCopy);

					sosplit.BaseShippedQty += baseSplitReceivedQty;
					if (samePOReceiptUOM)
						sosplit.ShippedQty += splitReceivedQty;
					else
						PXDBQuantityAttribute.CalcTranQty<SOLineSplit.shippedQty>(SOSplitCache, sosplit);

					long? sosplitPlanID = sosplit.PlanID;

					sosplit.Completed = true;
					sosplit.POReceiptType = line.ReceiptType;
					sosplit.POReceiptNbr = line.ReceiptNbr;
					sosplit.POCompleted = true;
					sosplit.PlanID = null;

					SOSplitCache.Update(sosplit);

					if (order != null)
					{
						if (closeLine)
						{
							order.OpenLineCntr--;
						}

						if (order.Approved != true)
						{
							var ownerName = SOOrderCache.GetValueExt<SOOrder.ownerID>(order);

							throw new PXException(Messages.SalesOrderRelatedToDropShipReceiptIsNotApproved,
								order.OrderType, order.OrderNbr, ownerName);
						}

						var oshipment = CreateUpdateOrderShipment(order, solineCopy, line, poAddress, currencyInfo, baseSplitReceivedQty, splitReceivedQty);

						if (order.OpenShipmentCntr == 0 && order.OpenLineCntr == 0)
						{
							order.MarkCompleted();
						}
					}

					var sosplitPlan = INItemPlan.PK.Find(Base, sosplitPlanID, PKFindOptions.IncludeDirty);
					if (sosplitPlan != null)
						PlanCache.Delete(sosplitPlan);

					/// For legacy drop-ships, <see cref="POOrder.IsLegacyDropShip"/>
					foreach (INItemPlan soplan in
						PXSelectJoin<INItemPlan,
						InnerJoin<INPlanType, On<INItemPlan.FK.PlanType>>,
						Where<
							INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>,
							And<INPlanType.isDemand, Equal<boolTrue>,
							And<INPlanType.isFixed, Equal<boolTrue>>>>>
						.Select(Base, poLine.PlanID))
					{
						PlanCache.Delete(soplan);
					}
				}
				else
				{
					SOLineCache.Update(solineCopy);

					sosplit.BaseShippedQty += baseSplitReceivedQty;
					if (samePOReceiptUOM)
						sosplit.ShippedQty += splitReceivedQty;
					else
						PXDBQuantityAttribute.CalcTranQty<SOLineSplit.shippedQty>(SOSplitCache, sosplit);

					sosplit.POReceiptType = line.ReceiptType;
					sosplit.POReceiptNbr = line.ReceiptNbr;

					SOSplitCache.Update(sosplit);

					//Even if the poline is partially complete, the receipt will still be available for Invoicing - thus ShipmentCntr should be increased.
					if (order != null)
					{
						var oshipment = CreateUpdateOrderShipment(order, solineCopy, line, poAddress, currencyInfo, baseSplitReceivedQty, splitReceivedQty);
					}
				}
			}
		}

		protected virtual void RevertDemandOrdersOrigReceipt(POReceiptLine line, POLine poLine, PXResult<SOLineSplit, SOLine4>[] demand)
		{
		}

		protected virtual SOOrderShipment CreateUpdateOrderShipment(
			SOOrder order, SOLine4 soLine,
			POReceiptLine receiptLine, POAddress poAddress,
			CurrencyInfo currencyInfo, decimal? baseSplitReceivedQty, decimal? splitReceivedQty)
		{
			decimal? actualDiscUnitPrice = GetActualDiscUnitPrice(soLine);
			decimal? lineAmt = currencyInfo.RoundBase((splitReceivedQty * actualDiscUnitPrice) ?? 0m);
			return CreateUpdateOrderShipment(order, receiptLine, poAddress, true, baseSplitReceivedQty, lineAmt);
		}

		public virtual decimal? GetActualDiscUnitPrice(SOLine4 soLine)
			=> (soLine.OrderQty == 0m)
				? soLine.UnitPrice * (1m - soLine.DiscPct / 100m)
				: soLine.LineAmt / soLine.OrderQty;

		public virtual SOOrderShipment CreateUpdateOrderShipment(
			SOOrder order, POReceiptLine line, POAddress poAddress,
			bool confirmed, decimal? qty, decimal? amt)
		{
			var oshipment = SOOrderShipment.FromDropshipPOReceipt(Base.Document.Current, order, line);
			SOAddress soAddress = SOAddress.PK.Find(Base, oshipment.ShipAddressID);

			if (poAddress?.IsDefaultAddress == false && !SOAddress.IsEquivalentAddress(soAddress, poAddress))
			{
				SOAddress address = SOAddress.CreateFromPOAddress(poAddress);
				address = SOAddressCache.Insert(address);
				oshipment.ShipAddressID = address.AddressID;
			}

			oshipment.Confirmed = confirmed;
			oshipment.ShipmentQty = qty;
			oshipment.LineTotal = amt;

			SOOrderShipment existing =
				PXSelect<SOOrderShipment,
				Where<
					SOOrderShipment.shipmentType, Equal<SOShipmentType.dropShip>,
					And<SOOrderShipment.shipmentNbr, Equal<Required<SOOrderShipment.shipmentNbr>>,
					And<SOOrderShipment.orderType, Equal<Required<SOOrderShipment.orderType>>,
					And<SOOrderShipment.orderNbr, Equal<Required<SOOrderShipment.orderNbr>>>>>>>
				.Select(Base, oshipment.ShipmentNbr, oshipment.OrderType, oshipment.OrderNbr);

			if (existing == null)
			{
				order.ShipmentCntr++;
				return SOOrderShipmentCache.Insert(oshipment);
			}
			else
			{
				if (confirmed && existing.Confirmed == false)
				{
					order.ShipmentCntr++;
					existing.ShipmentQty = 0m;
					existing.LineTotal = 0m;
				}
				existing.Confirmed = confirmed;
				existing.ShipmentQty += qty;
				existing.LineTotal += amt;
				SOOrderShipmentCache.MarkUpdated(existing, assertError: true);
				return existing;
			}
		}

		protected virtual void CollectDemandForTransferOrders(POReceiptLine line)
		{
			if (line.OrigTranType != INTranType.Transfer || string.IsNullOrEmpty(line.OrigRefNbr))
				return;

			// all demand will be attached by one plan
			INItemPlan inTransit =
				PXSelectJoin<INItemPlan,
				InnerJoin<INTransitLine, On<INTransitLine.noteID, Equal<INItemPlan.refNoteID>>>,
				Where<
					INTransitLine.transferNbr, Equal<Required<INTransitLine.transferNbr>>,
					And<INTransitLine.transferLineNbr, Equal<Required<INTransitLine.transferLineNbr>>>>>
				.Select(Base, line.OrigRefNbr, line.OrigLineNbr);

			decimal? restSupplyQty = line.BaseReceiptQty;

			//TODO: revise constraint And<INPlanType.isDemand, Equal<boolTrue>, And<INPlanType.isFixed, Equal<boolTrue>>>
			foreach (INItemPlan demand in
				PXSelect<INItemPlan,
				Where<INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>>>
				.Select(Base, inTransit.PlanID))
			{
				var planType = INPlanType.PK.Find(Base, demand.PlanType);
				INItemPlan supply = new()
				{
					InventoryID = line.InventoryID,
					SiteID = line.SiteID,
					SubItemID = line.SubItemID,
					DemandPlanID = demand.PlanID,
					PlanDate = demand.PlanDate,
					PlanType = INPlanConstants.Plan64,
					RefNoteID = demand.RefNoteID,
					RefEntityType = demand.RefEntityType,
					Hold = false,
					CostCenterID = demand.CostCenterID,
					BAccountID = demand.BAccountID,
				};

				if (restSupplyQty >= demand.PlanQty)
				{
					supply.PlanQty = demand.PlanQty;

					POSupply.Add(supply);
					restSupplyQty -= demand.PlanQty;
					PODemand.Add(new PXResult<INItemPlan, INPlanType>(demand, planType));
				}
				else if (restSupplyQty > 0m)
				{
					supply.PlanQty = restSupplyQty;

					POSupply.Add(supply);
					restSupplyQty = 0m;
				}

				//TODO: revise this criteria for InTransit
				if (line.AllowComplete == true)
				{
					PODemand.Add(new PXResult<INItemPlan, INPlanType>(demand, planType));
				}
			}
		}

		public virtual PXResult<SOLineSplit, SOLine4>[] GetRelatedDemand(POReceiptLine receiptLine)
		{
			var result =
				SelectFrom<SOLineSplit>.
				InnerJoin<SOLine4>.On<
					SOLineSplit.orderType.IsEqual<SOLine4.orderType>.
					And<SOLineSplit.orderNbr.IsEqual<SOLine4.orderNbr>>.
					And<SOLineSplit.lineNbr.IsEqual<SOLine4.lineNbr>>>.
				Where<
					SOLineSplit.pOType.IsEqual<POReceiptLine.pOType.FromCurrent>.
					And<SOLineSplit.pONbr.IsEqual<POReceiptLine.pONbr.FromCurrent>>.
					And<SOLineSplit.pOLineNbr.IsEqual<POReceiptLine.pOLineNbr.FromCurrent>>>.
				OrderBy<SOLineSplit.splitLineNbr.Asc>.
				View.SelectMultiBound(Base, new[] { receiptLine }).AsEnumerable()
				.Cast<PXResult<SOLineSplit, SOLine4>>().ToArray();

			return result;
		}


		public virtual void ReattachDemandPlansToIN(INRegisterEntryBase inRegisterEntry, INTranSplit newSplit)
		{
			var planCache = inRegisterEntry.Caches<INItemPlan>();

			//TODO: revise constraint 
			foreach (INItemPlan demand in PODemand)
			{
				demand.SupplyPlanID = newSplit.PlanID;
				planCache.MarkUpdated(demand, assertError: true);
			}

			PODemand.Clear();

			decimal? restSupplyQty = newSplit.BaseQty;
			foreach (INItemPlan supply in POSupply.ToArray())
			{
				if (restSupplyQty <= 0)
				{
					break;
				}

				if (!string.IsNullOrEmpty(newSplit.LotSerialNbr))
				{
					INItemPlan copy = PXCache<INItemPlan>.CreateCopy(supply);
					copy.PlanQty = Math.Min((decimal)supply.PlanQty, (decimal)restSupplyQty);
					copy.LotSerialNbr = newSplit.LotSerialNbr;
					copy.SupplyPlanID = newSplit.PlanID;
					planCache.Insert(copy);

					supply.PlanQty -= copy.PlanQty;
					restSupplyQty -= copy.PlanQty;

					if (supply.PlanQty <= 0m)
					{
						POSupply.Remove(supply);
					}
				}
				else
				{
					supply.SupplyPlanID = newSplit.PlanID;
					planCache.Insert(supply);

					POSupply.Remove(supply);
				}
			}
		}


		public virtual bool TryFinalizeDemand(POReceipt receipt, POReceiptLine receiptLine, POLine poLine, INTran newline)
		{
			if (receiptLine.IsCorrection == true && receiptLine.IsAdjustedIN == false
				|| receiptLine.BaseQty == 0
				|| TryProcessReceiptLinkedAllocation(receipt, poLine, newline))
			{
				PODemand.Clear();
				POSupply.Clear();
				return true;
			}

			return false;
		}

		protected virtual bool TryProcessReceiptLinkedAllocation(POReceipt receipt, POLine poLine, INTran newLine)
		{
			//Non-Stock Item
			if (newLine == null || poLine?.LineType.IsIn(POLineType.NonStockForSalesOrder, POLineType.NonStockForServiceOrder) == true)
			{
				INPlanType nonStockPlanType = new() { ReplanOnEvent = INPlanConstants.Plan60 };
				PXResult<INItemPlan, INPlanType> ToPlanWithType(INItemPlan plan) => new(PlanCache.Insert(plan), nonStockPlanType);

				var demands = PODemand.Concat(POSupply.Select(ToPlanWithType)).ToList();

				Process((receipt.ReceiptType, receipt.ReceiptNbr), demands);

				return true;
			}

			return false;
		}


		public virtual void ReduceSOAllocationOnReleaseReturn(PXResult<POReceiptLine> row, POReceiptLineSplit poSplit, POLine poLine)
		{
			if (poLine == null) return;

			POReceiptLine2 origLine = row.GetItem<POReceiptLine2>();
			var cachedPOLine = Base.Caches<POLine>().Locate(poLine) ?? poLine;

			if (POOrderType.IsNormalType(origLine?.POType) && origLine.LineType == POLineType.GoodsForSalesOrder && cachedPOLine.Completed != true)
			{
				var soSplits =
					SelectFrom<SOLineSplit>.
					InnerJoin<SOLineSplit3>.On<
						SOLineSplit.orderType.IsEqual<SOLineSplit3.orderType>.
						And<SOLineSplit.orderNbr.IsEqual<SOLineSplit3.orderNbr>>.
						And<SOLineSplit.lineNbr.IsEqual<SOLineSplit3.lineNbr>>.
						And<SOLineSplit.parentSplitLineNbr.IsEqual<SOLineSplit3.splitLineNbr>>>.
					Where<
						SOLineSplit.pOReceiptType.IsEqual<POReceiptLine.receiptType.FromCurrent>.
						And<SOLineSplit.pOReceiptNbr.IsEqual<POReceiptLine.receiptNbr.FromCurrent>>.
						And<SOLineSplit3.pOType.IsEqual<POReceiptLine.pOType.FromCurrent>>.
						And<SOLineSplit3.pONbr.IsEqual<POReceiptLine.pONbr.FromCurrent>>.
						And<SOLineSplit3.pOLineNbr.IsEqual<POReceiptLine.pOLineNbr.FromCurrent>>.
						And<
							POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault.IsNull.
							Or<POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault.IsEqual<EmptyString>>.
							Or<SOLineSplit.lotSerialNbr.IsNull>.
							Or<SOLineSplit.lotSerialNbr.IsEqual<EmptyString>>.
							Or<SOLineSplit.lotSerialNbr.IsEqual<POReceiptLineSplit.lotSerialNbr.FromCurrent.NoDefault>>>>.
					OrderBy<SOLineSplit.lotSerialNbr.Desc>.
					View.ReadOnly.SelectMultiBound(Base, new object[] { origLine, poSplit }).RowCast<SOLineSplit>();

				decimal returnQty = poSplit.BaseQty ?? 0m;

				foreach (var soSplit in soSplits)
				{
					returnQty -= UpdateSOAllocation(soSplit, cachedPOLine, returnQty);
					if (returnQty <= 0)
						break;
				}
			}
		}

		public virtual decimal UpdateSOAllocation(SOLineSplit soSplit, POLine poLine, decimal returnQty, bool isCorrection = false)
		{
			decimal currentReturnQty = 0;

			SOLineSplit activeSplit = FindActiveSplit(soSplit);
			if ((activeSplit?.IsAllocated != true || activeSplit.ShippedQty != 0) && !isCorrection)
				return currentReturnQty;

			INItemPlan plan =
				SelectFrom<INItemPlan>.
				Where<INItemPlan.planID.IsEqual<SOLineSplit.planID.FromCurrent>>.
				View.SelectSingleBound(Base, new object[] { activeSplit });

			if (plan?.PlanType != INPlanConstants.Plan61 && !(isCorrection == true && plan?.PlanType == INPlanConstants.Plan60))
				return currentReturnQty;

			currentReturnQty = SplitAllocation(activeSplit, plan, returnQty);

			SOLineSplit parent = FindParent(soSplit);
			if (isCorrection && parent.PONbr == poLine.OrderNbr && parent.POType == poLine.OrderType && parent.POLineNbr == poLine.LineNbr)
			{
				parent.POCompleted = poLine.Completed;
			}

			UpdateParent(parent, poLine, currentReturnQty);

			return currentReturnQty;
		}

		protected virtual SOLineSplit FindActiveSplit(SOLineSplit soSplit)
		{
			SOLineSplit currentSplit = soSplit;

			while (currentSplit?.Completed == true)
			{
				var childSplit =
					SelectFrom<SOLineSplit>.
					Where<
						SOLineSplit.orderType.IsEqual<SOLineSplit.orderType.FromCurrent>.
						And<SOLineSplit.orderNbr.IsEqual<SOLineSplit.orderNbr.FromCurrent>>.
						And<SOLineSplit.lineNbr.IsEqual<SOLineSplit.lineNbr.FromCurrent>>.
						And<SOLineSplit.parentSplitLineNbr.IsEqual<SOLineSplit.splitLineNbr.FromCurrent>>.
						And<SOLineSplit.lotSerialNbr.IsNull.Or<SOLineSplit.lotSerialNbr.IsEqual<SOLineSplit.lotSerialNbr.FromCurrent>>>>.
					View.SelectSingleBound(Base, new object[] { currentSplit });

				currentSplit = childSplit;
			}

			return currentSplit;
		}

		public virtual decimal SplitAllocation(SOLineSplit soSplit, INItemPlan plan, decimal returnQty)
		{
			decimal currentReturnQty = Math.Min(returnQty, soSplit.BaseQty ?? 0m);

			soSplit.BaseQty -= currentReturnQty;
			soSplit.Qty = INUnitAttribute.ConvertFromBase(SOSplitCache, soSplit.InventoryID, soSplit.UOM, (decimal)soSplit.BaseQty, INPrecision.QUANTITY);

			if (soSplit.BaseQty == 0m)
				soSplit.Completed = true;

			SOSplitCache.Update(soSplit);

			if (plan.PlanQty != currentReturnQty)
			{
				plan.PlanQty -= currentReturnQty;
				PlanCache.Update(plan);
			}
			else
			{
				PlanCache.Delete(plan);
			}

			return currentReturnQty;
		}

		protected virtual SOLineSplit FindParent(SOLineSplit soSplit)
		{
			return
				SelectFrom<SOLineSplit>.
				Where<
					SOLineSplit.orderType.IsEqual<SOLineSplit.orderType.FromCurrent>.
					And<SOLineSplit.orderNbr.IsEqual<SOLineSplit.orderNbr.FromCurrent>>.
					And<SOLineSplit.lineNbr.IsEqual<SOLineSplit.lineNbr.FromCurrent>>.
					And<SOLineSplit.splitLineNbr.IsEqual<SOLineSplit.parentSplitLineNbr.FromCurrent>>>.
				View.SelectSingleBound(Base, new object[] { soSplit });
		}

		public virtual void UpdateParent(SOLineSplit parent, POLine poLine, decimal returnQty)
		{
			parent.BaseReceivedQty -= returnQty;
			parent.ReceivedQty = INUnitAttribute.ConvertFromBase(SOSplitCache, parent.InventoryID, parent.UOM, (decimal)parent.BaseReceivedQty, INPrecision.QUANTITY);

			if (parent.Completed != true)
			{
				SOSplitCache.Update(parent);

				INItemPlan plan =
					SelectFrom<INItemPlan>.
					Where<INItemPlan.planID.IsEqual<SOLineSplit.planID.FromCurrent>>.
					View.SelectSingleBound(Base, new object[] { parent });

				if (plan == null)
					throw new Common.Exceptions.RowNotFoundException(PlanCache, parent.PlanID);

				plan.PlanQty += returnQty;
				PlanCache.Update(plan);
			}
			else
			{
				parent.Completed = false;
				if (parent.PlanID != null)
				{
					INItemPlan plan =
						SelectFrom<INItemPlan>.
						Where<INItemPlan.planID.IsEqual<SOLineSplit.planID.FromCurrent>>.
						View.SelectSingleBound(Base, new object[] { parent });

					INItemPlan supplyPlan =
						SelectFrom<INItemPlan>.
						Where<INItemPlan.planID.IsEqual<POLine.planID.FromCurrent>>.
						View.SelectSingleBound(Base, new object[] { poLine });

					plan.SupplyPlanID = supplyPlan.PlanID;
					plan.PlanQty = returnQty;
					plan = PlanCache.Update(plan);
				}
				else
				{
					parent.PlanID = InsertParentPlan(parent, poLine, returnQty);
				}

				SOSplitCache.Update(parent);
			}
		}

		public virtual long? InsertParentPlan(SOLineSplit parent, POLine poLine, decimal returnQty)
		{
			INItemPlan plan =
				SelectFrom<INItemPlan>.
				Where<INItemPlan.planID.IsEqual<POLine.planID.FromCurrent>>.
				View.SelectSingleBound(Base, new object[] { poLine });

			if (plan == null)
				throw new Common.Exceptions.RowNotFoundException(PlanCache, poLine.PlanID);

			var poorder = PXParentAttribute.SelectParent<POOrder>(Base.Caches<POLine>(), poLine);
			if (poorder == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<POOrder>(), poLine.OrderType, poLine.OrderNbr);

			var soorder = PXParentAttribute.SelectParent<SOOrder>(SOSplitCache, parent);
			if (soorder == null)
				throw new Common.Exceptions.RowNotFoundException(SOOrderCache, parent.OrderType, parent.OrderNbr);

			var soline = PXParentAttribute.SelectParent<SOLine>(SOSplitCache, parent);
			if (soline == null)
				throw new Common.Exceptions.RowNotFoundException(SOLineCache, parent.OrderType, parent.OrderNbr, parent.LineNbr);

			var newPlan = PXCache<INItemPlan>.CreateCopy(plan);
			newPlan.PlanID = null;
			newPlan.SupplyPlanID = plan.PlanID;
			newPlan.SiteID = soline.SiteID;
			newPlan.SourceSiteID = soline.SiteID;
			newPlan.CostCenterID = soline.CostCenterID;
			newPlan.PlanType = INPlanConstants.Plan66;
			newPlan.VendorID = poorder.VendorID;
			newPlan.VendorLocationID = poorder.VendorLocationID;
			newPlan.UOM = parent.UOM;
			newPlan.BAccountID = soorder.CustomerID;
			newPlan.Hold = soorder.Hold;
			newPlan.RefNoteID = soorder.NoteID;
			newPlan.RefEntityType = typeof(SOOrder).FullName;
			newPlan.PlanQty = returnQty;
			newPlan.PlanDate = soline.ShipDate;

			newPlan = PlanCache.Insert(newPlan);

			return newPlan.PlanID;
		}


		public virtual void UpdateSOOrderLink(INTran newtran, POLine poLine, POReceiptLine line)
		{
		}


		public virtual void PopulateDropshipFields(SOOrder order)
		{
			POReceipt receipt = Base.Document.Current;
			if (receipt.DropshipFieldsSet == true)
			{
				if (receipt.DropshipCustomerID != order.CustomerID)
					receipt.DropshipCustomerID = null;
				if (receipt.DropshipCustomerLocationID != order.CustomerLocationID)
					receipt.DropshipCustomerLocationID = null;
				if (receipt.DropshipCustomerOrderNbr != order.CustomerOrderNbr)
					receipt.DropshipCustomerOrderNbr = null;
				if (receipt.DropshipShipVia != order.ShipVia)
					receipt.DropshipShipVia = null;
			}
			else
			{
				receipt.DropshipCustomerID = order.CustomerID;
				receipt.DropshipCustomerLocationID = order.CustomerLocationID;
				receipt.DropshipCustomerOrderNbr = order.CustomerOrderNbr;
				receipt.DropshipShipVia = order.ShipVia;
				receipt.DropshipFieldsSet = true;
			}

			Base.Document.UpdateCurrent();
		}
	}
}
