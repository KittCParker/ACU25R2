using System;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POOrderEntryExt;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Manufacturing extension for purchase order entry
	/// </summary>
	public class POOrderEntryAMExtension : PXGraphExtension<POOrderEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
        }

		public class AMProdMatlSplitPlanSyncOnly : IN.GraphExtensions.ItemPlanSyncOnly<INReleaseProcess, AMProdMatlSplit>
		{
			public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
		}

        [PXHidden]
        public PXSelect<AMProdMatlSplit> ProdMatlSplits;
        [PXHidden]
        public PXSelect<AMProdOper> ProdOperRecords;

        /// Overrides <seealso cref="POOrderEntry.Persist"/>
        [PXOverride]
        public void Persist( // TODO: override PrePersist instead
            Action base_Persist)
        {
            ProdDetail.ProcessPOOrder(Base, Base.Document.Current);
            base_Persist();
        }

        //When changing the linetype the default order qty will re-fire which seems silly as the user entered order qty is cleared...
        protected virtual void POLine_OrderQty_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e, PXFieldDefaulting del)
        {
            del?.Invoke(sender, e);

            var row = (POLine)e.Row;
            if (row == null || !IsMfgLineType(row.LineType))
            {
                return;
            }

            // If MFG line type, keep the current value
            e.NewValue = row.OrderQty.GetValueOrDefault();
        }

        public static bool IsMfgLineType(string lineType)
        {
            return !string.IsNullOrWhiteSpace(lineType) &&
                   (lineType == POLineType.GoodsForManufacturing || lineType == POLineType.NonStockForManufacturing);
        }

        [PXDBString(15, IsUnicode = true)]
        [PXDBDefault(typeof(POOrder.orderNbr), DefaultForInsert = false, DefaultForUpdate = false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "PO Nbr.", Enabled = false)]
		protected virtual void _(Events.CacheAttached<AMProdMatlSplit.pOOrderNbr> e) { }

        [PXMergeAttributes(Method = MergeMethod.Merge)]
        [POLineTypeListMfg(typeof(POLine.orderType), typeof(POLine.inventoryID))]
		protected virtual void _(Events.CacheAttached<POLine.lineType> e) { }

        [PXDBString(15, IsUnicode = true)]
        [PXDBDefault(typeof(POOrder.orderNbr), DefaultForInsert = false, DefaultForUpdate = false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "PO Nbr.", Enabled = false)]
		protected virtual void _(Events.CacheAttached<AMProdOper.pOOrderNbr> e) { }

        protected virtual void POLine_RowDeleted(PXCache sender, PXRowDeletedEventArgs e, PXRowDeleted del)
        {
            del?.Invoke(sender, e);

            var row = (POLine)e.Row;

			if (row.LineType != POLineType.GoodsForManufacturing && row.LineType != POLineType.NonStockForManufacturing)
				return;

            foreach (INItemPlan plan in PXSelect<INItemPlan, Where<INItemPlan.supplyPlanID, Equal<Required<INItemPlan.supplyPlanID>>>>.Select(Base, row.PlanID))
            {
                plan.SupplyPlanID = null;
                Base.Caches<INItemPlan>().Update(plan);
            }

            // Delete AMProdMatlSplit References to the line
            foreach (AMProdMatlSplit prodMatlSplit in PXSelect<AMProdMatlSplit,
                Where<AMProdMatlSplit.pOOrderType, Equal<Required<AMProdMatlSplit.pOOrderType>>,
                    And<AMProdMatlSplit.pOOrderNbr, Equal<Required<AMProdMatlSplit.pOOrderNbr>>,
                        And<AMProdMatlSplit.pOLineNbr, Equal<Required<AMProdMatlSplit.pOLineNbr>>
                        >>>>.Select(Base, row.OrderType, row.OrderNbr, row.LineNbr))
            {
                if (prodMatlSplit?.ProdOrdID == null)
                {
                    continue;
                }

                prodMatlSplit.POOrderType = null;
                prodMatlSplit.POOrderNbr = null;
                prodMatlSplit.POLineNbr = null;
                ProdMatlSplits.Cache.Update(prodMatlSplit);
            }
            
            // Delete AMProdOper References to the line
            AMProdOper prodOper = PXSelect<AMProdOper,
                Where<AMProdOper.pOOrderNbr, Equal<Required<AMProdOper.pOOrderNbr>>,
                    And<AMProdOper.pOLineNbr, Equal<Required<AMProdOper.pOLineNbr>>
                >>>.Select(Base, row.OrderNbr, row.LineNbr);

            if(prodOper != null)
            {
                prodOper.POOrderNbr = null;
                prodOper.POLineNbr = null;
                ProdOperRecords.Cache.Update(prodOper);
            }
        }
    }

	public class CreatePOOrdersFromAMDemandExtension : PXGraphExtension<CreatePOOrdersFromDemandsExtension, POOrderEntryAMExtension, POOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		/// Overrides <seealso cref="CreatePOOrdersFromDemandsExtension.FillNewPOLineFromDemand(POLine, POFixedDemand, PODemandSourceInfo)"/>
		[PXOverride]
		public POLine FillNewPOLineFromDemand(POLine poLine, POFixedDemand demand, PODemandSourceInfo demandSource,
			Func<POLine, POFixedDemand, PODemandSourceInfo, POLine> base_FillNewPOLineFromDemand)
		{
			poLine = base_FillNewPOLineFromDemand(poLine, demand, demandSource);

			bool hasCompatiblePlanType = demand.PlanType.IsIn(INPlanConstants.PlanM5, INPlanConstants.PlanM6, INPlanConstants.PlanM9);
			if (hasCompatiblePlanType)
				poLine.LineType = POLineType.GoodsForManufacturing;

			if (demand.PlanType == INPlanConstants.PlanM9)
				poLine.RequestedDate = demand.RequestedDate;

			AMProdMatlSplit lineDemandLastSplit = null;
			if (poLine.LineType == POLineType.GoodsForManufacturing || demand?.PlanID == null || hasCompatiblePlanType)
			{
				lineDemandLastSplit =
					SelectFrom<AMProdMatlSplit>.
					Where<AMProdMatlSplit.planID.IsEqual<@P.AsLong>>.
					View.Select(Base, demand.PlanID);
			}

			if (poLine.LineType == POLineType.GoodsForManufacturing)
			{
				InventoryItem inventoryItem = InventoryItem.PK.Find(Base, poLine.InventoryID);

				if (inventoryItem?.StkItem == false)
				{
					poLine.LineType = POLineType.NonStockForManufacturing;
				}

				if (!string.IsNullOrWhiteSpace(lineDemandLastSplit?.ProdOrdID) &&
					!PM.ProjectDefaultAttribute.IsNonProject(lineDemandLastSplit?.ProjectID))
				{
					AMProdItem prodItem = AMProdItem.PK.Find(Base, lineDemandLastSplit.OrderType, lineDemandLastSplit.ProdOrdID);
					if (prodItem.UpdateProject.GetValueOrDefault())
					{
						poLine.ProjectID = prodItem.ProjectID;
						poLine.TaskID = prodItem.TaskID;
						poLine.CostCenterID = lineDemandLastSplit.CostCenterID;
						poLine.CostCodeID = prodItem.CostCodeID;
					}
				}
			}

			if (demand?.PlanID != null && hasCompatiblePlanType)
			{
				FillLineDemandLastSplit = lineDemandLastSplit;
				//THE PROBLEM WE HAVE HERE... dest is not inserted yet so no row number is worthless. Continue in POLine_RowInserted...
			}

			return poLine;
		}

		// Saving the Last fixed demand entry for row inserted. This is used from the POCreate process.
		protected AMProdMatlSplit FillLineDemandLastSplit;

		protected virtual void _(Events.RowInserted<POLine> e, PXRowInserted interceptedHandlers)
		{
			interceptedHandlers?.Invoke(e.Cache, e.Args);

			if (string.IsNullOrWhiteSpace(FillLineDemandLastSplit?.ProdOrdID))
			{
				return;
			}

			var prodMatlSplit = Base1.ProdMatlSplits.Cache.LocateElseCopy(FillLineDemandLastSplit);
			FillLineDemandLastSplit = null;

			if (string.IsNullOrWhiteSpace(prodMatlSplit?.ProdOrdID))
			{
				return;
			}

			var row = (POLine)e.Row;
			if (row?.LineNbr == null)
			{
				return;
			}

			prodMatlSplit.POOrderNbr = row.OrderNbr;
			prodMatlSplit.POOrderType = row.OrderType;
			prodMatlSplit.POLineNbr = row.LineNbr;
			prodMatlSplit.POCreate = true;
			prodMatlSplit.VendorID = row.VendorID;
			prodMatlSplit.RefNoteID = Base?.Document?.Current?.NoteID;
			prodMatlSplit = Base1.ProdMatlSplits.Update(prodMatlSplit);

			if (prodMatlSplit?.ProdOrdID == null)
			{
				return;
			}

			//Make sure new created Order Nbr set in prod matl split
			PXDBDefaultAttribute.SetDefaultForUpdate<AMProdMatlSplit.pOOrderNbr>(Base1.ProdMatlSplits.Cache, prodMatlSplit, true);

			var prodOper = Base1.ProdOperRecords.Cache.LocateElseCopy(AMProdOper.PK.Find(Base, prodMatlSplit.OrderType, prodMatlSplit.ProdOrdID, prodMatlSplit.OperationID));

			if (prodOper == null || prodOper.POOrderNbr != null || prodOper.POLineNbr != null)
			{
				return;
			}

			prodOper.POOrderNbr = row.OrderNbr;
			prodOper.POLineNbr = row.LineNbr;
			prodOper = Base1.ProdOperRecords.Update(prodOper);

			//Make sure new created Order Nbr set in prod oper
			PXDBDefaultAttribute.SetDefaultForUpdate<AMProdOper.pOOrderNbr>(Base1.ProdOperRecords.Cache, prodOper, true);
		}
	}
}
