using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO.GraphExtensions.SOOrderEntryExt;
using PX.Objects.SO.Models;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SalesOrderOnShipmentConfirmationExtension : BaseOnShipmentConfirmationExtension<SOOrderEntry, SOOrderShipment, SOOrder, SOLine, SOLineSplit>
	{
		/// Overrides <seealso cref="ConfirmShipmentExtension.ValidateShipment(SOShipment)"/>
		[PXOverride]
		public void ValidateShipment(SOShipment shipment,
			Action<SOShipment> base_ValidateShipment)
		{
			base_ValidateShipment(shipment);

			if ((SOOrderShipment)Base.FindImplementation<SOOrderExtension>().OrderList.SelectWindowed(0, 1) == null)
			{
				throw new PXException(Messages.UnableConfirmShipment, Base.Document.Current.ShipmentNbr);
			}
		}

		protected override PXResultset<SOOrderShipment> GetOrderShipments()
		{
			return Base.FindImplementation<SOOrderExtension>().OrderList.Select();
		}

		protected override bool ShouldBeProcessed(ConfirmShipmentArgs args)
		{
			return args.OrigDocumentGraph is SOOrderEntry;
		}

		protected override string GetLineShippingRule(SOLine line, SOShipLine shipline)
		{
			return line.ShipComplete;
		}

		protected override void ValidateLineShippingRuleAndQty(SOOrderShipment order, SOLine line, SOShipLine shipline)
		{
			base.ValidateLineShippingRuleAndQty(order, line, shipline);

			InventoryItem ii = InventoryItem.PK.Find(Base, line.InventoryID);

			if (shipline.ShipmentNbr == null && order.ShipComplete == SOShipComplete.ShipComplete && line.POSource != INReplenishmentSource.DropShipToOrder)
			{
				throw new PXException(Messages.CannotShipComplete_Order, line.OrderType, line.OrderNbr, ii.InventoryCD);
			}

			ValidateLineType(line, ii, Messages.CannotConfirmShipmentNonInventoryNonStockKit);
		}

		protected override bool IsFullyShipped(SOLine line)
		{
			return line.LineSign * line.BaseShippedQty >= line.LineSign * line.BaseOrderQty * line.CompleteQtyMin / 100m;
		}

		protected override void RecreateOrigDocumentDetails(SOOrderEntry origDocumentGraph, SOOrderShipment order, HashSet<SOLine> processedLines, Dictionary<long?, List<INItemPlan>> demandItemPlans, SOLine line, SOShipLine shipline)
		{
			base.RecreateOrigDocumentDetails(origDocumentGraph, order, processedLines, demandItemPlans, line, shipline);

			CreateNewSOLines(origDocumentGraph, line, shipline);
		}

		protected override SOLineSplit ShipOrReplanOrigDocumentSplit(SOOrderEntry origDocumentGraph, Dictionary<long?, List<INItemPlan>> demandItemPlans, SOLine line, SOShipLine shipLine, PXResult<SOLineSplit, INItemPlan, SOShipLine, INSiteStatusByCostCenter> schedres)
		{
			SOLineSplit origDocumentSplit = base.ShipOrReplanOrigDocumentSplit(origDocumentGraph, demandItemPlans, line, shipLine, schedres);
			string lineShippingRule = GetLineShippingRule(line, shipLine);

			if (origDocumentSplit != null &&
				origDocumentSplit.Completed == false &&
				origDocumentSplit.PlanID != null &&
				(Base.insetup.Current.ReplanBackOrders == true || origDocumentSplit.IsAllocated == true))
			{
				var hardAvail = ((INSiteStatusByCostCenter)schedres).QtyHardAvail ?? 0;

				if (origDocumentSplit.IsAllocated == true ||
					(hardAvail > 0 && (lineShippingRule != SOShipComplete.ShipComplete || hardAvail >= origDocumentSplit.BaseQty)))
				{
					INItemPlan plan = PXSelect<INItemPlan, Where<INItemPlan.planID, Equal<Current<SOLineSplit.planID>>>>.SelectSingleBound(origDocumentGraph, new[] { origDocumentSplit });

					if (plan != null)
					{
						SOOrderType ordertype = PXSetup<SOOrderType>.Select(origDocumentGraph);
						// We should skip allocated plans. In general we should process only "normal" plans.
						var initPlanType = origDocumentGraph.FindImplementation<SOOrderEntryExt.SOLineSplitPlan>().IsPlanRegular(ordertype, plan);
						if (initPlanType == true)
						{
							origDocumentSplit.PlanType = origDocumentSplit.IsAllocated == true
								? origDocumentSplit.AllocatedPlanType
								: origDocumentSplit.BookedPlanType;

							plan = PXCache<INItemPlan>.CreateCopy(plan);
							plan.IsSkippedWhenBackOrdered = true;
							plan.PlanType = origDocumentSplit.PlanType;
							origDocumentGraph.Caches<INItemPlan>().Update(plan);
						}
					}
				}
			}

			return origDocumentSplit;
		}

		protected override SOLineSplit CompleteOrigDocumentSplit(SOOrderEntry origDocumentGraph, SOLine line, SOShipLine shline, SOLineSplit origDocumentSplit, INItemPlan origDocumentSplitPlan)
		{
			string lineShippingRule = GetLineShippingRule(line, shline);

			origDocumentSplit.Completed = true;

			if (shline.ShipmentNbr != null ||
				lineShippingRule == SOShipComplete.ShipComplete ||
				lineShippingRule == SOShipComplete.CancelRemainder && origDocumentSplit.FixedSource == INReplenishmentSource.None)
			{
				origDocumentSplit.ShipmentNbr = shline.ShipmentNbr;
			}

			origDocumentSplit.ShipComplete = line.ShipComplete;

			if (lineShippingRule == SOShipComplete.CancelRemainder &&
				origDocumentSplit.FixedSource == INReplenishmentSource.None &&
				origDocumentSplit.ShippedQty == 0m)
			{
				INItemPlan demandPlan =
					PXSelect<INItemPlan, Where<INItemPlan.supplyPlanID, Equal<Current<INItemPlan.planID>>,
						And<INItemPlan.planType, Equal<INPlanConstants.plan94>>>>.
					SelectSingleBound(Base, new object[] { origDocumentSplitPlan });
				if (demandPlan != null)
				{
					origDocumentGraph.Caches<INItemPlan>().Delete(demandPlan);
				}
			}

			return base.CompleteOrigDocumentSplit(origDocumentGraph, line, shline, origDocumentSplit, origDocumentSplitPlan);
		}

		protected override SOLineSplit InsertBackorderedSplit(SOOrderEntry origDocumentGraph, SOLineSplit split)
		{
			origDocumentGraph.Transactions.Current = origDocumentGraph.Transactions.Search<SOLine.orderType, SOLine.orderNbr, SOLine.lineNbr>(split.OrderType, split.OrderNbr, split.LineNbr);
			return origDocumentGraph.GetExtension<SOOrderLineSplittingAllocatedExtension>().InsertShipmentRemainder(split);
		}

		protected override SOLineSplit FillBackorderedSplit(SOOrderEntry origDocumentGraph, SOLineSplit origDocumentSplit, SOLineSplit split)
		{
			split.PlanID = null;
			split.PlanType = split.BackOrderPlanType;
			split.ParentSplitLineNbr = split.SplitLineNbr;
			split.SplitLineNbr = null;
			split.IsAllocated = origDocumentSplit.IsAllocated;
			split.Completed = false;
			split.ShipmentNbr = null;
			split.LotSerialNbr = origDocumentSplit.LotSerialNbr;
			split.LotSerClassID = origDocumentSplit.LotSerClassID;

			split.ClearPOFlags();
			split.ClearPOReferences();
			split.ClearSOReferences();
			split.VendorID = null;
			split.RefNoteID = null;

			split.BaseReceivedQty = 0m;
			split.ReceivedQty = 0m;
			split.BaseShippedQty = 0m;
			split.ShippedQty = 0m;
			split.BaseQty = origDocumentSplit.BaseQty - origDocumentSplit.BaseShippedQty;
			split.Qty = INUnitAttribute.ConvertFromBase(origDocumentGraph.splits.Cache, split.InventoryID, split.UOM, (decimal)split.BaseQty, INPrecision.QUANTITY);
			return split;
		}

		protected override void ConfirmOrigDocumentLine(SOOrderEntry origDocumentGraph, SOLine line, SOShipLine shipline, ref bool backorderExists)
		{
			string lineShippingRule = GetLineShippingRule(line, shipline);
			origDocumentGraph.ConfirmSingleLine(line, shipline, lineShippingRule, ref backorderExists);
		}

		protected override bool ConfirmShipLine(SOOrderShipment order, SOLine line, SOShipLine shipline)
		{
			bool confirmed = base.ConfirmShipLine(order, line, shipline);

			if (confirmed)
			{
				order.CreateINDoc = true;
			}

			return confirmed;
		}

		protected override void SaveOrigDocumentGraph(SOOrderEntry origDocumentGraph)
		{
			SOOrder.Events
				.Select(e => e.GotShipmentConfirmed)
				.FireOn(origDocumentGraph, origDocumentGraph.Document.Current);
			origDocumentGraph.Save.Press();
		}

		protected override (BqlCommand, object[]) GetOrigDocumentLinesWithShipLinesCommandAndCurrents(SOOrderEntry origDocumentGraph, SOShipment shipment, SOOrderShipment order)
		{
			return new(
				new Select2<SOLine,
					LeftJoin<SOShipLine,
						On<SOShipLine.origOrderType, Equal<SOLine.orderType>,
						And<SOShipLine.origOrderNbr, Equal<SOLine.orderNbr>,
						And<SOShipLine.origLineNbr, Equal<SOLine.lineNbr>,
						And<SOShipLine.shipmentType, Equal<Current<SOOrderShipment.shipmentType>>,
						And<SOShipLine.shipmentNbr, Equal<Current<SOOrderShipment.shipmentNbr>>>>>>>>,
					Where<SOLine.orderType, Equal<Current<SOOrderShipment.orderType>>,
						And<SOLine.orderNbr, Equal<Current<SOOrderShipment.orderNbr>>,
						And<SOLine.operation, Equal<Current<SOOrderShipment.operation>>,
						And2<Where<SOLine.siteID, Equal<Current<SOOrderShipment.siteID>>, Or<SOShipLine.shipmentNbr, IsNotNull>>,
							And<SOLine.lineType, NotEqual<SOLineType.miscCharge>,
							And<Where<SOShipLine.shipmentNbr, IsNotNull,
								Or2<Where<Current<SOOrder.siteCntr>, Equal<int1>, // The siteCntr condition is from BA requirements (Jira: AC-216918), to fix only the known scenario.
									And<Current<SOOrder.shipComplete>, Equal<SOShipComplete.cancelRemainder>,
									And<SOLine.shipComplete, Equal<SOShipComplete.cancelRemainder>,
									Or<SOLine.shipDate, LessEqual<Current<SOOrderShipment.shipDate>>>>>>,
								And<Where<SOLine.openQty, Greater<decimal0>, Or<SOLine.openLine, Equal<True>>>>>>>>>>>>,
					OrderBy<Asc<SOLine.isFree>>>(),
				new object[] { order, origDocumentGraph.Caches<SOOrder>().Current });
		}

		protected override (BqlCommand, object[]) GetOrigDocumentSchedulesCommandAndCurrents(SOOrderShipment order, SOLine line, SOShipLine shipline)
		{
			return new(
				new Select2<SOLineSplit,
					InnerJoin<INItemPlan,
						On<INItemPlan.planID, Equal<SOLineSplit.planID>>,
					LeftJoin<SOShipLine,
						On<SOShipLine.origOrderType, Equal<SOLineSplit.orderType>,
							And<SOShipLine.origOrderNbr, Equal<SOLineSplit.orderNbr>,
							And<SOShipLine.origLineNbr, Equal<SOLineSplit.lineNbr>,
							And<SOShipLine.origSplitLineNbr, Equal<SOLineSplit.splitLineNbr>,
							And<SOShipLine.shipmentType, Equal<Current<SOOrderShipment.shipmentType>>,
							And<SOShipLine.shipmentNbr, Equal<Current<SOOrderShipment.shipmentNbr>>>>>>>>,
					LeftJoin<INSiteStatusByCostCenter,
						On<INSiteStatusByCostCenter.inventoryID, Equal<SOLineSplit.inventoryID>,
							And<INSiteStatusByCostCenter.subItemID, Equal<SOLineSplit.subItemID>,
							And<INSiteStatusByCostCenter.siteID, Equal<SOLineSplit.siteID>,
							And<INSiteStatusByCostCenter.costCenterID, Equal<SOLineSplit.costCenterID>>>>>>>>,
					Where<SOLineSplit.orderType, Equal<Current<SOLine.orderType>>,
						And<SOLineSplit.orderNbr, Equal<Current<SOLine.orderNbr>>,
						And<SOLineSplit.lineNbr, Equal<Current<SOLine.lineNbr>>,
						And<SOLineSplit.siteID, Equal<Current<SOOrderShipment.siteID>>,
						//And<SOLineSplit.pOCreate, Equal<False>,
						//And<SOLineSplit.fixedSource, Equal<INReplenishmentSource.none>,
						And<Where<SOLineSplit.shipDate, LessEqual<Current<SOOrderShipment.shipDate>>,
							Or<SOShipLine.shipmentNbr, IsNotNull,
							Or<SOLineSplit.isAllocated, Equal<False>>>>>>>>>>(),
				new object[] { order, line });
		}

		protected override (BqlCommand, object[]) GetOrigDocumentDemandSplitsWithPlansCommandAndCurrents(SOOrderShipment order)
		{
			return new(
				new Select2<SOLineSplit,
					InnerJoin<INItemPlan, On<INItemPlan.supplyPlanID, Equal<SOLineSplit.planID>>>,
					Where<SOLineSplit.orderType, Equal<Current<SOOrderShipment.orderType>>,
						And<SOLineSplit.orderNbr, Equal<Current<SOOrderShipment.orderNbr>>>>>(),
				new object[] { order });
		}

		protected override void UpdateOrigDocument(SOOrderEntry origDocumentGraph, SOShipment shipment, SOOrderShipment order)
		{
			if (order.ShipmentQty <= 0m)
			{
				throw new PXException(Messages.UnableConfirmZeroOrderShipment, shipment.ShipmentNbr, order.OrderType, order.OrderNbr);
			}

			order.Confirmed = true;
			Base.Caches<SOOrderShipment>().MarkUpdated(order, assertError: true);
			Base.Caches<SOOrderShipment>().IsDirty = true;

			origDocumentGraph.Clear();

			origDocumentGraph.Document.Current = origDocumentGraph.Document.Search<SOOrder.orderNbr>(order.OrderNbr, order.OrderType);
			origDocumentGraph.Document.Current.OpenShipmentCntr--;
			origDocumentGraph.Document.Current.LastSiteID = order.SiteID;
			origDocumentGraph.Document.Current.LastShipDate = order.ShipDate;
			origDocumentGraph.Document.Cache.MarkUpdated(origDocumentGraph.Document.Current, assertError: true);

			var orderSite = origDocumentGraph.OrderSite.SelectSingle(order.OrderType, order.OrderNbr, order.SiteID);
			orderSite.OpenShipmentCntr--;
			orderSite = origDocumentGraph.OrderSite.Update(orderSite);

			origDocumentGraph.soordertype.Current.RequireControlTotal = false;
		}

		protected virtual void ValidateLineType(SOLine line, InventoryItem item, string message)
		{
			if (item.KitItem == true && item.StkItem != true && line.LineType == SOLineType.NonInventory)
			{
				throw new PXException(message, line.LineNbr, line.OrderNbr);
			}
		}

		private void CreateNewSOLines(SOOrderEntry origDocumentGraph, SOLine line, SOShipLine shipline)
		{
			//do not create issue lines if nothing is in the current shipment i.e. shipline.Operation == null
			if (line.AutoCreateIssueLine == true && shipline.Operation == SOOperation.Receipt)
			{
				SOLine newLine =
					PXSelect<SOLine,
					Where<
						SOLine.orderType, Equal<Required<SOLine.orderType>>,
						And<SOLine.orderNbr, Equal<Required<SOLine.orderNbr>>,
						And<SOLine.origOrderType, Equal<Required<SOLine.origOrderType>>,
						And<SOLine.origOrderNbr, Equal<Required<SOLine.origOrderNbr>>,
						And<SOLine.origLineNbr, Equal<Required<SOLine.origLineNbr>>>>>>>>.
					SelectWindowed(origDocumentGraph, 0, 1, line.OrderType, line.OrderNbr, line.OrderType, line.OrderNbr, line.LineNbr);
				if (newLine == null)
				{
					newLine = new SOLine();
					newLine.OrderType = line.OrderType;
					newLine.OrderNbr = line.OrderNbr;
					newLine = PXCache<SOLine>.CreateCopy(origDocumentGraph.Transactions.Insert(newLine));
					newLine.IsStockItem = line.IsStockItem;
					newLine.InventoryID = line.InventoryID;
					newLine.SubItemID = line.SubItemID;
					newLine.UOM = line.UOM;
					newLine.SiteID = line.SiteID;
					newLine.OrigOrderType = line.OrderType;
					newLine.OrigOrderNbr = line.OrderNbr;
					newLine.OrigLineNbr = line.LineNbr;
					newLine.ManualDisc = line.ManualDisc;
					newLine.ManualPrice = true;
					newLine.CuryUnitPrice = line.CuryUnitPrice;
					newLine.SalesPersonID = line.SalesPersonID;
					newLine.ProjectID = line.ProjectID;
					newLine.TaskID = line.TaskID;
					newLine.CostCodeID = line.CostCodeID;
					newLine.ReasonCode = line.ReasonCode;
					newLine.IsSpecialOrder = false;
					newLine = origDocumentGraph.Transactions.Update(newLine);

					bool processSplit = false;
					var item = InventoryItem.PK.Find(origDocumentGraph, line.InventoryID);
					if (line.OrderQty % 1m != 0m && item?.DecimalSalesUnit == false
						&& !string.Equals(item.BaseUnit, line.UOM, StringComparison.OrdinalIgnoreCase))
					{
						var salesUnit = INUnit.UK.ByInventory.Find(origDocumentGraph, line.InventoryID, line.UOM);
						if (salesUnit?.UnitMultDiv == MultDiv.Multiply && salesUnit.UnitRate > 1m)
						{
							processSplit = true;
						}
					}

					if (processSplit)
					{
						var newsplit = new SOLineSplit()
						{
							UOM = item.BaseUnit
						};
						newsplit = PXCache<SOLineSplit>.CreateCopy(origDocumentGraph.splits.Insert(newsplit));
						newsplit.Qty = line.LineSign * line.BaseOrderQty;
						newsplit = origDocumentGraph.splits.Update(newsplit);
					}
					else
					{
						newLine = PXCache<SOLine>.CreateCopy(newLine);
						newLine.OrderQty = -line.OrderQty;
						newLine.BaseOrderQty = -line.BaseOrderQty;
						newLine = origDocumentGraph.Transactions.Update(newLine);
					}

					if (line.ManualDisc == true)
					{
						newLine = PXCache<SOLine>.CreateCopy(newLine);
						newLine.DiscPct = line.DiscPct;
						newLine.CuryDiscAmt = -line.CuryDiscAmt;
						newLine.CuryLineAmt = -line.CuryLineAmt;

						newLine = origDocumentGraph.Transactions.Update(newLine);
					}
				}
			}
		}
	}
}
