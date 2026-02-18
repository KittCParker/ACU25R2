using System;
using System.Collections.Generic;
using PX.Common;
using PX.Data;

namespace PX.Objects.PO.LandedCosts
{
	public class PurchasePriceVarianceAllocationService : AllocationServiceBase
	{
		public static PurchasePriceVarianceAllocationService Instance
			=> PXContext.GetSlot<PurchasePriceVarianceAllocationService>()
			?? PXContext.SetSlot(CreateInstance<PurchasePriceVarianceAllocationService>());

		public virtual decimal AllocateOverRCTLine(PXGraph graph, List<POReceiptLineAdjustment> result, POReceiptLine aLine, decimal toDistribute, Int32? branchID)
		{
			var allocationItem = new AllocationItem
			{
				LandedCostCode = new LandedCostCode(),
				ReceiptLine = aLine
			};

			allocationItem.LandedCostCode.AllocationMethod = LandedCostAllocationMethod.ByQuantity;

			var rest = AllocateOverRCTLine(graph, result, allocationItem, toDistribute, branchID);

			return rest;
		}
	}
}
