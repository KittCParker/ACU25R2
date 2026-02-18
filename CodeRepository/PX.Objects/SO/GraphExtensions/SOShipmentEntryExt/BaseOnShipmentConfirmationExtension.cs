using System;
using System.Collections.Generic;
using PX.Api;
using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.SO.Models;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	public abstract class BaseOnShipmentConfirmationExtension<TOrigDocumentGraph, TOrderShipment, TOrigDocument, TOrigDocumentLine, TOrigDocumentLineSplit> :
		PXGraphExtension<ConfirmShipmentExtension, SOShipmentEntry>
		where TOrigDocumentGraph : PXGraph<TOrigDocumentGraph, TOrigDocument>
		where TOrderShipment : class, IBqlTable, new()
		where TOrigDocument : class, IBqlTable, new()
		where TOrigDocumentLine : class, IBqlTable, ILSPrimary, new()
		where TOrigDocumentLineSplit : class, IBqlTable, IItemPlanSource, ILSDetail, new()
	{
		/// Overrides <seealso cref="ConfirmShipmentExtension.UpdateOrigDocumentOnConfirmShipment(ConfirmShipmentArgs)"/>
		[PXOverride]
		public void UpdateOrigDocumentOnConfirmShipment(ConfirmShipmentArgs args,
			Action<ConfirmShipmentArgs> base_UpdateOrigDocumentOnConfirmShipment)
		{
			base_UpdateOrigDocumentOnConfirmShipment(args);

			if (!ShouldBeProcessed(args))
			{
				return;
			}

			TOrigDocumentGraph origDocumentGraph = args.OrigDocumentGraph as TOrigDocumentGraph;

			foreach (TOrderShipment order in GetOrderShipments())
			{
				UpdateOrigDocument(origDocumentGraph, args.Shipment, order);

				bool backorderExists = false;

				var schedulesClosing = new HashSet<TOrigDocumentLine>(origDocumentGraph.Caches<TOrigDocumentLine>().GetComparer());
				Dictionary<long?, List<INItemPlan>> demand = CollectDemandItemPlans(origDocumentGraph, order);

				(var command, var currents) = GetOrigDocumentLinesWithShipLinesCommandAndCurrents(origDocumentGraph, args.Shipment, order);
				PXView origDocumentLines = new PXView(origDocumentGraph, false, command);
				foreach (PXResult<TOrigDocumentLine, SOShipLine> res in origDocumentLines.SelectMultiBound(currents))
				{
					TOrigDocumentLine line = (TOrigDocumentLine)res;
					SOShipLine shipline = (SOShipLine)res;

					if (shipline.SiteID > 0 && line.SiteID != shipline.SiteID)
					{
						if (shipline.ShippedQty == 0)
						{
							var shipLineCache = Base.Transactions.Cache;
							shipline = (SOShipLine)shipLineCache.Locate(shipline) ?? shipline;
							shipline.Confirmed = true;
							shipline.RequireINUpdate = false;
							shipLineCache.MarkUpdated(shipline, assertError: true);
							shipLineCache.IsDirty = true;
						}
						continue;
					}

					if (shipline.ShipmentNbr != null && Math.Abs((decimal)shipline.BaseQty) < 0.0000005m && Base.sosetup.Current.AddAllToShipment == false)
					{
						Base.Caches[typeof(SOShipLine)].SetStatus(shipline, PXEntryStatus.Deleted);
						Base.Caches[typeof(SOShipLine)].ClearQueryCacheObsolete();

						shipline = new SOShipLine();
					}

					ValidateLineShippingRuleAndQty(order, line, shipline);

					RecreateOrigDocumentDetails(origDocumentGraph, order, schedulesClosing, demand, line, shipline);

					ConfirmOrigDocumentLine(origDocumentGraph, line, shipline, ref backorderExists);

					ConfirmShipLine(order, line, shipline);
				}

				SaveOrigDocumentGraph(origDocumentGraph);
			}
		}

		/// <summary>
		/// Checks that line/shipline quantities and settings satisfy line shipping rules. Throws exceptions if they do not.
		/// </summary>
		protected virtual void ValidateLineShippingRuleAndQty(TOrderShipment order, TOrigDocumentLine line, SOShipLine shipline)
		{
			string lineShippingRule = GetLineShippingRule(line, shipline);
			InventoryItem ii = InventoryItem.PK.Find(Base, line.InventoryID);

			if (shipline.ShipmentNbr != null && lineShippingRule == SOShipComplete.ShipComplete && !IsFullyShipped(line))
			{
				throw new PXException(Messages.CannotShipComplete_Line, ii.InventoryCD);
			}

			if (shipline.ShipmentNbr != null && ii.StkItem == false && ii.KitItem == true
				&& Math.Abs((decimal)shipline.BaseQty) >= 0.0000005m
				&& ((SOShipLineSplit)PXSelect<SOShipLineSplit,
					Where<SOShipLineSplit.shipmentNbr, Equal<Current<SOShipLine.shipmentNbr>>,
						And<SOShipLineSplit.lineNbr, Equal<Current<SOShipLine.lineNbr>>>>>.
					SelectSingleBound(Base, new object[] { shipline })) == null)
			{
				throw new PXException(Messages.CannotShipEmptyNonStockKit, ii.InventoryCD, shipline.LineNbr);
			}
		}

		/// <summary>
		/// Updates and creates new OrigDocument splits and related item plans.
		/// </summary>
		/// <param name="origDocumentGraph">Graph for operations on the original document and its lines/splits.</param>
		/// <param name="order"></param>
		/// <param name="processedLines">Hashset of original document's lines that are already processed.</param>
		/// <param name="demandItemPlans"></param>
		/// <param name="line">Currently being processed line of original document.</param>
		/// <param name="shipline">ShipLine corresponding to <paramref name="line"/>.</param>
		protected virtual void RecreateOrigDocumentDetails(TOrigDocumentGraph origDocumentGraph, TOrderShipment order, HashSet<TOrigDocumentLine> processedLines, Dictionary<long?, List<INItemPlan>> demandItemPlans, TOrigDocumentLine line, SOShipLine shipline)
		{
			string lineShippingRule = GetLineShippingRule(line, shipline);

			if ((shipline.ShipmentNbr != null || lineShippingRule == SOShipComplete.CancelRemainder || Base.insetup.Current.ReplanBackOrders == true)
				&& processedLines.Add(line))
			{
				(var command, var currents) = GetOrigDocumentSchedulesCommandAndCurrents(order, line, shipline);
				PXView origDocumentSplits = new PXView(origDocumentGraph, false, command);
				foreach (PXResult<TOrigDocumentLineSplit, INItemPlan, SOShipLine, INSiteStatusByCostCenter> schedres in origDocumentSplits.SelectMultiBound(currents))
				{
					ShipOrReplanOrigDocumentSplit(origDocumentGraph, demandItemPlans, line, shipline, schedres);
				}
			}
		}

		protected virtual TOrigDocumentLineSplit ShipOrReplanOrigDocumentSplit(TOrigDocumentGraph origDocumentGraph, Dictionary<long?, List<INItemPlan>> demandItemPlans, TOrigDocumentLine line, SOShipLine shipline, PXResult<TOrigDocumentLineSplit, INItemPlan, SOShipLine, INSiteStatusByCostCenter> schedres)
		{
			TOrigDocumentLineSplit origDocumentSplit = schedres;
			SOShipLine shline = schedres;
			string lineShippingRule = GetLineShippingRule(line, shipline);

			if (shipline.ShipmentNbr != null || lineShippingRule == SOShipComplete.CancelRemainder)
			{
				if (shline.ShipmentNbr != null && Math.Abs((decimal)shline.BaseQty) < 0.0000005m && Base.sosetup.Current.AddAllToShipment == false)
				{
					shline = new SOShipLine();
				}

				List<INItemPlan> scheduleDemand = UpdateAndGetDemand(origDocumentGraph, demandItemPlans, origDocumentSplit, shline);
				origDocumentSplit = CompleteOrRecreateOrigDocumentSplit(origDocumentGraph, line, lineShippingRule, schedres, scheduleDemand);
			}

			return origDocumentSplit;
		}

		protected virtual TOrigDocumentLineSplit CompleteOrRecreateOrigDocumentSplit(TOrigDocumentGraph origDocumentGraph, TOrigDocumentLine line, string lineShippingRule, PXResult<TOrigDocumentLineSplit, INItemPlan, SOShipLine> result, List<INItemPlan> scheduleDemand)
		{
			TOrigDocumentLineSplit origDocumentSplit = result;
			INItemPlan origDocumentSplitPlan = result;
			SOShipLine shline = result;

			using (origDocumentGraph.FindImplementation<LineSplittingExtension<TOrigDocumentGraph, TOrigDocument, TOrigDocumentLine, TOrigDocumentLineSplit>>().SuppressedModeScope(true))
			{
				//should precede back-order insertion
				if (shline.ShipmentNbr != null
					|| lineShippingRule == SOShipComplete.ShipComplete
					|| lineShippingRule == SOShipComplete.CancelRemainder)
				{
					origDocumentSplit = PXCache<TOrigDocumentLineSplit>.CreateCopy(origDocumentSplit);
					origDocumentSplit = CompleteOrigDocumentSplit(origDocumentGraph, line, shline, origDocumentSplit, origDocumentSplitPlan);
				}

				if (shline.ShipmentNbr != null
					&& lineShippingRule.IsNotIn(SOShipComplete.ShipComplete, SOShipComplete.CancelRemainder) // == SOShipComplete.BackOrder
					&& !IsFullyShipped(line))
				{
					TOrigDocumentLineSplit split = PXCache<TOrigDocumentLineSplit>.CreateCopy(origDocumentSplit);
					split = FillBackorderedSplit(origDocumentGraph, origDocumentSplit, split);

					if (PXAccess.FeatureInstalled<FeaturesSet.multipleUnitMeasure>() && Base.commonsetup.Current != null && Base.commonsetup.Current.DecPlQty == 0m)
					{
						if (INUnitAttribute.ConvertToBase(origDocumentGraph.Caches<TOrigDocumentLineSplit>(), split.InventoryID, split.UOM, (decimal)split.Qty, INPrecision.QUANTITY) != split.BaseQty)
						{
							throw new PXException(Messages.LowQuantityPrecision, origDocumentGraph.Caches<TOrigDocumentLineSplit>().GetValueExt<SOLineSplit.inventoryID>(split).ToString().Trim());
						}
					}

					if (split.BaseQty > 0m)
					{
						origDocumentSplit = InsertBackorderedSplit(origDocumentGraph, split);

						if (scheduleDemand != null)
						{
							// linking the demand to the back orders if nothing was shipped
							foreach (INItemPlan item in scheduleDemand)
							{
								item.SupplyPlanID = origDocumentSplit.PlanID;
								origDocumentGraph.Caches[typeof(INItemPlan)].MarkUpdated(item);
							}
						}
					}
				}

				return origDocumentSplit;
			}
		}

		protected virtual TOrigDocumentLineSplit CompleteOrigDocumentSplit(TOrigDocumentGraph origDocumentGraph, TOrigDocumentLine line, SOShipLine shline, TOrigDocumentLineSplit origDocumentSplit, INItemPlan origDocumentSplitPlan)
		{
			origDocumentSplit.PlanID = null;
			origDocumentSplit = origDocumentGraph.Caches<TOrigDocumentLineSplit>().Update(origDocumentSplit);

			origDocumentGraph.Caches<INItemPlan>().Delete(origDocumentSplitPlan);

			return origDocumentSplit;
		}

		protected virtual bool ConfirmShipLine(TOrderShipment order, TOrigDocumentLine line, SOShipLine shipline)
		{
			InventoryItem ii = InventoryItem.PK.Find(Base, line.InventoryID);
			bool confirmed = shipline.ShipmentNbr != null && Base1.ConfirmSingleLine(shipline, ii);

			return confirmed;
		}

		protected virtual List<INItemPlan> UpdateAndGetDemand(TOrigDocumentGraph origDocumentGraph, Dictionary<long?, List<INItemPlan>> demand, TOrigDocumentLineSplit origDocumentSplit, SOShipLine shline)
		{
			List<INItemPlan> scheduleDemand = null;
			if (origDocumentSplit.PlanID != null && demand.TryGetValue(origDocumentSplit.PlanID, out scheduleDemand))
			{
				INItemPlan shipPlan =
					PXSelectJoin<INItemPlan,
					InnerJoin<SOShipLineSplit,
						On<SOShipLineSplit.planID, Equal<INItemPlan.planID>>>,
					Where<SOShipLineSplit.shipmentNbr, Equal<Current2<SOShipLine.shipmentNbr>>,
						And<SOShipLineSplit.lineNbr, Equal<Current2<SOShipLine.lineNbr>>>>>.
					SelectSingleBound(Base, new object[] { shline });

				if (shipPlan?.PlanID != null)
				{
					foreach (INItemPlan item in scheduleDemand)
					{
						item.SupplyPlanID = shipPlan.PlanID;
						origDocumentGraph.Caches[typeof(INItemPlan)].MarkUpdated(item, assertError: true);
					}
					demand.Remove(origDocumentSplit.PlanID);
					scheduleDemand = null;
				}
			}

			return scheduleDemand;
		}

		protected virtual Dictionary<long?, List<INItemPlan>> CollectDemandItemPlans(TOrigDocumentGraph origDocumentGraph, TOrderShipment order)
		{
			Dictionary<long?, List<INItemPlan>> demand = new Dictionary<long?, List<INItemPlan>>();

			(var command, var currents) = GetOrigDocumentDemandSplitsWithPlansCommandAndCurrents(order);
			PXView origDocumentSplits = new PXView(origDocumentGraph, true, command);
			foreach (PXResult<TOrigDocumentLineSplit, INItemPlan> res in origDocumentSplits.SelectMultiBound(currents))
			{
				var (split, plan) = res;

				demand.Ensure(split.PlanID, () => new List<INItemPlan>()).Add(plan);
			}

			return demand;
		}

		protected virtual void SaveOrigDocumentGraph(TOrigDocumentGraph origDocumentGraph)
		{
			origDocumentGraph.Save.Press();
		}

		#region Abstract methods
		protected abstract PXResultset<TOrderShipment> GetOrderShipments();

		protected abstract bool ShouldBeProcessed(ConfirmShipmentArgs args);

		protected abstract string GetLineShippingRule(TOrigDocumentLine line, SOShipLine shipline);

		/// <summary>
		/// Returns true if shipped quantity of the line is fully shipped.
		/// </summary>
		protected abstract bool IsFullyShipped(TOrigDocumentLine line);

		protected abstract TOrigDocumentLineSplit InsertBackorderedSplit(TOrigDocumentGraph origDocumentGraph, TOrigDocumentLineSplit split);

		protected abstract TOrigDocumentLineSplit FillBackorderedSplit(TOrigDocumentGraph origDocumentGraph, TOrigDocumentLineSplit origDocumentSplit, TOrigDocumentLineSplit newOrigDocumentSplit);

		protected abstract void ConfirmOrigDocumentLine(TOrigDocumentGraph origDocumentGraph, TOrigDocumentLine line, SOShipLine shipline, ref bool backorderExists);

		/// <summary>
		/// Gets command and current objects bundle that should return original document lines combined with existing related shiplines for specified shipment.<br/>
		/// The command should return set of PXResult&lt;TOrigDocumentLine, SOShipline>.
		/// </summary>
		protected abstract (BqlCommand, object[]) GetOrigDocumentLinesWithShipLinesCommandAndCurrents(TOrigDocumentGraph origDocumentGraph, SOShipment shipment, TOrderShipment order);

		/// <summary>
		/// Gets command and current objects to get original document splits combined with item plans and existing shiplines.<br/>
		/// The command should return set of PXResult&lt;TOrigDocumentLineSplit, INItemPlan, SOShipLine, INSiteStatusByCostCenter>.
		/// </summary>
		protected abstract (BqlCommand, object[]) GetOrigDocumentSchedulesCommandAndCurrents(TOrderShipment order, TOrigDocumentLine line, SOShipLine shipline);

		/// <summary>
		/// Gets command and current objects to get splits of original document combined with item plans.
		/// The command should return set of PXResult&lt;TOrigDocumentLineSplit, INItemPlan>.
		/// </summary>
		protected abstract (BqlCommand, object[]) GetOrigDocumentDemandSplitsWithPlansCommandAndCurrents(TOrderShipment order);

		protected abstract void UpdateOrigDocument(TOrigDocumentGraph origDocumentGraph, SOShipment shipment, TOrderShipment order);
		#endregion
	}
}
