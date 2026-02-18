using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.AM.GraphExtensions {
    public class AMProdOrderViewExt<TGraph> : PXGraphExtension<TGraph>  where TGraph : PXGraph {

        /// <summary>
        /// Calculate Lack Of Materials For an Order
        /// </summary>
		public virtual bool? CalculateLackOfMaterialsSign(SchedulerProductionOrder schedulerProductionOrder)
		{
			var prodOpers = SelectFrom<AMProdOper>
				.Where<AMProdOper.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdOper.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>.View.Select(Base, schedulerProductionOrder.OrderType, schedulerProductionOrder.ProdOrdID);
			bool lackOfMaterials = false;
			foreach(AMProdOper oper in prodOpers)
			{
				lackOfMaterials |= CalculateLackOfMaterialsSign(schedulerProductionOrder.OrderType, schedulerProductionOrder.ProdOrdID, oper.OperationID, schedulerProductionOrder.Function).GetValueOrDefault();
			}
			return lackOfMaterials;
		}

        /// <summary>
        /// Calculate Lack Of Materials For an Operation
        /// </summary>
		public virtual bool? CalculateLackOfMaterialsSign(AMProdOper prodOrder, AMProdItem amProdItem)
        {
            return CalculateLackOfMaterialsSign(amProdItem.OrderType, amProdItem.ProdOrdID, prodOrder.OperationID, amProdItem.Function);
        }

        /// <summary>
        /// Calculate Lack Of Materials For an Operation
        /// </summary>
		public virtual bool? CalculateLackOfMaterialsSign(string orderType, string prodOrdID, int? operationID, int? function)
		{
			// Note: see original algorithm in CriticalMaterialsInq.BuildSelectedProdMatl. When any QtyShort > 0 then LackOfMaterials=true for current prodOrder

            List<AMProdMatl> prevMatlList = new List<AMProdMatl>();

            foreach (PXResult<AMProdMatl> record in
                SelectFrom<AMProdMatl>
                    .InnerJoin<INSiteStatusByCostCenter>.On<AMProdMatl.inventoryID.IsEqual<INSiteStatusByCostCenter.inventoryID>
                        .And<AMProdMatl.subItemID.IsEqual<INSiteStatusByCostCenter.subItemID>>
                        .And<AMProdMatl.siteID.IsEqual<INSiteStatusByCostCenter.siteID>>
						.And<INSiteStatusByCostCenter.costCenterID.IsEqual<AMProdMatl.costCenterID>>>
                    .Where<AMProdMatl.orderType.IsEqual<@P.AsString.Fixed.ASCII>
                        .And<AMProdMatl.prodOrdID.IsEqual<@AMP.AsUnicodeString>>
                        .And<AMProdMatl.operationID.IsEqual<@P.AsInt>>>
                    .View.Select(Base, orderType, prodOrdID, operationID))
            {
                var amProdMatl = record.GetItem<AMProdMatl>();
                var inSiteStatus = record.GetItem<INSiteStatusByCostCenter>();

                if (amProdMatl.IsStockItem.GetValueOrDefault() && !amProdMatl.IsByproduct.GetValueOrDefault() && amProdMatl.SubcontractSource != AMSubcontractSource.VendorSupplied)
                {
					var multiplier = function == OrderTypeFunction.Disassemble ? -1 : 1;
                    var uomConversion = amProdMatl.BaseTotalQtyRequired.GetValueOrDefault() == 0m
                        ? 1m
                        : amProdMatl.TotalQtyRequired.GetValueOrDefault() / amProdMatl.BaseTotalQtyRequired.GetValueOrDefault();
                    decimal? qtyRemaining = amProdMatl.QtyRemaining.GetValueOrDefault() * multiplier;
                    decimal qtyOnHand = (inSiteStatus?.QtyOnHand ?? 0m) * uomConversion;
                    var previousQty = GetPreviousMaterialQty(prevMatlList, amProdMatl.InventoryID, amProdMatl.SiteID, amProdMatl.SubItemID);
                    // Need to account for negative qty on hand
                    var adjustedQtyOnHand = Math.Max(qtyOnHand - previousQty, 0m);
                    if (adjustedQtyOnHand < qtyRemaining.GetValueOrDefault() && qtyRemaining.GetValueOrDefault() > 0)
                    {
                        return true;
                    }
                }

                prevMatlList.Add(amProdMatl);
            }

            return false;
		}

        /// <summary>
        /// Get Previous Matl Qty from a list of previous materials
        /// </summary>
		public virtual decimal GetPreviousMaterialQty(List<AMProdMatl> prevMatlList, int? inventoryId, int? siteId, int? subItemId)
        {
            var subItemEnabled = PXAccess.FeatureInstalled<FeaturesSet.subItem>();
            return prevMatlList
                .Where(prodMatl => prodMatl.InventoryID == inventoryId && prodMatl.SiteID == siteId && (prodMatl.SubItemID == subItemId || !subItemEnabled))
                .Sum(prodMatl => prodMatl.Qty.GetValueOrDefault());
        }
	
		/// <summary>
		/// Toggle Islate/On Time/Early icon/messages in the Gantt chart
		/// </summary>
		public virtual void ToggleProductionDueDateIcons(SchedulerProductionOrder order) 
		{
			if(order == null) return;

			order.IsLate = false;
			order.IsOnTime = false;
			order.IsEarly = false;
			if(order.RequestedOn == null || order.EndDate == null) return;

			int dueDateDiff = (int)order.EndDate.Value.Date.Subtract(order.RequestedOn.Value.Date).TotalDays;
			order.IsLate = dueDateDiff > 0;
			order.IsOnTime = dueDateDiff == 0;
			order.IsEarly = dueDateDiff < 0;

			
			string shippingDescr = "";
			if(order.IsLate == true) shippingDescr = Messages.GetLocal(Messages.ProductionSchdBoardShippingLate, dueDateDiff);
			else if(order.IsEarly == true) shippingDescr = Messages.GetLocal(Messages.ProductionSchdBoardShippingEarly, Math.Abs(dueDateDiff));
			else shippingDescr = Messages.GetLocal(Messages.ProductionSchdBoardShippingOnTime);

			order.ShippingDescr = shippingDescr;
		}
	}

}
