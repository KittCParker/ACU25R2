using System.Collections.Generic;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Linq;
using PX.Objects.AM.Attributes;
using PX.Common;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.SO;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.IN.Services;
using PX.Objects.AM.Accumulator;
using PX.Objects.Common;
using PX.Objects.CM;

namespace PX.Objects.AM.GraphExtensions
{
    public class INReleaseProcessAMExtension : PXGraphExtension<INReleaseProcess.SO2POSync, INReleaseProcess>
    {
        public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturing>();

		public PXSelect<AMProdItemSplit> ProdItemSplits;
        public PXSelect<AMProdMatlSplit> ProdMatlSplits;
		public PXSelect<AMBatch> AMDocument;
		public PXSelect<AMMTran> AMTransactions;
		public PXSelect<AMMTranSplit> AMTransactionSplits;
		public PXSelect<AMBatchCost> AMBatchCosts;
		public PXSelect<AMTranCost> AMTransactionCosts;
		public PXSelect<AMProdEvnt> ProdEvents;
		public PXSelect<AMProdMatl> ProdMatls;
		public PXSelect<AMProdMatlLotSerial> MatlLotSerialRecs;
		public SelectFrom<AMClockTran>.View ClockTranRecs;

		public PXSetupOptional<AMPSetup> ProdSetup;

		// ACCUMULATOR VIEWS
		public PXSelect<ProdItemUpdate> ProdItemAccumulator;
		public PXSelect<ProdTotalUpdate> ProdTotalAccumulator;
		public PXSelect<ProdOperUpdate> ProdOperAccumulator;
		public PXSelect<ProdOvhdUpdate> ProdOvhdAccumulator;
		public PXSelect<ProdToolUpdate> ProdToolAccumulator;
		public PXSelect<ToolMstUpdate> ToolMstAccumulator;
		public PXSelect<ToolMstCurySettingsUpdate> ToolMstCurySettingsAccumulator;

		#region CACHE ATTACHED

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMProdMatl.qtyRoundUp, Equal<True>>,
				MathCeiling<Switch<Case<Where<AMProdMatl.batchSize, Equal<decimal0>>, Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>>,
					Mult<Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>, Div<AMProdMatl.baseOperTotalQty, AMProdMatl.batchSize>>>>>,
				Switch<Case<Where<AMProdMatl.batchSize, Equal<decimal0>>, Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>>,
					Mult<Mult<AMProdMatl.qtyReq, Add<decimal1, AMProdMatl.scrapFactor>>, Div<AMProdMatl.baseOperTotalQty, AMProdMatl.batchSize>>>>))]
		protected virtual void _(Events.CacheAttached<AMProdMatl.totalQtyRequired> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(PXDBDefaultAttribute))]
		[PXDefault]
		protected virtual void _(Events.CacheAttached<AMProdEvnt.orderType> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(PXDBDefaultAttribute))]
		[PXRemoveBaseAttribute(typeof(PXParentAttribute))]
		[PXDefault]
		protected virtual void _(Events.CacheAttached<AMProdEvnt.prodOrdID> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(PXLineNbrAttribute))]
		protected virtual void _(Events.CacheAttached<AMProdEvnt.lineNbr> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.setupTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.runUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.machineUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.queueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.finishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.moveTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.planMachineTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.actualMachineTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.setupTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.runUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.machineUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.queueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.finishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.moveTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultQueueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultFinishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultMoveTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(PXLineNbrAttribute))]
		protected virtual void _(Events.CacheAttached<AMProdMatl.lineNbr> e) { }

		[OperationIDField]
		protected virtual void _(Events.CacheAttached<AMMTran.operationID> e) { }

		[PXDefault(typeof(AMPSetup.defaultOrderType), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<AMMTran.orderType> e) { }

		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<AMMTran.prodOrdID> e) { }

		[Inventory]
		protected virtual void _(Events.CacheAttached<AMMTran.inventoryID> e) { }

		[SiteAvail(typeof(AMMTran.inventoryID), typeof(AMMTran.subItemID), typeof(CostCenter.freeStock))]
		protected virtual void _(Events.CacheAttached<AMMTran.siteID> e) { }

		[INUnit(typeof(AMMTran.inventoryID))]
		protected virtual void _(Events.CacheAttached<AMMTran.uOM> e) { }

		#endregion

		public Lazy<AMReleaseProcess2> AMReleaseProcess2Graph = new Lazy<AMReleaseProcess2>(() =>
		{
			var graph = PXGraph.CreateInstance<AMReleaseProcess2>();
			return graph;
		});

		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride]
		public void Persist(
			Action base_Persist)
		{
			var prodItemUpdateCache = ProdItemAccumulator.Cache.Cached.RowCast<ProdItemUpdate>()
				.Where(r => ProdItemAccumulator.Cache.GetStatus(r).IsIn(PXEntryStatus.Inserted, PXEntryStatus.Updated)).ToList();

			var prodOperUpdateCache = ProdOperAccumulator.Cache.Cached.RowCast<ProdOperUpdate>()
				.Where(r => ProdOperAccumulator.Cache.GetStatus(r).IsIn(PXEntryStatus.Inserted, PXEntryStatus.Updated)).ToList();

			base_Persist();

			ProductionOperationStatusUpdate(prodOperUpdateCache);
			ProductionOrderStatusUpdate(prodItemUpdateCache);
		}

		#region Production Status Update
		protected virtual bool ProductionOperationStatusUpdate(List<ProdOperUpdate> prodOperUpdates)
		{
			if (prodOperUpdates == null || prodOperUpdates.Count == 0) return false;

			var qtyCompleteField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdOper.QtyComplete));
			var qtyScrappedField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdOper.QtyScrapped));
			var totalQtyField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdOper.TotalQty));
			var fieldsNotZero = BuildFieldNotZeroExpression(new[]
			{
				nameof(AMProdOper.BaseMaterialQty),
				nameof(AMProdOper.QtyComplete),
				nameof(AMProdOper.QtyScrapped),
				nameof(AMProdOper.ActualLabor),
				nameof(AMProdOper.ActualMachine),
				nameof(AMProdOper.ActualMaterial),
				nameof(AMProdOper.ActualSubcontract),
				nameof(AMProdOper.ActualTool),
				nameof(AMProdOper.ActualFixedOverhead),
				nameof(AMProdOper.ActualVariableOverhead),
				nameof(AMProdOper.WIPAdjustment),
				nameof(AMProdOper.WIPComp),
				nameof(AMProdOper.ScrapAmount)
			});
			var directExpressionOper = new System.Text.StringBuilder();
			directExpressionOper.Append($"(CASE WHEN ({qtyCompleteField} + {qtyScrappedField} >= {totalQtyField}) THEN '{ProductionOrderStatus.Completed}'");
			directExpressionOper.Append($" WHEN ({fieldsNotZero}) THEN '{ProductionOrderStatus.InProcess}'");
			directExpressionOper.Append($" ELSE '{ProductionOrderStatus.Released}' END)");

			var fieldAssigns = new List<PXDataFieldAssign>
			{
				new PXDataFieldAssign<AMProdOper.statusID>(PXDbType.DirectExpression, directExpressionOper.ToString())
			};
			return ProductionOperationStatusUpdate(fieldAssigns, BuildProdOperDataFieldRestrict(prodOperUpdates));
		}

		protected virtual bool ProductionOperationStatusUpdate(List<PXDataFieldAssign> fieldAssigns, List<PXDataFieldRestrict> fieldRestricts)
		{
			if (fieldAssigns == null || fieldRestricts == null) return false;

			var dataFieldParams = new List<PXDataFieldParam>();
			dataFieldParams.AddRange(fieldAssigns);
			dataFieldParams.AddRange(fieldRestricts);
			return PXDatabase.Update<AMProdOper>(dataFieldParams.ToArray());
		}

		protected virtual bool ProductionOrderStatusUpdate(List<ProdItemUpdate> prodItemUpdates)
		{
			if (prodItemUpdates == null || prodItemUpdates.Count == 0) return false;

			var qtyCompleteField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdOper.QtyComplete));
			var qtyScrapField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdItem.QtyScrapped));
			var lockedField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdItem.Locked));
			var closedField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdItem.Closed));
			var statusIDField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdItem.StatusID));
			var includeScrap = ProdSetup.Current?.InclScrap == true;
			var qtyToProdField = Base.SqlDialect.quoteDbIdentifier(nameof(AMProdItem.QtytoProd));
			var qtyEvalString = includeScrap ? $"({qtyCompleteField} + {qtyScrapField}) >= {qtyToProdField}" : $"{qtyCompleteField} >= {qtyToProdField}";
			var directExpressionItemStatus = $"(CASE WHEN {lockedField} = 1 THEN {statusIDField} WHEN {closedField} = 1 THEN {statusIDField} WHEN {qtyEvalString} THEN '{ProductionOrderStatus.Completed}' ELSE '{ProductionOrderStatus.InProcess}' END)";
			var directExpressionItemCompleted = $"(CASE WHEN {lockedField} = 1 THEN 1 WHEN {qtyEvalString} THEN 1 ELSE {closedField} END)";

			var fieldAssigns = new List<PXDataFieldAssign>
			{
				new PXDataFieldAssign<AMProdItem.statusID>(PXDbType.DirectExpression, directExpressionItemStatus),
				new PXDataFieldAssign<AMProdItem.completed>(PXDbType.DirectExpression, directExpressionItemCompleted)
			};
			return ProductionOrderStatusUpdate(fieldAssigns, BuildProdItemDataFieldRestrict(prodItemUpdates));
		}

		protected virtual bool ProductionOrderStatusUpdate(List<PXDataFieldAssign> fieldAssigns, List<PXDataFieldRestrict> fieldRestricts)
		{
			if (fieldAssigns == null || fieldRestricts == null) return false;

			var dataFieldParams = new List<PXDataFieldParam>();
			dataFieldParams.AddRange(fieldAssigns);
			dataFieldParams.AddRange(fieldRestricts);
			return PXDatabase.Update<AMProdItem>(dataFieldParams.ToArray());
		}

		protected virtual List<PXDataFieldRestrict> BuildProdItemDataFieldRestrict(List<ProdItemUpdate> prodOrders)
		{
			var dataFieldRestricts = new List<PXDataFieldRestrict>();
			foreach (var prodOrder in prodOrders)
			{
				dataFieldRestricts.Add(new PXDataFieldRestrict<AMProdItem.orderType>(prodOrder.OrderType) { OpenBrackets = 1, OrOperator = true });
				dataFieldRestricts.Add(new PXDataFieldRestrict<AMProdItem.prodOrdID>(prodOrder.ProdOrdID) { CloseBrackets = 1 });
			}
			return dataFieldRestricts;
		}

		protected virtual List<PXDataFieldRestrict> BuildProdOperDataFieldRestrict(List<ProdOperUpdate> prodOpers)
		{
			var dataFieldRestricts = new List<PXDataFieldRestrict>();
			foreach (ProdOperUpdate prodOrder in prodOpers
				.GroupBy(g => new { g.OrderType, g.ProdOrdID })
				.Select(s => s.First())
				)
			{
				var operationIDs = prodOpers.Where(r => r.OrderType == prodOrder.OrderType && r.ProdOrdID == prodOrder.ProdOrdID).Select(s => s.OperationID).ToArray();
				dataFieldRestricts.Add(new PXDataFieldRestrict<AMProdOper.orderType>(prodOrder.OrderType) { OpenBrackets = 1, OrOperator = true });
				dataFieldRestricts.Add(new PXDataFieldRestrict<AMProdOper.prodOrdID>(prodOrder.ProdOrdID));

				for (int i = 0; i < operationIDs.Length; i++)
				{
					var fieldRestrict = new PXDataFieldRestrict<AMProdOper.operationID>(operationIDs[i]);
					if (i == 0)
					{
						if (operationIDs.Length == 1)
						{
							fieldRestrict.CloseBrackets = 1;
						}
						else
						{
							fieldRestrict.OpenBrackets = 1;
						}

						dataFieldRestricts.Add(fieldRestrict);
						continue;
					}

					fieldRestrict.OrOperator = true;
					if (i == operationIDs.Length - 1)
					{
						fieldRestrict.CloseBrackets = 2;
					}
					dataFieldRestricts.Add(fieldRestrict);
				}
			}
			return dataFieldRestricts;
		}

		protected virtual string BuildFieldNotZeroExpression(string[] fieldNames)
		{
			var expression = new System.Text.StringBuilder();
			for (int i = 0; i < fieldNames.Length; i++)
			{
				var fieldName = fieldNames[i];
				if (i == 0)
				{
					expression.Append($"{Base.SqlDialect.quoteDbIdentifier(fieldName)} <> 0");
					continue;
				}

				expression.Append($" OR {Base.SqlDialect.quoteDbIdentifier(fieldName)} <> 0");
			}
			return expression.ToString();
		}
		#endregion

		protected virtual void _(Events.RowInserted<INItemSite> e)
        {
            INItemSite inItemSite = e.Row;
            if (inItemSite == null || !inItemSite.InventoryID.HasValue || !inItemSite.SiteID.HasValue)
            {
                return;
            }

            InventoryItem inventoryItem = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(Base, inItemSite.InventoryID);

            if (inventoryItem != null)
            {
                AM.InventoryHelper.DefaultItemSiteManufacturing(Base, inventoryItem, inItemSite);
                Base.initemsite.Cache.IsDirty = true;
            }
        }

        public delegate void ProcessLinkedAllocationDelegate(List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> list, string poReceiptType, string poReceiptNbr);

        /// Overrides <seealso cref="INReleaseProcess.ProcessLinkedAllocation(List{PXResult{INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand}}, string, string)"/>
        [PXOverride]
        public void ProcessLinkedAllocation(List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> list, string poReceiptType, string poReceiptNbr,
            ProcessLinkedAllocationDelegate base_ProcessLinkedAllocation) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            var remainingList = ProcessMaterialAllocation(list, poReceiptType, poReceiptNbr);
            // We will process the list for those entries related to production material. All others will be returned as passed to the base call.
            //  Note: this includes production move (receipt) linked to sales order. The base call works for us to update the allocation records.
            base_ProcessLinkedAllocation(remainingList, poReceiptType, poReceiptNbr);

            UpdateSalesOrderLines(remainingList);
        }

        /// <summary>
        /// After base ProcessLinkedAllocation we need to update the sales orders further for production
        /// </summary>
        /// <param name="list"></param>
        protected virtual void UpdateSalesOrderLines(List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> list)
        {
            UpdateAllocatedSalesLines(list);
            UpdateParentSalesLine(list);
        }

        private void UpdateParentSalesLine(List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> list)
        {
            if (list == null || list.Count < 1 || (Base.Caches<SOLineSplit>()?.Inserted?.Count() ?? 0) == 0)
            {
                return;
            }

			Common.Cache.AddCacheView<AMProdItem>(Base);
			var prodItemCache = Base.Caches[typeof(AMProdItem)];

            // Updated should be the parent line where we need to syne the INItemPlan changes as the base call from Acumatica only updates the plan but not the solinesplit
            foreach (SOLineSplit soLineUpdated in Base.Caches<SOLineSplit>().Updated)
            {
                if (soLineUpdated?.PlanID == null)
                {
                    continue;
                }
                var inItemPlan = LocateItemPlan(soLineUpdated, list);
                if (inItemPlan?.PlanID == null || inItemPlan.PlanType != INPlanConstants.PlanM8 || inItemPlan.PlanQty > 0)
                {
                    continue;
                }

				var demandPlanID = inItemPlan.PlanID;
                        Base.Caches<INItemPlan>().Delete(inItemPlan);

				var prodItem = prodItemCache.LocateElse((AMProdItem)SelectFrom<AMProdItem>.Where<AMProdItem.demandPlanID.IsEqual<@P.AsLong>>.View.Select(Base, demandPlanID));
				if(prodItem != null)
				{
					prodItem.DemandPlanID = null;
					prodItemCache.Update(prodItem);
				}

				soLineUpdated.Completed = true;
				soLineUpdated.PlanID = null;
                Base.Caches<SOLineSplit>().Update(soLineUpdated);
            }
        }

        private void UpdateAllocatedSalesLines(List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> list)
        {
            if (list == null || list.Count < 1 || (Base.Caches<SOLineSplit>()?.Inserted?.Count() ?? 0) == 0)
            {
                return;
            }

            // Inserted should be the child allocation records
            foreach (SOLineSplit soLineInserted in Base.Caches<SOLineSplit>().Inserted)
            {
                if (soLineInserted?.PlanID == null || soLineInserted.RefNoteID != null)
                {
                    continue;
                }

                var parentSplit = (SOLineSplit)Base.Caches<SOLineSplit>().Locate(
                    new SOLineSplit
                    {
                        OrderType = soLineInserted.OrderType,
                        OrderNbr = soLineInserted.OrderNbr,
                        LineNbr = soLineInserted.LineNbr,
                        SplitLineNbr = soLineInserted.ParentSplitLineNbr
                    });

                if (parentSplit?.PlanID == null)
                {
                    continue;
                }

                var parentItemPlan = LocateItemPlan(parentSplit, list);
                if (parentItemPlan?.PlanID == null || parentItemPlan.PlanType != INPlanConstants.PlanM8)
                {
                    continue;
                }

                var inItemPlan = LocateItemPlan(soLineInserted, list);
                if (inItemPlan?.PlanID == null)
                {
                    continue;
                }

				if (!inItemPlan.RefEntityType.Equals(typeof(AMBatch).FullName))
				{
					continue;
				}

                soLineInserted.AMProdCreate = false;
                var soLineInsertedExt = soLineInserted.GetExtension<SOLineSplitExt>();
                if(soLineInsertedExt != null)
                {
                    soLineInsertedExt.AMOrderType = null;
                    soLineInsertedExt.AMProdOrdID = null;
                    soLineInsertedExt.AMProdQtyComplete = 0m;
                    soLineInsertedExt.AMProdBaseQtyComplete = 0m;
                    soLineInsertedExt.AMProdStatusID = ProductionOrderStatus.Completed; // using for status for other logic
                }

                // Setting AMBatch references
                soLineInserted.RefNoteID = inItemPlan.RefNoteID;

                //if the prod order was over completed, reduce the split qty to what was required
                if (soLineInserted.Qty > soLineInserted.UnreceivedQty)
                {
                    soLineInserted.Qty = soLineInserted.UnreceivedQty;
                    inItemPlan.PlanQty = soLineInserted.UnreceivedQty;
                }

                if (Base.Caches<SOLineSplit>().Update(soLineInserted) == null)
                {
                    continue;
                }

                // Need the plan record to show the SOOrder NoteID to correctly create the shipment and open the order from allocation details
                inItemPlan.RefNoteID = parentItemPlan.RefNoteID;
                inItemPlan.RefEntityType = parentItemPlan.RefEntityType;
                // PO allocation process doesn't list the customer but the parent line does so why not list it?
                inItemPlan.BAccountID = parentItemPlan.BAccountID;
                Base.Caches<INItemPlan>().Update(inItemPlan);
            }
        }

        protected INItemPlan LocateItemPlan(SOLineSplit soLineSplit, List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> list)
        {
            if(soLineSplit?.PlanID == null)
            {
                return null;
            }

            var locatedItemPlan = (INItemPlan)Base.Caches<INItemPlan>().Locate(new INItemPlan
            {
                PlanID = soLineSplit.PlanID
            });

            if(locatedItemPlan?.PlanID != null)
            {
                return locatedItemPlan;
            }

            if (list != null)
            {
                foreach (PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand> result in list)
                {
                    var itemPlan = (INItemPlan)result;
                    var demandItemPlan = (INItemPlanDemand)result;

                    if (itemPlan?.PlanID == soLineSplit.PlanID)
                    {
                        return itemPlan;
                    }

                    if (demandItemPlan?.PlanID == soLineSplit.PlanID)
                    {
                        return demandItemPlan;
                    }
                } 
            }

            return PXSelect<INItemPlan,
                    Where<INItemPlan.planID, Equal<Required<INItemPlan.planID>>>>
                .Select(Base, soLineSplit.PlanID);
        }

        protected virtual List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> ProcessMaterialAllocation(List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>> list, string poReceiptType, string poReceiptNbr)
        {
            var processList = new List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>>();
            if (list == null)
            {
                return null;
            }

            var unprocessedList = new List<PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand>>();
            foreach (PXResult<INItemPlan, INTranSplit, INTran, INPlanType, INItemPlanDemand> result in list)
            {
                var demandPlanItem = (INItemPlanDemand) result;
                var origPlanItem = (INItemPlan)result;
#if DEBUG
                AMDebug.TraceWriteMethodName($"PlanID = {((INItemPlan)result)?.PlanID}; PlanType = {((INItemPlan)result)?.PlanType}; INTranSplit Keys = {((INTranSplit)result)?.DocType}:{((INTranSplit)result)?.RefNbr}:{((INTranSplit)result)?.LineNbr}:{((INTranSplit)result)?.SplitLineNbr}; Demand PlanID = {demandPlanItem?.PlanID}; Demand PlanType = {demandPlanItem?.PlanType}");
#endif
                if (IsMaterialPlanType(demandPlanItem?.PlanType) || IsMaterialPlanType(origPlanItem?.PlanType))
                {
                    processList.Add(result);

                    //Process as linked to production material
                    continue;
                }

                // return to process in base acumatica, unless the siteid changed on the production order
				if(demandPlanItem?.PlanType != INPlanConstants.PlanM8 ||
					(demandPlanItem?.PlanType == INPlanConstants.PlanM8 && demandPlanItem?.SiteID == origPlanItem?.SiteID))
                unprocessedList.Add(result);
            }

            ProdDetail.ProcessPOReceipt(Base, processList, poReceiptType, poReceiptNbr);

            return unprocessedList;
        }

        private bool IsMaterialPlanType(string planType)
        {
            return !string.IsNullOrWhiteSpace(planType)
                   && (planType == INPlanConstants.PlanM5 ||
                       planType == INPlanConstants.PlanM6 ||
                       planType == INPlanConstants.PlanM9 ||
                       planType == INPlanConstants.PlanMA);
        }

        /// Overrides <seealso cref="INReleaseProcess.WriteGLCosts(JournalEntry, INTranCost, InventoryAccountServiceParams, ReasonCode, INLocation)"/>
        [PXOverride]
        public void WriteGLCosts(JournalEntry je, INTranCost trancost, InventoryAccountServiceParams inventoryParams, ReasonCode reasoncode, INLocation location,
            Action<JournalEntry, INTranCost, InventoryAccountServiceParams, ReasonCode, INLocation> base_WriteGLCosts)
        {
            base_WriteGLCosts(je, trancost, inventoryParams, reasoncode, location);

            var intran = inventoryParams.INTran;
            INTranExt inTranExt = intran?.GetExtension<INTranExt>();
            if (!ProjectHelper.IsProjectFeatureEnabled() || inTranExt?.AMProdOrdID == null || intran.DocType != INDocType.Issue)
            {
                return;
            }

            AMProdItem amproditem = PXSelect<AMProdItem, Where<AMProdItem.orderType, Equal<Required<AMProdItem.prodOrdID>>,
                And<AMProdItem.prodOrdID, Equal<Required<AMProdItem.prodOrdID>>>>>.Select(Base, inTranExt.AMOrderType, inTranExt.AMProdOrdID);

            if(amproditem != null && amproditem.ProjectID != null && amproditem.UpdateProject == true)
            {
                GLTran matlInvtran = je.GLTranModuleBatNbr.Select().FirstTableItems.FirstOrDefault(x =>
                    x.AccountID == intran.InvtAcctID
                    && x.InventoryID == intran.InventoryID && x.ProjectID != ProjectDefaultAttribute.NonProject());
                if (matlInvtran == null)
                {
                    return;
                }

                matlInvtran.ProjectID = ProjectDefaultAttribute.NonProject();
                matlInvtran.TaskID = null;
                matlInvtran.CostCodeID = null;
                je.GLTranModuleBatNbr.Update(matlInvtran);
            }
        }

		public delegate void ReleaseDocProcDelegate(JournalEntry je, INRegister doc, bool releaseFromHold);

		/// Overrides <seealso cref="INReleaseProcess.ReleaseDocProc(JournalEntry, INRegister, bool)"/>
		[PXOverride]
		public void ReleaseDocProc(JournalEntry je, INRegister doc, bool releaseFromHold,
			ReleaseDocProcDelegate base_ReleaseDocProc) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (IsMFGDoc(doc))
			{
				int retryCnt = 3;
				while (true)
				{
					try
					{
						CacheProductionData(doc);
						base_ReleaseDocProc(je, doc, releaseFromHold);
						return;
					}
					catch (PXLockViolationException lve)
					{
						if (retryCnt-- < 0)
						{
							throw;
						}

						if (lve.Table == typeof(AMProdEvnt))
						{
							var preserveProdItemUpdates = PreserveCorrectedProdEvntLineCounters();
							if (preserveProdItemUpdates == null || preserveProdItemUpdates.Count == 0)
							{
								throw;
							}
							Base.Clear();
							foreach (var prodItemUpdate in preserveProdItemUpdates)
							{
								// Saves line cntr value to for next attempt with corrected event keys
								ProdItemAccumulator.Insert(prodItemUpdate);
							}
						}
						else
						{
							Base.Clear();
						}
					}
				}
			}

			base_ReleaseDocProc(je, doc, releaseFromHold);
		}

		protected virtual List<ProdItemUpdate> PreserveCorrectedProdEvntLineCounters()
		{
			var preserveProdItems = new List<ProdItemUpdate>();
			var graphExt = Base.GetExtension<ProductionOrderBaseINReleaseProcess>();
			if (graphExt == null)
			{
				return preserveProdItems;
			}

			foreach (AMProdEvnt eventByOrder in Base.Caches<AMProdEvnt>().Inserted.RowCast<AMProdEvnt>()
					.GroupBy(g => new { g.OrderType, g.ProdOrdID })
					.Select(s => s.First()))
			{
				var maxLineCntr = graphExt.GetMaxProdEvntLineCounter(eventByOrder);
				if (maxLineCntr == 0) { continue; }

				preserveProdItems.Add(new ProdItemUpdate { OrderType = eventByOrder.OrderType, ProdOrdID = eventByOrder.ProdOrdID, LineCntrEvnt = maxLineCntr + 1 });
			}
			return preserveProdItems;
		}

		protected virtual void CacheProductionData(INRegister doc)
		{
			var docExt = PXCache<INRegister>.GetExtension<INRegisterExt>(doc);
			if (AMBatchCosts.Current == null)
			{
				var batch = (AMBatchCost)SelectFrom<AMBatchCost>
					.Where<AMBatchCost.origDocType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMBatchCost.origBatNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(Base, docExt?.AMDocType, docExt?.AMBatNbr);
				AMBatchCosts.Cache.Hold(batch);
				AMBatchCosts.Current = batch;
			}

			var MFGBatches = SelectFrom<AMBatch>
				.Where<AMBatch.docType.IsNotEqual<AMDocType.prodCost>
						.And<Brackets<Brackets<AMBatch.origDocType.IsEqual<@P.AsString.Fixed.ASCII>
							.And<AMBatch.origBatNbr.IsEqual<@AMP.AsUnicodeString>>>
						.Or<Brackets<AMBatch.docType.IsEqual<@P.AsString.Fixed.ASCII>
							.And<AMBatch.batNbr.IsEqual<@AMP.AsUnicodeString>>>>>>>
					.View.Select(Base, docExt?.AMDocType, docExt?.AMBatNbr, docExt?.AMDocType, docExt?.AMBatNbr).ToFirstTableList();
			var matlBatch = MFGBatches.Where(r => r.DocType == AMDocType.Material || r.DocType == AMDocType.Disassembly).FirstOrDefault();

			var hasMoveQty = false;
			var toolNoteIDs = new HashSet<Guid>();
			var overheadNoteIDs = new HashSet<Guid>();
			foreach (AMTranCost prodCost in SelectFrom<AMTranCost>
				.Where<AMTranCost.origDocType.IsEqual<@P.AsString.Fixed.ASCII>
				.And<AMTranCost.origBatNbr.IsEqual<@AMP.AsUnicodeString>>>
				.View.Select(Base, docExt?.AMDocType, docExt?.AMBatNbr))
			{
				AMTransactionCosts.Cache.Hold(prodCost);
				hasMoveQty |= prodCost.TranType == AMTranType.OperMoveQty && (prodCost.QtyScrapped.GetValueOrDefault() != 0 || prodCost.Qty.GetValueOrDefault() != 0);
				if (!prodCost.CostRefNoteID.HasValue) continue;

				if (prodCost.TranType == AMTranType.Tool) { toolNoteIDs.Add(prodCost.CostRefNoteID.GetValueOrDefault()); }
				if (prodCost.TranType == AMTranType.FixOvhd || prodCost.TranType == AMTranType.VarOvhd) { overheadNoteIDs.Add(prodCost.CostRefNoteID.GetValueOrDefault()); }
			}

			// Covers both direct and backflush material batch
			if(!string.IsNullOrWhiteSpace(matlBatch?.BatNbr))
			{
				var materialTranCmd = new SelectFrom<AMMTran>
					.LeftJoin<AMProdMatl>
						.On<AMMTran.orderType.IsEqual<AMProdMatl.orderType>
						.And<AMMTran.prodOrdID.IsEqual<AMProdMatl.prodOrdID>
						.And<AMMTran.operationID.IsEqual<AMProdMatl.operationID>
						.And<AMMTran.matlLineId.IsEqual<AMProdMatl.lineID>>>>>
					.InnerJoin<AMProdItem>
						.On<AMMTran.orderType.IsEqual<AMProdItem.orderType>
							.And<AMMTran.prodOrdID.IsEqual<AMProdItem.prodOrdID>>>
					.Where<AMMTran.docType.IsEqual<@AMP.AsUnicodeString>
					.And<AMMTran.batNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View(Base);
				var queryTypes = new List<Type>
				{
					typeof(AMMTran),
					typeof(AMProdMatl)
				};
				if (docExt?.AMDocType == AMDocType.Material)
				{
					queryTypes.Add(typeof(AMProdItem));
				}
				using (new PXFieldScope(materialTranCmd.View, queryTypes.ToArray()))
				{
					foreach (PXResult<AMMTran, AMProdMatl, AMProdItem> result in materialTranCmd.Select(matlBatch.DocType, matlBatch.BatNbr))
					{
						AMTransactions.Cache.Hold(result.GetItem<AMMTran>());
						var matl = result.GetItem<AMProdMatl>();
						if (matl?.ProdOrdID != null)
						{
							ProdMatls.Cache.Hold(matl);
						}
						var prodItem = result.GetItem<AMProdItem>();
						if (prodItem?.ProdOrdID != null)
						{
							Base.Caches[typeof(AMProdItem)].Hold(prodItem);
						}
					}
				}

				var matlSplitSelect = new SelectFrom<AMProdMatlSplit>
					.InnerJoin<AMMTran>
						.On<AMProdMatlSplit.orderType.IsEqual<AMMTran.orderType>
							.And<AMProdMatlSplit.prodOrdID.IsEqual<AMMTran.prodOrdID>
							.And<AMProdMatlSplit.operationID.IsEqual<AMMTran.operationID>
							.And<AMProdMatlSplit.lineID.IsEqual<AMMTran.matlLineId>>>>>
					.Where<AMMTran.docType.IsEqual<@AMP.AsUnicodeString>
					.And<AMMTran.batNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View(Base);
				using (new PXFieldScope(matlSplitSelect.View, typeof(AMProdMatlSplit)))
				{
					foreach (AMProdMatlSplit matlSplit in matlSplitSelect.Select(matlBatch.DocType, matlBatch.BatNbr))
					{
						ProdMatlSplits.Cache.Hold(matlSplit);
					}
				}

				var splitSelect = new SelectFrom<AMMTranSplit>
				.InnerJoin<AMMTran>
					.On<AMMTranSplit.docType.IsEqual<AMMTran.docType>
					.And<AMMTranSplit.batNbr.IsEqual<AMMTran.batNbr>
					.And<AMMTranSplit.lineNbr.IsEqual<AMMTran.lineNbr>>>>
				.LeftJoin<AMProdMatlLotSerial>
					.On<AMProdMatlLotSerial.orderType.IsEqual<AMMTran.orderType>
						.And<AMProdMatlLotSerial.prodOrdID.IsEqual<AMMTran.prodOrdID>
						.And<AMProdMatlLotSerial.operationID.IsEqual<AMMTran.operationID>
						.And<AMProdMatlLotSerial.lineID.IsEqual<AMMTran.matlLineId>
						.And<AMProdMatlLotSerial.lotSerialNbr.IsEqual<AMMTranSplit.lotSerialNbr>
						.And<AMProdMatlLotSerial.parentLotSerialNbr.IsEqual<AMMTranSplit.parentLotSerialNbr>>>>>>>
				.Where<AMMTranSplit.docType.IsEqual<@P.AsString.Fixed.ASCII>
				.And<AMMTranSplit.batNbr.IsEqual<@AMP.AsUnicodeString>>>
				.View(Base);
				using (new PXFieldScope(splitSelect.View, typeof(AMMTranSplit), typeof(AMProdMatlLotSerial)))
				{
					foreach (PXResult<AMMTranSplit, AMMTran, AMProdMatlLotSerial> result in splitSelect.Select(docExt?.AMDocType, docExt?.AMBatNbr))
					{
						var split = result.GetItem<AMMTranSplit>();
						if (split?.BatNbr != null) { AMTransactionSplits.Cache.Hold(split); }

						var parentLotSerial = result.GetItem<AMProdMatlLotSerial>();
						if (parentLotSerial?.LotSerialNbr != null) { MatlLotSerialRecs.Cache.Hold(parentLotSerial); }
					}
				}
			}

			if (docExt?.AMDocType != AMDocType.Material)
			{
				foreach (PXResult<AMMTran,AMProdItem> result in SelectFrom<AMMTran>
					.LeftJoin<AMProdItem>
						.On<AMMTran.orderType.IsEqual<AMProdItem.orderType>
							.And<AMMTran.prodOrdID.IsEqual<AMProdItem.prodOrdID>>>
					.Where<AMMTran.docType.IsEqual<@AMP.AsUnicodeString>
					.And<AMMTran.batNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(Base, docExt?.AMDocType, docExt?.AMBatNbr))
				{
					AMTransactions.Cache.Hold(result.GetItem<AMMTran>());
					var prodItem = result.GetItem<AMProdItem>();
					if (prodItem?.ProdOrdID != null)
					{
						Base.Caches[typeof(AMProdItem)].Hold(prodItem);
					}
				}

				foreach (AMMTranSplit result in SelectFrom<AMMTranSplit>
					.Where<AMMTranSplit.docType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMMTranSplit.batNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(Base, docExt?.AMDocType, docExt?.AMBatNbr))
				{
					AMTransactionSplits.Cache.Hold(result);
				}

				if (hasMoveQty)
				{
					CacheProductionOperations(docExt?.AMDocType, docExt?.AMBatNbr);
				}
			}

			if (toolNoteIDs.Any())
			{
				foreach (AMProdTool tool in SelectFrom<AMProdTool>.Where<AMProdTool.noteID.IsIn<@P.AsGuid>>
					.View.Select(Base, new[] { toolNoteIDs.ToArray() } ))
				{
					Base.Caches[typeof(AMProdTool)].Hold(tool);
				}
			}

			if (overheadNoteIDs.Any()) { CacheOverheads(overheadNoteIDs.ToArray()); }
		}

		protected virtual void CacheOverheads(Guid[] overheadNoteIDs)
		{
			if (!overheadNoteIDs.Any()) { return; }

			foreach (AMProdOvhd ovhd in SelectFrom<AMProdOvhd>.Where<AMProdOvhd.noteID.IsIn<@P.AsGuid>>
					.View.Select(Base, new[] { overheadNoteIDs.ToArray() }))
			{
				Base.Caches[typeof(AMProdOvhd)].Hold(ovhd);
			}
		}

		protected virtual void CacheProductionOperations(string docType, string batNbr)
		{
			foreach (AMProdOper prodOper in SelectFrom<AMProdOper>
				.InnerJoin<AMMTranProductionOrder>
					.On<AMProdOper.orderType.IsEqual<AMMTranProductionOrder.orderType>
						.And<AMProdOper.prodOrdID.IsEqual<AMMTranProductionOrder.prodOrdID>>>
				.Where<AMMTranProductionOrder.docType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMMTranProductionOrder.batNbr.IsEqual<@AMP.AsUnicodeString>>>
				.View.Select(Base, docType, batNbr))
			{
				Base.Caches<AMProdOper>().Hold(prodOper);
			}
		}

		public delegate void PersistJournalEntryDelegate(JournalEntry je, INRegister doc);

		/// Overrides <seealso cref="INReleaseProcess.PersistJournalEntry(JournalEntry, INRegister)"/>
		[PXOverride]
		public void PersistJournalEntry(JournalEntry je, INRegister doc,
			PersistJournalEntryDelegate base_PersistJournalEntry) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (doc.OrigModule != Common.ModuleAM || !IsMFGDoc(doc))
			{
				base_PersistJournalEntry(je, doc);
				return;
			}

			if (je?.BatchModule?.Current != null && je.BatchModule.Current.OrigModule == null)
			{
				var batch = je.BatchModule.Current;
				batch.OrigModule = Common.ModuleAM;
				je.BatchModule.Update(batch);
			}

			var docExt = PXCache<INRegister>.GetExtension<INRegisterExt>(doc);
			if (docExt != null && Base.UpdateGL)
			{
				foreach (var prodCost in GetProductionCostByOrigDoc(docExt?.AMDocType, docExt?.AMBatNbr))
				{
					AddProdCostToJournalEntry(je, prodCost);
					AMTransactionCosts.Update(prodCost);
				}

				if (docExt.AMDocType == AMDocType.Disassembly)
				{
					foreach (var disScrapTran in AMTransactions.Cache.Cached.RowCast<AMMTran>()
						.Where(r => !AMTransactions.Cache.GetStatus(r).IsDeleted()
							&& r.DocType == docExt.AMDocType && r.BatNbr == docExt.AMBatNbr && r.IsScrap.GetValueOrDefault()).ToList())
					{
						AddProdCostToJournalEntry(je, disScrapTran);
						AMTransactions.Update(disScrapTran);
					}
				}
			}

			MarkLinesReleased(
				// Lines which are from a move, but do not create IN lines (not last oper) need marked as released here
				AMTransactions.Cache.Cached.RowCast<AMMTran>()
				.Where(r => !r.Released.GetValueOrDefault() && !AMTransactions.Cache.GetStatus(r).IsDeleted()
					&& r.DocType == docExt?.AMDocType && r.BatNbr == docExt?.AMBatNbr).ToList(),
				GetProductionCostByOrigDoc(docExt?.AMDocType, docExt?.AMBatNbr).ToList());

			UpdateProductionOrders(docExt?.AMDocType, docExt?.AMBatNbr);

			base_PersistJournalEntry(je, doc);

			// when not posting GL entry
			if (je.IsDirty) { return; }

			var glModule = je.BatchModule.Current.Module;
			var glBatchNbr = je.BatchModule.Current.BatchNbr;
			foreach (var prodCost in GetProductionCostByOrigDoc(docExt?.AMDocType, docExt?.AMBatNbr))
			{
				if (!prodCost.GLLineNbr.HasValue) { continue; }

				prodCost.GLModule = glModule;
				prodCost.GLBatNbr = glBatchNbr;
				AMTransactionCosts.Update(prodCost);
			}

			if (docExt.AMDocType == AMDocType.Disassembly)
			{
				foreach (var disScrapTran in AMTransactions.Cache.Cached.RowCast<AMMTran>()
					.Where(r => !AMTransactions.Cache.GetStatus(r).IsDeleted()
						&& r.DocType == docExt.AMDocType && r.BatNbr == docExt.AMBatNbr && r.IsScrap.GetValueOrDefault()).ToList())
				{
					if (!disScrapTran.GLLineNbr.HasValue) { continue; }

					disScrapTran.GLModule = glModule;
					disScrapTran.GLBatNbr = glBatchNbr;
					AMTransactions.Update(disScrapTran);
				}
			}
		}

		/// <summary>
		/// When a MFG Document doesn't require either an Inventory or Journal Transaction document.
		/// </summary>
		public virtual void ReleaseUpdateProductionOnlyDocument(AMBatch doc, List<AMTranCost> tranCosts, List<AMMTran> trans)
		{
			MarkMFGDocumentReleased(doc.DocType, doc.BatNbr);
			MarkLinesReleased(trans, tranCosts);

			var overheadNoteIDs = new HashSet<Guid>();
			foreach (var tranCost in tranCosts?.Where(tranCost => tranCost.TranType.IsIn(AMTranType.FixOvhd, AMTranType.VarOvhd) && tranCost.CostRefNoteID != null))
			{
				overheadNoteIDs.Add(tranCost.CostRefNoteID.GetValueOrDefault());
			}
			var hasOverhead = overheadNoteIDs.Count > 0;
			var hasQtyScrap = tranCosts != null && tranCosts.Where(r => r.TranType == AMTranType.OperMoveQty && r.QtyScrapped.GetValueOrDefault() != 0).Any();
			var hasNotAutoBackwardReporting = false;
			// This is a non common scenario and not likely many lines without cost so ok for sub query
			if (trans != null)
			{
				foreach (AMMTran tranByProdOrder in trans
					.GroupBy(g => new { g.OrderType, g.ProdOrdID })
					.Select(s => s.First()))
				{
					if (tranByProdOrder.ProdOrdID == null) continue;

					var prodItem = AMProdItem.PK.Find(Base, tranByProdOrder.OrderType, tranByProdOrder.ProdOrdID);
					if (prodItem != null)
					{
						Base.Caches[typeof(AMProdItem)].Hold(prodItem);
						hasNotAutoBackwardReporting |= !prodItem.AutoBackwardReporting.GetValueOrDefault();
					}
				}
			}

			if (hasQtyScrap || hasNotAutoBackwardReporting || hasOverhead)
			{
				CacheProductionOperations(doc.DocType, doc.BatNbr); 
			}
			if (hasOverhead) { CacheOverheads(overheadNoteIDs.ToArray()); }

			UpdateProductionAll(doc, tranCosts, doc.DocType == AMDocType.WipAdjust ? trans : null);
		}

		protected virtual void MarkLinesReleased(List<AMMTran> trans, List<AMTranCost> tranCosts)
		{
			if (trans != null)
			{
				foreach (var tran in trans)
				{
					if (tran == null) continue;
					MarkLineAndSplitsReleased(tran);
				}
			}

			if (tranCosts == null) { return; }

			foreach (var tranCost in tranCosts)
			{
				if (tranCost == null) continue;

				var releasedTran = MarkLineReleased(tranCost);
				if (releasedTran != null)
				{
					AMTransactionCosts.Update(releasedTran);
				}
			}
		}

		protected virtual AMTranCost MarkLineReleased(AMTranCost tran)
		{
			tran.Released = true;
			return tran;
		}

		protected virtual AMMTran MarkLineReleased(AMMTran tran)
		{
			tran.Released = true;
			return tran;
		}

		protected virtual void MarkSplitsReleased(AMMTran tran, List<AMMTranSplit> splits)
		{
			if (tran?.LineNbr == null || splits == null || splits.Count == 0) return;
			bool needTranUpdate = false;
			var inSplits = Base.intransplit.Cache.Updated.RowCast<INTranSplit>()
					.Where(r => r.LineNbr == tran?.INLineNbr && !string.IsNullOrWhiteSpace(r.LotSerialNbr)).ToList();

			foreach (var split in splits)
			{
				split.Released = true;
				if (!string.IsNullOrWhiteSpace(split.LotSerialNbr) && inSplits.Count > 0)
				{
					var inSplit = inSplits.Where(r => r.LotSerialNbr == split.LotSerialNbr).FirstOrDefault();
					split.UnitCost = inSplit?.UnitCost;
					tran.IsSplitUnitCost = true;
					needTranUpdate = true;
				}
				AMTransactionSplits.Update(split);
				if (needTranUpdate) AMTransactions.Update(tran);
			}
		}

		protected virtual void MarkLineAndSplitsReleased(AMMTran tran)
		{
			var releasedTran = MarkLineReleased(tran);
			if (releasedTran != null)
			{
				var updated = AMTransactions.Update(releasedTran);
				if (updated != null && updated.Released == true)
				{
					MarkSplitsReleased(updated,
							AMTransactionSplits.Cache.Cached.RowCast<AMMTranSplit>()
								.Where(r => r.LineNbr == updated.LineNbr && !AMTransactionSplits.Cache.GetStatus(r).IsDeleted()).ToList());
				}
			}
		}

		public virtual void AddProdCostToJournalEntry(JournalEntry je, IProdCostTran prodCost)
		{
			if (prodCost == null || prodCost.IsGLEntry != true) { return; }

			var debitTran = CreateGLDebit(prodCost);
			var creditTran = CreateGLCredit(prodCost);
			var gltranContext = new INReleaseProcess.GLTranInsertionContext();
			var dr = Base.InsertGLCostsDebit(je, debitTran, gltranContext);
			var cr = Base.InsertGLCostsCredit(je, creditTran, gltranContext);

			prodCost.GLLineNbr = prodCost.IsWIPDebit == true ? dr?.LineNbr : cr?.LineNbr;
		}

		public virtual IEnumerable<AMTranCost> GetProductionCostByOrigDoc(string docType, string batNbr)
			=> AMTransactionCosts.Cache.Cached.RowCast<AMTranCost>()
				.Where(r => !AMTransactionCosts.Cache.GetStatus(r).IsDeleted()
					&& r.OrigDocType == docType && r.OrigBatNbr == batNbr);

		protected virtual GLTran CreateGLCredit(IProdCostTran productionCost)
		{
			var creditTran = CreateGL(productionCost, productionCost.IsWIPDebit != true);
			var tranAmt = Math.Abs(productionCost.TranAmt.GetValueOrDefault());
			creditTran.CreditAmt = tranAmt;
			creditTran.CuryCreditAmt = tranAmt;
			return creditTran;
		}

		protected virtual GLTran CreateGLDebit(IProdCostTran productionCost)
		{
			var debitTran = CreateGL(productionCost, productionCost.IsWIPDebit == true);
			var tranAmt = Math.Abs(productionCost.TranAmt.GetValueOrDefault());
			debitTran.DebitAmt = tranAmt;
			debitTran.CuryDebitAmt = tranAmt;
			return debitTran;
		}

		protected virtual GLTran CreateGL(IProdCostTran productionCost, bool isWip)
		{
			var tran = InitGLTran(productionCost);
			tran.AccountID = isWip ? productionCost.WIPAcctID : productionCost.AcctID;
			tran.SubID = isWip ? productionCost.WIPSubID : productionCost.SubID;
			tran.RefNbr = productionCost.BatNbr;
			if (isWip && productionCost.LaborTime != null)
			{
				tran.Qty = productionCost.LaborTime.ToHours();
			}

			if (ProjectHelper.IsProjectAcctWithProjectEnabled(Base, tran.AccountID))
			{
				tran.ProjectID = isWip ? productionCost.ProjectID : ProjectDefaultAttribute.NonProject();
				tran.TaskID = isWip ? productionCost.TaskID : null;
				tran.CostCodeID = isWip ? productionCost.CostCodeID : null;
			}

			return tran;
		}

		protected virtual GLTran InitGLTran(IProdCostTran productionCost) =>
			new GLTran
			{
				TranDesc = productionCost.TranDesc,
				OrigModule = Common.ModuleAM,
				TranType = productionCost.TranType,
				OrigBatchNbr = productionCost.BatNbr,
				OrigLineNbr = productionCost.LineNbr,
				DebitAmt = 0m,
				CuryDebitAmt = 0m,
				CreditAmt = 0m,
				CuryCreditAmt = 0m,
				TranDate = productionCost.TranDate,
				TranLineNbr = productionCost.LineNbr,
				BranchID = productionCost.BranchID
			};

		public virtual bool IsMFGDoc(INRegister doc) => doc != null && IsMFGDoc(doc.DocType);
		public virtual bool IsMFGDoc(INTran tran) => tran != null && IsMFGDoc(tran.DocType);
		private bool IsMFGDoc(string docType) => docType != null && docType == INDocType.Manufacturing;

		/// <summary>
		/// During release process of multiple lot/serial items there are calls which repeat until all INTranSplit lines are finished.
		/// This will indicate if all splits have been processed.
		/// </summary>
		protected virtual bool HasProcessedAllQty(INTran tran)
			=> tran != null && (tran.IsStockItem == false || (tran.BaseQty.GetValueOrDefault() <= tran.CostedQty.GetValueOrDefault()));

		/// Overrides <seealso cref="INReleaseProcess.OnTranReleased(INTran)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void OnTranReleased(INTran tran)
		{
			if (!IsMFGDoc(tran) || !HasProcessedAllQty(tran)) { return; }

			var isStockItem = tran.IsStockItem.GetValueOrDefault();
			var costChangedDuringRelease = isStockItem ? tran.OrigTranCost.GetValueOrDefault() != tran.TranCost : false;

			var amTran = GetAMMTran(tran);
			if (amTran == null || amTran.Released == true) { return; }

			using (new DisableFormulaCalculationScope(AMTransactions.Cache, typeof(AMMTran.tranAmt)))
			{
				var netChange = Math.Abs(tran.TranCost.GetValueOrDefault()) - Math.Abs(amTran.TranAmt.GetValueOrDefault());
				if (netChange != 0)
				{
					var isTranAmtPositive = amTran.TranAmt >= 0;
					amTran.UnitCost = tran.UnitCost;
					amTran.TranAmt = Math.Abs(tran.TranCost.GetValueOrDefault()) * (isTranAmtPositive ? 1 : -1);

					if (costChangedDuringRelease && AMDocType.IsDocTypeMove(amTran.DocType) && InventoryItem.PK.Find(Base, amTran.InventoryID)?.ValMethod != INValMethod.Standard && Math.Abs(netChange) > 0.02m)
					{
						CreateInventoryCostAdjEntry(tran, amTran, netChange);
					}
				}

				MarkLineAndSplitsReleased(amTran);
			}
		}

		protected virtual AMMTran GetAMMTran(INTran tran)
		{
			if (tran?.RefNbr == null) { return null; }
			var tranExt = PXCache<INTran>.GetExtension<INTranExt>(tran);
			if (tranExt?.AMDocType == null || tranExt.AMBatNbr == null || tranExt.AMLineNbr == null) { return null; }

			return (AMMTran)AMTransactions.Cache.Locate(new AMMTran
				{
					DocType = tranExt.AMDocType,
					BatNbr = tranExt.AMBatNbr,
					LineNbr = tranExt.AMLineNbr
				})
				?? AMMTran.PK.Find(Base, tranExt.AMDocType, tranExt.AMBatNbr, tranExt.AMLineNbr);
		}

		protected virtual AMTranCost CreateInventoryCostAdjEntry(INTran tran, AMMTran moveTran, decimal costTranAmt)
		{
			var tranCost = AMReleaseProcess2Graph.Value.CreateProdCostFromTranNonCost(moveTran);
			if (tranCost != null)
			{
				tranCost.TranType = AMTranType.InventoryCostAdj;
				tranCost.TranDesc = AMReleaseProcess2Graph.Value.BuildTransactionDescription(AMTranType.InventoryCostAdj, null);
				tranCost.TranAmt = costTranAmt;
				tranCost.IsGLEntry = false;
				tranCost.IsWIPDebit = tranCost.TranAmt.GetValueOrDefault() > 0;
				return AMTransactionCosts.Insert(tranCost);
			}

			return null;
		}


		public delegate INRegister MarkDocumentReleasedDelegate(INRegister doc);

		/// Overrides <seealso cref="INReleaseProcess.MarkDocumentReleased(INRegister)"/>
		[PXOverride]
		public INRegister MarkDocumentReleased(INRegister doc,
			MarkDocumentReleasedDelegate base_MarkDocumentReleased)
		{
			var returnDoc = base_MarkDocumentReleased(doc);

			if (IsMFGDoc(doc))
			{
				var docExt = PXCache<INRegister>.GetExtension<INRegisterExt>(doc);
				if (docExt?.AMBatNbr != null)
				{
					MarkMFGDocumentReleased(docExt.AMDocType, docExt.AMBatNbr);
				}
			}

			return returnDoc;
		}

		protected virtual void MarkMFGDocumentReleased(string docType, string batNbr)
		{
			var amBatch = AMBatch.PK.Find(Base, docType, batNbr);
			if (amBatch != null && amBatch.Released == false)
			{
				amBatch.Released = true;
				amBatch.Hold = false;
				amBatch.Status = DocStatus.Released;
				AMDocument.Update(amBatch);

				if (amBatch.OrigDocType == AMDocType.Clock)
				{
					UpdateClockEntries(amBatch);
				}
			}

			foreach (AMBatch linkedBatch in SelectFrom<AMBatch>
					.Where<AMBatch.origDocType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMBatch.origBatNbr.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(Base, amBatch.DocType, amBatch.BatNbr))
			{
				if (linkedBatch.Released == true)
				{
					continue;
				}

				if (linkedBatch.DocType == AMDocType.ProdCost)
				{
					var prodCostBatch = (AMBatchCost)SelectFrom<AMBatchCost>
						.Where<AMBatchCost.batNbr.IsEqual<@AMP.AsUnicodeString>>
						.View.Select(Base, linkedBatch.BatNbr);
					if (prodCostBatch != null)
					{
						prodCostBatch.Released = true;
						prodCostBatch.Hold = false;
						prodCostBatch.Status = DocStatus.Released;
						AMBatchCosts.Update(prodCostBatch);
						continue;
					}
				}

				linkedBatch.Released = true;
				linkedBatch.Hold = false;
				linkedBatch.Status = DocStatus.Released;
				AMDocument.Update(linkedBatch);
			}
		}

		/// Overrides <seealso cref="INReleaseProcess.IssueCost(INTran, INTranSplit, InventoryItem, bool)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void IssueCost(INTran tran, INTranSplit split, InventoryItem item, bool correctImbalance)
		{
			if (!IsMFGDoc(tran))
			{
				return;
			}

			if (HasProcessedAllQty(tran))
			{
				UpdateMoveCosts(tran, split, item);
			}
		}

		/// <summary>
		/// When cost changes during IN release, we need to adjust the move cost and related production cost entries.
		/// </summary>
		protected virtual void UpdateMoveCosts(INTran tran, INTranSplit split, InventoryItem item)
		{
			var netChange = tran.TranCost.GetValueOrDefault() - tran.OrigTranCost.GetValueOrDefault();
			if (netChange == 0) { return; }

			var tranExt = PXCache<INTran>.GetExtension<INTranExt>(tran);
			if (tranExt?.AMDocType == null || tranExt.AMDocType != AMDocType.Material) { return; }

			var matlTran = AMMTran.PK.Find(Base, tranExt.AMDocType, tranExt.AMBatNbr, tranExt.AMLineNbr);
			if (matlTran == null) { return; }

			var ovhdDocType = matlTran.DocType;
			var ovhdBatNbr = matlTran.BatNbr;
			if (!string.IsNullOrWhiteSpace(matlTran.OrigBatNbr))
			{
				var moveTran = AMTransactions.Cache.Cached.RowCast<AMMTran>()
						.Where(r => r.DocType == matlTran.OrigDocType && r.BatNbr == matlTran.OrigBatNbr && r.LineNbr == matlTran.OrigLineNbr
							&& !AMTransactions.Cache.GetStatus(r).IsDeleted()).FirstOrDefault();
				if (moveTran?.DocType != null)
				{
					if (moveTran.LastOper == true && moveTran.INBatNbr != null)
					{
						UpdateMoveCostINTran(moveTran, netChange);
					}

					ovhdDocType = moveTran.DocType;
					ovhdBatNbr = moveTran.BatNbr;
				}
			}

			var overheadBatch = AMBatch.PK.Find(Base, ovhdDocType, ovhdBatNbr);
			if (overheadBatch == null) { return; }

			var operWIPCompleteProdCosts = new List<AMTranCost>();
			var overheadNetchange = 0m;

			foreach (var prodCost in GetProductionCostByOrigDoc(overheadBatch?.DocType, overheadBatch?.BatNbr)?.Where(r => r.IsSameOrderOperation(matlTran)))
			{
				if (prodCost.TranType == AMTranType.OperWIPComplete)
				{
					operWIPCompleteProdCosts.Add(prodCost);
					continue;
				}

				if (prodCost.TranType != AMTranType.VarOvhd || prodCost.CostRefNoteID == null) { continue; }

				var prodOverhead = GetCachedProdOvhd(prodCost.CostRefNoteID.GetValueOrDefault(), prodCost);
				if (prodOverhead == null) { continue; }

				var overhead = AMOverhead.PK.Find(Base, prodOverhead.OvhdID);
				if (overhead == null || overhead.OvhdType != OverheadType.VarMatlCost) { continue; }

				var overheadCury = AMOverheadCurySettings.PK.Find(Base, overhead.OvhdID, Base.Accessinfo.BaseCuryID);
				var addedOverhead = prodOverhead.OFactor.GetValueOrDefault() * (overheadCury?.CostRate ?? 0) * netChange;
				addedOverhead = PXCurrencyAttribute.BaseRound(Base,addedOverhead);

				if (addedOverhead == 0) { continue; }

				prodCost.TranAmt += addedOverhead;
				AMTransactionCosts.Update(prodCost);
				overheadNetchange += addedOverhead;
			}

			if (operWIPCompleteProdCosts.Count > 0)
			{
				var wipComp = operWIPCompleteProdCosts[0];
				wipComp.TranAmt += overheadNetchange + netChange;
				AMTransactionCosts.Update(wipComp);
			}
		}

		protected virtual void UpdateMoveCostINTran(AMMTran moveTran, decimal netChange)
		{
			var parentTran = INTran.PK.Find(Base, moveTran.INDocType, moveTran.INBatNbr, moveTran.INLineNbr);
			if (parentTran?.TranCost != null && parentTran.Qty.GetValueOrDefault() != 0m && parentTran.Released != true)
			{
				using (new DisableFormulaCalculationScope(Base.intranselect.Cache, typeof(INTran.tranCost)))
				{
					parentTran.TranCost += netChange;
					parentTran.UnitCost = PXDBPriceCostAttribute.Round(parentTran.TranCost.GetValueOrDefault() / parentTran.Qty.GetValueOrDefault());
					Base.intranselect.Update(parentTran);
				}
			}
		}

		protected virtual void UpdateProductionOrders(string docType, string batNbr)
		{
			var amBatch = AMDocument.Locate(new AMBatch { DocType = docType, BatNbr = batNbr });
			UpdateProductionAll(amBatch, GetProductionCostByOrigDoc(docType, batNbr).ToList(),
				AMTransactions.Cache.Cached.RowCast<AMMTran>()
						.Where(r => !AMTransactions.Cache.GetStatus(r).IsDeleted() && (r.DocType == AMDocType.Material
							|| (r.DocType == AMDocType.Disassembly && !AMDisassembleBatch.IsDisassembleBatchTran(amBatch, r)))).ToList());

			var materialBatNbr = batNbr;
			var materialDocType = docType;
			if (!AMDocType.IsDocTypeMaterial(docType))
			{
				var batch = AMBatch.PK.Find(Base, docType, batNbr);
				materialBatNbr = batch?.MaterialBatNbr;
				if (string.IsNullOrWhiteSpace(materialBatNbr)) { return; }
				materialDocType = AMDocType.Material;
			}

			StoreLotSerialRelationship(materialDocType, materialBatNbr);
		}

		protected virtual void UpdateProductionAll(AMBatch doc, List<AMTranCost> tranCosts, List<AMMTran> materialOrWIPCosts)
		{
			var unqiueProductionOrders = new HashSet<string>();
			var lastOperProductionOrders = new List<string>();
			var hasQtyScrapped = false;
			var hasMoveQty = false;
			foreach (var tranCost in tranCosts)
			{
				if (tranCost?.BatNbr == null || tranCost?.TranType == AMTranType.IndirectLabor) continue;

				var prodOperUpdate = GetProdOperUpdate(tranCost);
				if (unqiueProductionOrders.Add(string.Join(";", tranCost.OrderType, tranCost.ProdOrdID))
					&& AMTransactions.Cache.Updated.RowCast<AMMTran>()
						.Where(r => r.DocType.IsIn(AMDocType.Move, AMDocType.Labor, AMDocType.Disassembly) && r.Released == true && r.IsSameOrder(tranCost)
							&& r.LastOper == true && (r.Qty != 0m || r.QtyScrapped != 0m)).Any())
				{
					lastOperProductionOrders.Add(string.Join(";", tranCost.OrderType, tranCost.ProdOrdID));
				}

				hasMoveQty |= tranCost.TranType == AMTranType.OperMoveQty && (tranCost.QtyScrapped.GetValueOrDefault() != 0 || tranCost.Qty.GetValueOrDefault() != 0);
				switch (tranCost.TranType)
				{
					case AMTranType.VarOvhd:
					case AMTranType.FixOvhd:
						UpdateProductionOverhead(tranCost, GetCachedProdOvhd(tranCost.CostRefNoteID.GetValueOrDefault(), tranCost), prodOperUpdate);
						break;

					case AMTranType.Tool:
						UpdateProductionTool(tranCost, GetCachedProdTool(tranCost.CostRefNoteID.GetValueOrDefault(), tranCost), prodOperUpdate);
						break;

					default:
						UpdateProductionOper(tranCost, prodOperUpdate);
						hasQtyScrapped |= tranCost.QtyScrapped.GetValueOrDefault() != 0;
						break;
				}
			}

			if (doc.DocType.IsIn(AMDocType.Move, AMDocType.Labor, AMDocType.Disassembly))
			{
				// Must set operation qty before calling set material
				foreach (var orderTypeProdOrdID in unqiueProductionOrders)
				{
					var split = orderTypeProdOrdID.Split(';');
					var prodItem = (AMProdItem)Base.Caches[typeof(AMProdItem)].Locate(new AMProdItem { OrderType = split[0], ProdOrdID = split[1] });

					var hasUpdate = false;
					var prodItemUpdate = GetProdItemUpdate(prodItem);				
					foreach (var scrapOper in ProdOperAccumulator.Cache.Inserted.RowCast<ProdOperUpdate>()
						.Where(r => r.IsSameOrder(prodItem) && r.QtyScrapped.GetValueOrDefault() != 0))
					{
						prodItemUpdate.QtyScrapped = prodItemUpdate.QtyScrapped.GetValueOrDefault() + scrapOper.QtyScrapped.GetValueOrDefault();
						prodItemUpdate.BaseQtyScrapped = prodItemUpdate.BaseQtyScrapped.GetValueOrDefault() + scrapOper.BaseQtyScrapped.GetValueOrDefault();
						hasUpdate = true;
					}

					var lastOperUpdate = (ProdOperUpdate)ProdOperAccumulator.Cache.Locate(new ProdOperUpdate { OrderType = prodItem.OrderType, ProdOrdID = prodItem.ProdOrdID, OperationID = prodItem.LastOperationID });
					if (lastOperUpdate != null)
					{
						if (lastOperUpdate.QtyComplete.HasValue)
						{
							prodItemUpdate.QtyComplete = prodItemUpdate.QtyComplete.GetValueOrDefault() + lastOperUpdate.QtyComplete.GetValueOrDefault();
							prodItemUpdate.BaseQtyComplete = prodItemUpdate.BaseQtyComplete.GetValueOrDefault() + lastOperUpdate.BaseQtyComplete.GetValueOrDefault();
							hasUpdate = true;
						}

						var isDisassembly = doc.DocType == AMDocType.Disassembly;
						if (isDisassembly || prodItem.CostMethod == CostMethod.Standard)
						{
							var mfgToInventoryAmt = AMTransactions.Cache.Updated.RowCast<AMMTran>()
								.Where(r => r.IsSameOrder(prodItem) && r.LastOper.GetValueOrDefault())
								.Sum(s => s.TranAmt.GetValueOrDefault()) * (isDisassembly ? -1 : 1);
							if (mfgToInventoryAmt != 0)
							{
								prodItemUpdate.WIPComp = prodItemUpdate.WIPComp.GetValueOrDefault() + mfgToInventoryAmt;
								hasUpdate = true;
							}
						}

						if (hasUpdate)
						{
							ProdItemAccumulator.Update(prodItemUpdate);
						}
					}

					if (hasMoveQty)
					{
						var operations = Base.Caches<AMProdOper>().Cached.RowCast<AMProdOper>().Where(r => r.IsSameOrder(prodItem)).ToList();
						if (operations.Count == 0)
						{
							operations = SelectFrom<AMProdOper>
								.Where<AMProdOper.orderType.IsEqual<@P.AsString.Fixed.ASCII>
									.And<AMProdOper.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
								.View.Select(Base, prodItem.OrderType, prodItem.ProdOrdID).ToFirstTableList();
						}

						if (!prodItem.AutoBackwardReporting.GetValueOrDefault() || hasQtyScrapped)
						{
							SetOperationTotalQty(prodItem, operations);
						}
						else
						{
							SetOperationQtyToProd(operations);
						} 
					}
				} 
			}

			if (materialOrWIPCosts != null)
			{
				foreach (var matlTran in materialOrWIPCosts.Where(x => x.DocType.IsIn(AMDocType.Material, AMDocType.Disassembly)))
				{
					UpdateProductionMatl(matlTran, GetProdOperUpdate(matlTran));
					unqiueProductionOrders.Add(string.Join(";", matlTran.OrderType, matlTran.ProdOrdID));
				}

				foreach (var wipTran in materialOrWIPCosts.Where(x => x.DocType == AMDocType.WipAdjust))
				{
					UpdateProductionWIP(wipTran, GetProdOperUpdate(wipTran));
					unqiueProductionOrders.Add(string.Join(";", wipTran.OrderType, wipTran.ProdOrdID));
				}

				foreach (var disScrap in materialOrWIPCosts.Where(x => x.DocType == AMDocType.Disassembly && x.IsScrap.GetValueOrDefault()))
				{
					UpdateDisassemblyScrap(disScrap, GetProdOperUpdate(disScrap));
					unqiueProductionOrders.Add(string.Join(";", disScrap.OrderType, disScrap.ProdOrdID));
				}
			}

			if (lastOperProductionOrders.Count > 0)
			{
				//Cache split data for all orders for use later
				var prodSplitCMD = new PXSelectJoin<AMProdItemSplit,
					LeftJoin<INItemPlan, On<AMProdItemSplit.planID, Equal<INItemPlan.planID>>>>(Base);
				var cmdParams = new List<object>();
				foreach (var lastOperProd in lastOperProductionOrders)
				{
					var orderTypeProdOrdID = lastOperProd.Split(';');
					prodSplitCMD.WhereOr<Where<AMProdItemSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>
						.And<AMProdItemSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>>();
					cmdParams.Add(orderTypeProdOrdID[0]);
					cmdParams.Add(orderTypeProdOrdID[1]);
				}

				foreach (PXResult<AMProdItemSplit, INItemPlan> result in prodSplitCMD.Select(cmdParams.ToArray()))
				{
					var split = ProdItemSplits.Cache.LocateElse2(result.GetItem<AMProdItemSplit>());
					var itemPlan = Base.Caches[typeof(INItemPlan)].LocateElse2(result.GetItem<INItemPlan>());

					if (ProdItemSplits.Cache.GetStatus(split) == PXEntryStatus.Notchanged)
					{
						ProdItemSplits.Cache.Hold(split);
					}

					if (itemPlan?.PlanID != null && Base.Caches[typeof(INItemPlan)].GetStatus(itemPlan) == PXEntryStatus.Notchanged)
					{
						Base.Caches[typeof(INItemPlan)].Hold(itemPlan);
					}
				}

				ProdItemSplits.Cache.DisableReadItem = true;
			}

			foreach (var orderTypeProdOrdID in unqiueProductionOrders)
			{
				var split = orderTypeProdOrdID.Split(';');
				var prodItem = (AMProdItem)Base.Caches[typeof(AMProdItem)].Locate(new AMProdItem { OrderType = split[0], ProdOrdID = split[1] });
				UpdateProductionOrder(doc, prodItem, GetProdItemUpdate(prodItem), GetProdTotalUpdate(prodItem), GetCachedProdOperUpdates(prodItem)?.ToList());

				//TODO: this is called from AMReleaseProcess on update production... (need to review the queries, caching, and if we need to call this for all orders every time - maybe only qty changes for example)
				//ProductionScheduleEngine.UpdateScheduleQuantities(this, amProdItem);
			}
		}

		protected virtual void SetOperationQtyToProd(List<AMProdOper> prodOper)
		{
			decimal? lastOperQtyComplete = null;
			decimal? lastOperQtyCompleteBase = null;
			var isFirst = true;
			foreach (var oper in prodOper.OrderBy(x => x.OperationCD))
			{
				var prodUpdate = GetProdOperUpdate(oper);
				if (isFirst)
				{
					lastOperQtyComplete = prodUpdate.QtyComplete;
					lastOperQtyCompleteBase = prodUpdate.BaseQtyComplete;
					isFirst = false;
					continue;
				}

				if (lastOperQtyComplete != null)
				{
					prodUpdate.QtytoProd = prodUpdate.QtytoProd.GetValueOrDefault() + lastOperQtyComplete;
					prodUpdate.BaseQtytoProd = prodUpdate.BaseQtytoProd.GetValueOrDefault() + lastOperQtyCompleteBase;
					ProdOperAccumulator.Update(prodUpdate);
				}
				lastOperQtyComplete = prodUpdate.QtyComplete;
				lastOperQtyCompleteBase = prodUpdate.BaseQtyComplete;
			}
		}

		protected virtual void SetOperationTotalQty(AMProdItem amProdItem, List<AMProdOper> amProdOpers)
		{
			if (amProdOpers == null || amProdOpers.Count == 0) { return; }

			var prodOperUpdates = new List<ProdOperUpdate>();
			var prodOpersCopy = new List<AMProdOper>();
			foreach (var p in amProdOpers)
			{
				prodOpersCopy.Add(PXCache<AMProdOper>.CreateCopy(p));
			}
			var graphExt = Base.GetExtension<ProductionOrderBaseINReleaseProcess>();
			var operations = graphExt?.GetUpdateOperationQty(amProdItem, prodOpersCopy);

			var changedOperationsForMaterial = new List<int>();
			foreach (var operation in operations)
			{
				var origOperation = amProdOpers.Where(r => r.OperationID == operation.OperationID).FirstOrDefault();
				var qtyToProdChange = operation.QtytoProd.GetValueOrDefault() - origOperation.QtytoProd.GetValueOrDefault();
				var totalQty = operation.TotalQty.GetValueOrDefault() - origOperation.TotalQty.GetValueOrDefault();

				if (qtyToProdChange == 0 && totalQty == 0) continue;

				var prodOperUpdate = GetProdOperUpdate(operation);

				if (qtyToProdChange != 0)
				{
					prodOperUpdate.QtytoProd = prodOperUpdate.TotalQty.GetValueOrDefault() + qtyToProdChange;
					prodOperUpdate.BaseQtytoProd = prodOperUpdate.BaseQtytoProd.GetValueOrDefault() + operation.BaseQtytoProd.GetValueOrDefault() - origOperation.BaseQtytoProd.GetValueOrDefault();
				}
				
				if (totalQty != 0)
				{
					changedOperationsForMaterial.Add(operation.OperationID.GetValueOrDefault());
					prodOperUpdate.TotalQty = prodOperUpdate.TotalQty.GetValueOrDefault() + totalQty;
					prodOperUpdate.BaseTotalQty = prodOperUpdate.BaseTotalQty.GetValueOrDefault() + operation.BaseTotalQty.GetValueOrDefault() - origOperation.BaseTotalQty.GetValueOrDefault();

					graphExt?.UpdateOperationMaterial(amProdItem, operation, ProdMatls.Cache.Cached.RowCast<AMProdMatl>()
						.Where(r => r.OrderType == operation.OrderType && r.ProdOrdID == operation.ProdOrdID && r.OperationID == operation.OperationID
							&& !ProdMatls.Cache.GetStatus(r).IsDeleted()).ToList());
				}
			}
		}

		protected virtual void UpdateProductionWIP(AMMTran wipTran, ProdOperUpdate prodOperUpdate)
		{
			var tranAmount = wipTran.TranAmt.GetValueOrDefault();
			if (tranAmount == 0) return;

			prodOperUpdate.WIPAdjustment = prodOperUpdate.WIPAdjustment.GetValueOrDefault() + tranAmount;
			prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() + tranAmount;
			ProdOperAccumulator.Update(prodOperUpdate);
		}

		protected virtual void UpdateDisassemblyScrap(AMMTran tranScrap, ProdOperUpdate prodOperUpdate)
		{
			var tranAmount = tranScrap.TranAmt.GetValueOrDefault() * (tranScrap.TranType == AMTranType.Adjustment ? -1 : 1);
			if (tranAmount == 0) return;

			prodOperUpdate.ScrapAmount = prodOperUpdate.ScrapAmount.GetValueOrDefault() + tranAmount;
			prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() + tranAmount;
			ProdOperAccumulator.Update(prodOperUpdate);
		}

		[Obsolete]
		protected virtual AMProdOvhd GetCachedProdOvhd(Guid noteID) => throw new NotImplementedException();

		protected virtual AMProdOvhd GetCachedProdOvhd(Guid noteID, IProdOper prodOper)
			=> Base.Caches[typeof(AMProdOvhd)].Cached.RowCast<AMProdOvhd>()
				.Where(r => r.NoteID == noteID && r.OrderType == prodOper?.OrderType && r.ProdOrdID == prodOper?.ProdOrdID
					&& r.OperationID == prodOper?.OperationID).FirstOrDefault();

		[Obsolete]
		protected virtual AMProdTool GetCachedProdTool(Guid noteID) => throw new NotImplementedException();

		protected virtual AMProdTool GetCachedProdTool(Guid noteID, IProdOper prodOper)
			=> Base.Caches[typeof(AMProdTool)].Cached.RowCast<AMProdTool>()
				.Where(r => r.NoteID == noteID && r.OrderType == prodOper?.OrderType && r.ProdOrdID == prodOper?.ProdOrdID
					&& r.OperationID == prodOper?.OperationID).FirstOrDefault();

		[Obsolete]
		protected virtual void UpdateProductionOrder(AMProdItem prodItem, ProdItemUpdate prodItemUpdate, ProdTotalUpdate prodTotalUpdate, List<ProdOperUpdate> prodOperUpdates) { throw new NotImplementedException(); }

		protected virtual void UpdateProductionOrder(AMBatch doc, AMProdItem prodItem, ProdItemUpdate prodItemUpdate, ProdTotalUpdate prodTotalUpdate, List<ProdOperUpdate> prodOperUpdates)
		{
			if (prodOperUpdates == null) return;

			foreach (var prodOperUpdate in prodOperUpdates)
			{
				UpdateProductionOrder(prodItem, prodItemUpdate, prodTotalUpdate, prodOperUpdate);
			}

			prodItemUpdate.HasTransactions = true;
			CreateProductionEvents(doc, prodItem, prodItemUpdate);

			ProdItemAccumulator.Update(prodItemUpdate);
			ProdTotalAccumulator.Update(prodTotalUpdate);

			var finalMoveTrans = AMTransactions.Cache.Updated.RowCast<AMMTran>()
				.Where(r => r.DocType.IsIn(AMDocType.Move, AMDocType.Labor, AMDocType.Disassembly) && r.Released == true && r.IsSameOrder(prodItem) && r.LastOper == true && (r.Qty != 0m || r.QtyScrapped != 0m))
				.ToList();
			if (finalMoveTrans.Count == 0) { return; }

			UpdateProductionSplitQty(prodItem, finalMoveTrans);
		}

		protected Dictionary<string, List<INTranSplit>> cachedSplitsByAMLine;
		public virtual List<INTranSplit> GetCachedTranSplitsByAMLine(AMMTran tran)
		{
			if (cachedSplitsByAMLine == null) { cachedSplitsByAMLine = GetAllCachedTranSplitsByAMLine(); }
			var key = string.Join(";", tran?.DocType, tran?.BatNbr, tran?.LineNbr);
			return cachedSplitsByAMLine.TryGetValue(key, out var splits) ? splits : new List<INTranSplit>();
		}

		protected virtual Dictionary<string, List<INTranSplit>> GetAllCachedTranSplitsByAMLine()
		{
			var retDic = new Dictionary<string, List<INTranSplit>>();

			var inTrans = Base.intranselect.Cache.Updated.RowCast<INTran>().ToList();
			var inSplits = Base.intransplit.Cache.Updated.RowCast<INTranSplit>().ToList();

			foreach (var tran in inTrans)
			{
				var splitExt = PXCache<INTran>.GetExtension<INTranExt>(tran);
				if (splitExt == null || splitExt.AMLineNbr == null) { continue; }

				var key = string.Join(";", splitExt.AMDocType, splitExt.AMBatNbr, splitExt.AMLineNbr);
				var splits = inSplits.Where(r => r.DocType == tran.DocType && r.RefNbr == tran.RefNbr && r.LineNbr == tran.LineNbr).ToList();

				if (!retDic.TryGetValue(key, out var currentSplits))
				{
					retDic[key] = splits;
					continue;
				}

				currentSplits.AddRange(splits);
				retDic[key] = currentSplits;
			}
			return retDic;
		}

		protected virtual void UpdateProductionSplitQty(AMProdItem prodItem, List<AMMTran> finalMoveTrans)
		{
			var itemPlanCache = Base.Caches[typeof(INItemPlan)];
			var prodSplits = ProdItemSplits.Cache.Cached.RowCast<AMProdItemSplit>()
				.Where(r => r.IsSameOrder(prodItem) && !ProdItemSplits.Cache.GetStatus(r).IsDeleted()).ToList();

			if (prodSplits.Count == 0 || finalMoveTrans == null) { return; }

			var isPreassignedOrder = prodItem.PreassignLotSerial.GetValueOrDefault();
			foreach (var finalMoveTran in finalMoveTrans)
			{
				if (isPreassignedOrder)
				{
					foreach (INTranSplit inTranSplit in GetCachedTranSplitsByAMLine(finalMoveTran))
					{
						var ps = prodSplits.Where(r => r.LotSerialNbr == inTranSplit.LotSerialNbr).FirstOrDefault();
						if (ps?.LotSerialNbr == null) continue;
						var prodSplitLS = ProdItemSplits.Cache.LocateElse2(ps);

						var qty = Math.Abs(inTranSplit.Qty.GetValueOrDefault()) * inTranSplit.InvtMult;
						var baseQty = Math.Abs(inTranSplit.BaseQty.GetValueOrDefault()) * inTranSplit.InvtMult;
						if (finalMoveTran.IsScrap == true)
						{
							prodSplitLS.QtyScrapped += qty;
							prodSplitLS.BaseQtyScrapped += baseQty;
						}
						else
						{
							prodSplitLS.QtyComplete += qty;
							prodSplitLS.BaseQtyComplete += baseQty;
						}

						ProdItemSplits.Update(prodSplitLS);
					}
					continue;
				}

				var prodSplit = ProdItemSplits.Cache.LocateElse2(prodSplits[0]);
				if (prodSplit != null)
				{
					prodSplit.QtyScrapped += finalMoveTran.QtyScrapped;
					prodSplit.BaseQtyScrapped += finalMoveTran.BaseQtyScrapped;
					if (!finalMoveTran.IsScrap.GetValueOrDefault())
					{
						prodSplit.QtyComplete += finalMoveTran.BaseQty;
						prodSplit.BaseQtyComplete += finalMoveTran.BaseQty;
					}
				}
				ProdItemSplits.Update(prodSplit);
			}
		}

		[Obsolete]
		protected virtual void CreateProductionEvents(AMProdItem prodItem, ProdItemUpdate prodItemUpdate) { throw new NotImplementedException(); }

		protected virtual void CreateProductionEvents(AMBatch doc, AMProdItem prodItem, ProdItemUpdate prodItemUpdate)
		{
			var nextEventLineNbr = Math.Max(prodItem.LineCntrEvnt.GetValueOrDefault(), prodItemUpdate.LineCntrEvnt ?? 0);
			var prodEvents = new List<AMProdEvnt>();
			var tranCost = AMTransactionCosts.Cache.Updated.RowCast<AMTranCost>()
				.Where(r => r.OrderType == prodItem.OrderType && r.ProdOrdID == prodItem.ProdOrdID).FirstOrDefault();
			var tranCostBatch = (AMBatchCost)AMBatchCosts.Cache.Locate(new AMBatchCost { DocType = tranCost?.DocType, BatNbr = tranCost?.BatNbr });
			if (tranCostBatch != null)
			{
				var tranCostAsAMBatch = new AMBatch
				{
					DocType = tranCostBatch.DocType,
					BatNbr = tranCostBatch.BatNbr,
					OrigDocType = tranCostBatch.OrigDocType,
					OrigBatNbr = tranCostBatch.OrigBatNbr,
					NoteID = tranCostBatch.NoteID
				};
				prodEvents.Add(ProductionEventHelper.BuildTransactionEvent(tranCostAsAMBatch, prodItem));
			}

			var uniqueBatches = new HashSet<string>();
			foreach (AMMTran tran in AMTransactions.Cache.Updated.RowCast<AMMTran>()
				.Where(r => r.OrderType == prodItem.OrderType && r.ProdOrdID == prodItem.ProdOrdID))
			{
				if (uniqueBatches.Add(string.Join(";", tran.DocType, tran.BatNbr)))
				{
					var batch = doc.DocType == tran.DocType && doc.BatNbr == tran.BatNbr
						? doc
						: AMBatch.PK.Find(Base, tran.DocType, tran.BatNbr);
					if (batch != null)
					{
						prodEvents.Add(ProductionEventHelper.BuildTransactionEvent(batch, prodItem));
					}
				}
			}

			var hasQtyChange = prodItem.Completed.GetValueOrDefault() != true
				&& (prodItemUpdate.QtyComplete.GetValueOrDefault() != 0 || prodItemUpdate.QtyScrapped.GetValueOrDefault() != 0);
			if (hasQtyChange)
			{
				//Simulate end result to see if the order will be completed.
				var prodItemCopy = PXCache<AMProdItem>.CreateCopy(prodItem);
				prodItemCopy.QtyComplete += prodItemUpdate.QtyComplete.GetValueOrDefault();
				prodItemCopy.QtyScrapped += prodItemUpdate.QtyScrapped.GetValueOrDefault();
				var qtyRemaining = PXFormulaAttribute.Evaluate<AMProdItem.qtyRemaining>(Base.Caches[typeof(AMProdItem)], prodItemCopy) as decimal? ?? 0m;
				if (qtyRemaining == 0m)
				{
					var completedEvent = ProductionEventHelper.BuildStatusEvent(prodItem, prodItem.StatusID, ProductionOrderStatus.Completed, ProductionEventType.OrderCompleted);
					if (completedEvent != null)
					{
						completedEvent.Description =
							Messages.GetLocal(Messages.ProductionEventOrderCompleted,
								AMDocType.GetDocTypeDesc(doc.DocType), doc.BatNbr,
								completedEvent.Description);
						prodEvents.Add(completedEvent);
					}
				}
			}

			if (prodEvents.Count == 0) return;

			foreach (var prodEvent in prodEvents)
			{
				prodEvent.LineNbr = ++nextEventLineNbr;
				ProdEvents.Insert(prodEvent);
			}

			prodItemUpdate.LineCntrEvnt = nextEventLineNbr;
		}

		protected virtual void UpdateProductionOrder(AMProdItem prodItem, ProdItemUpdate prodItemUpdate, ProdTotalUpdate prodTotalUpdate, ProdOperUpdate prodOperUpdate)
		{
			if (prodItem == null || prodItemUpdate == null || prodTotalUpdate == null || prodOperUpdate == null) return;

			if (prodOperUpdate.WIPComp.GetValueOrDefault() != 0)
				prodItemUpdate.WIPComp = prodItemUpdate.WIPComp.GetValueOrDefault() + prodOperUpdate.WIPComp;
			if (prodOperUpdate.WIPTotal.GetValueOrDefault() != 0)
				prodItemUpdate.WIPTotal = prodItemUpdate.WIPTotal.GetValueOrDefault() + prodOperUpdate.WIPTotal;
			if (prodOperUpdate.ActualLabor.GetValueOrDefault() != 0)
				prodTotalUpdate.ActualLabor = prodTotalUpdate.ActualLabor.GetValueOrDefault() + prodOperUpdate.ActualLabor;
			if (prodOperUpdate.ActualMachine.GetValueOrDefault() != 0)
				prodTotalUpdate.ActualMachine = prodTotalUpdate.ActualMachine.GetValueOrDefault() + prodOperUpdate.ActualMachine;
			if (prodOperUpdate.ActualMaterial.GetValueOrDefault() != 0)
				prodTotalUpdate.ActualMaterial = prodTotalUpdate.ActualMaterial.GetValueOrDefault() + prodOperUpdate.ActualMaterial;
			if (prodOperUpdate.ActualTool.GetValueOrDefault() != 0)
				prodTotalUpdate.ActualTool = prodTotalUpdate.ActualTool.GetValueOrDefault() + prodOperUpdate.ActualTool;
			if (prodOperUpdate.ActualFixedOverhead.GetValueOrDefault() != 0)
				prodTotalUpdate.ActualFixedOverhead = prodTotalUpdate.ActualFixedOverhead.GetValueOrDefault() + prodOperUpdate.ActualFixedOverhead;
			if (prodOperUpdate.ActualVariableOverhead.GetValueOrDefault() != 0)
				prodTotalUpdate.ActualVariableOverhead = prodTotalUpdate.ActualVariableOverhead.GetValueOrDefault() + prodOperUpdate.ActualVariableOverhead;
			if (prodOperUpdate.ActualSubcontract.GetValueOrDefault() != 0)
				prodTotalUpdate.ActualSubcontract = prodTotalUpdate.ActualSubcontract.GetValueOrDefault() + prodOperUpdate.ActualSubcontract;
			if (prodOperUpdate.ScrapAmount.GetValueOrDefault() != 0)
				prodTotalUpdate.ScrapAmount = prodTotalUpdate.ScrapAmount.GetValueOrDefault() + prodOperUpdate.ScrapAmount;
			if (prodOperUpdate.WIPAdjustment.GetValueOrDefault() != 0)
				prodTotalUpdate.WIPAdjustment = prodTotalUpdate.WIPAdjustment.GetValueOrDefault() + prodOperUpdate.WIPAdjustment;

			if (prodOperUpdate.ActualLaborTime.GetValueOrDefault() != 0)
			{
				prodTotalUpdate.ActualLaborTime = prodTotalUpdate.ActualLaborTime.GetValueOrDefault() + prodOperUpdate.ActualLaborTime.GetValueOrDefault();
			}
		}

		public virtual ProdTotalUpdate GetProdTotalUpdate(IProdOrder prodOrder)
		{
			var prodTotalUpdate = new ProdTotalUpdate
			{
				OrderType = prodOrder?.OrderType,
				ProdOrdID = prodOrder?.ProdOrdID
			};
			return (ProdTotalUpdate)ProdTotalAccumulator.Cache.Locate(prodTotalUpdate) ?? ProdTotalAccumulator.Insert(prodTotalUpdate);
		}

		public virtual ProdItemUpdate GetProdItemUpdate(IProdOrder prodOrder)
		{
			var prodItemUpdate = new ProdItemUpdate
			{
				OrderType = prodOrder?.OrderType,
				ProdOrdID = prodOrder?.ProdOrdID
			};
			return (ProdItemUpdate)ProdItemAccumulator.Cache.Locate(prodItemUpdate) ?? ProdItemAccumulator.Insert(prodItemUpdate);
		}

		public virtual ProdOperUpdate GetProdOperUpdate(IProdOper prodOper)
		{
			var prodOperUpdate = new ProdOperUpdate
			{
				OrderType = prodOper.OrderType,
				ProdOrdID = prodOper.ProdOrdID,
				OperationID = prodOper.OperationID
			};
			return (ProdOperUpdate)ProdOperAccumulator.Cache.Locate(prodOperUpdate) ?? ProdOperAccumulator.Insert(prodOperUpdate);
		}

		protected virtual IEnumerable<ProdOperUpdate> GetCachedProdOperUpdates(IProdOrder prodOrder)
			=> ProdOperAccumulator.Cache.Inserted.RowCast<ProdOperUpdate>()
				.Where(r => r.OrderType == prodOrder?.OrderType && r.ProdOrdID == prodOrder?.ProdOrdID);

		protected virtual void UpdateProductionOper(AMTranCost tranCost, ProdOperUpdate prodOperUpdate)
		{
			var hasTranAmount = tranCost.TranAmt.HasValue;
			var tranAmount = tranCost.TranAmt.GetValueOrDefault();
			var hasUpdate = hasTranAmount;
			switch (tranCost.TranType)
			{
				case AMTranType.InventoryCostAdj:
				case AMTranType.OperWIPComplete:
					if (hasTranAmount)
					{
						prodOperUpdate.WIPComp = prodOperUpdate.WIPComp.GetValueOrDefault() + tranAmount;
						hasUpdate = true;
					}
					break;

				case AMTranType.OperMoveQty:
					if (tranCost.Qty.HasValue)
					{
						prodOperUpdate.QtyComplete = prodOperUpdate.QtyComplete.GetValueOrDefault() + tranCost.Qty;
						prodOperUpdate.BaseQtyComplete = prodOperUpdate.BaseQtyComplete.GetValueOrDefault() + tranCost.BaseQty;
						hasUpdate = true;
					}
					if (tranCost.QtyScrapped.GetValueOrDefault() != 0)
					{
						prodOperUpdate.QtyScrapped = prodOperUpdate.QtyScrapped.GetValueOrDefault() + tranCost.QtyScrapped.GetValueOrDefault();
						prodOperUpdate.BaseQtyScrapped = prodOperUpdate.BaseQtyScrapped.GetValueOrDefault() + tranCost.BaseQtyScrapped.GetValueOrDefault();
						hasUpdate = true;
					}
					break;

				case AMTranType.Machine:
					if (tranCost.LaborTime.HasValue)
					{
						prodOperUpdate.ActualMachineTime = prodOperUpdate.ActualMachineTime.GetValueOrDefault() + tranCost.LaborTime.GetValueOrDefault();
						hasUpdate = true;
					}
					if (hasTranAmount)
					{
						prodOperUpdate.ActualMachine = prodOperUpdate.ActualMachine.GetValueOrDefault() + tranAmount;
						prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() + tranAmount;
						hasUpdate = true;
					}
					break;

				case AMTranType.BFLabor:
				case AMTranType.Labor:
					if (tranCost.LaborTime.HasValue)
					{
						prodOperUpdate.ActualLaborTime = prodOperUpdate.ActualLaborTime.GetValueOrDefault() + tranCost.LaborTime.GetValueOrDefault();
						hasUpdate = true;
					}
					if (hasTranAmount)
					{
						prodOperUpdate.ActualLabor = prodOperUpdate.ActualLabor.GetValueOrDefault() + tranAmount;
						prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() + tranAmount;
						hasUpdate = true;
					}
					break;

				case AMTranType.ScrapWriteOff:
				case AMTranType.ScrapQuarantine:
					if (hasTranAmount)
					{
						prodOperUpdate.ScrapAmount = prodOperUpdate.ScrapAmount.GetValueOrDefault() + tranAmount;
						prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() - tranAmount;
						hasUpdate = true;
					}
					break;

				default:
					hasUpdate = false;
					break;
			}

			if (hasUpdate)
			{
				ProdOperAccumulator.Update(prodOperUpdate);
			}
		}

		protected virtual void UpdateProductionOverhead(AMTranCost tranCost, AMProdOvhd aMProdOvhd, ProdOperUpdate prodOperUpdate)
		{
			if (aMProdOvhd?.OvhdID == null || tranCost.TranAmt == null) return;

			var overheadAmount = tranCost.TranAmt.GetValueOrDefault();
			var ovhd = new ProdOvhdUpdate
			{
				OrderType = aMProdOvhd.OrderType,
				ProdOrdID = aMProdOvhd.ProdOrdID,
				OperationID = aMProdOvhd.OperationID,
				LineID = aMProdOvhd.LineID
			};

			var prodOverhead = (ProdOvhdUpdate)ProdOvhdAccumulator.Cache.Locate(ovhd) ?? ProdOvhdAccumulator.Insert(ovhd);
			prodOverhead.TotActCost = prodOverhead.TotActCost.GetValueOrDefault() + overheadAmount;
			ProdOvhdAccumulator.Update(prodOverhead);
			if (prodOperUpdate != null)
			{
				if (tranCost.TranType == AMTranType.FixOvhd)
				{
					prodOperUpdate.ActualFixedOverhead = prodOperUpdate.ActualFixedOverhead.GetValueOrDefault() + overheadAmount;
				}
				else
				{
					prodOperUpdate.ActualVariableOverhead = prodOperUpdate.ActualVariableOverhead.GetValueOrDefault() + overheadAmount;
				}

				prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() + overheadAmount;
				ProdOperAccumulator.Update(prodOperUpdate);
			}
		}

		protected virtual void UpdateProductionTool(AMTranCost tranCost, AMProdTool prodTool, ProdOperUpdate prodOperUpdate)
		{
			if (prodTool?.ToolID == null) return;

			var toolAmount = tranCost.TranAmt.GetValueOrDefault();
			var tool = new ProdToolUpdate
			{
				OrderType = prodTool.OrderType,
				ProdOrdID = prodTool.ProdOrdID,
				OperationID = prodTool.OperationID,
				LineID = prodTool.LineID
			};

			var prodToolUpdate = (ProdToolUpdate)ProdToolAccumulator.Cache.Locate(tool) ?? ProdToolAccumulator.Insert(tool);

			if (prodToolUpdate == null) return;

			if (tranCost.Qty.GetValueOrDefault() != 0)
			{
				prodToolUpdate.TotActUses = prodToolUpdate.TotActUses.GetValueOrDefault() + tranCost.Qty.GetValueOrDefault();

				var toolM = new ToolMstUpdate { ToolID = prodTool.ToolID };
				var toolMstUpdate = (ToolMstUpdate)ToolMstAccumulator.Cache.Locate(toolM) ?? ToolMstAccumulator.Insert(toolM);
				if (toolMstUpdate != null)
				{
					toolMstUpdate.ActualUses = toolMstUpdate.ActualUses.GetValueOrDefault() + tranCost.Qty.GetValueOrDefault();
					ToolMstAccumulator.Update(toolMstUpdate);
				}
			}

			if (toolAmount != 0m)
			{
				prodToolUpdate.TotActCost = prodToolUpdate.TotActCost.GetValueOrDefault() +  toolAmount;

				var toolMstCury = new ToolMstCurySettingsUpdate { ToolID = prodTool.ToolID };
				var toolMstCurySettings = (ToolMstCurySettingsUpdate)ToolMstCurySettingsAccumulator.Cache.Locate(toolMstCury) ?? ToolMstCurySettingsAccumulator.Insert(toolMstCury);
				if (toolMstCurySettings != null)
				{
					toolMstCurySettings.ActualCost = toolMstCurySettings.ActualCost.GetValueOrDefault() + toolAmount;
					ToolMstCurySettingsAccumulator.Update(toolMstCurySettings);
				}
			}

			ProdToolAccumulator.Update(prodToolUpdate);

			if (toolAmount != 0m && prodOperUpdate != null)
			{
				prodOperUpdate.ActualTool = prodOperUpdate.ActualTool.GetValueOrDefault() + toolAmount;
				prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() + toolAmount;
				ProdOperAccumulator.Update(prodOperUpdate);
			}
		}

		protected virtual void UpdateProductionMatl(AMMTran matlTran, ProdOperUpdate prodOperUpdate)
		{
			var matlUpdate = ProdMatls.Locate(new AMProdMatl
			{
				OrderType = matlTran.OrderType,
				ProdOrdID = matlTran.ProdOrdID,
				OperationID = matlTran.OperationID,
				LineID = matlTran.MatlLineId
			});
			if (matlUpdate == null)
			{
				if (!UpdateProductionMatlByInventoryID(matlTran))
				{
					AddMaterialToOrder(matlTran, prodOperUpdate);
				}
			}
			else
			{
				UpdateProductionMatlByMatlLineID(matlTran, matlUpdate);
			}

			var tranAmt = matlTran.TranAmt.GetValueOrDefault();
			if (matlTran.DocType == AMDocType.Disassembly)
			{
				tranAmt *= matlTran.InvtMult.GetValueOrDefault() * -1;
			}
			if (tranAmt == 0 || matlTran.IsScrap.GetValueOrDefault()) { return; }

			if (matlTran.SubcontractSource == null || matlTran.SubcontractSource == AMSubcontractSource.None)
			{
				prodOperUpdate.ActualMaterial = prodOperUpdate.ActualMaterial.GetValueOrDefault() + tranAmt;
			}
			else
			{
				prodOperUpdate.ActualSubcontract = prodOperUpdate.ActualSubcontract.GetValueOrDefault() + tranAmt;
			}

			prodOperUpdate.WIPTotal = prodOperUpdate.WIPTotal.GetValueOrDefault() + tranAmt;
			ProdOperAccumulator.Update(prodOperUpdate);
		}

		protected virtual void StoreLotSerialRelationship(string docType, string batnbr)
		{
			if (!InventoryHelper.LotSerialTrackingFeatureEnabled || !AMDocType.IsDocTypeMaterial(docType))
			{
				return;
			}

			List<AMProdItemSplit> returnMaterialParents = new List<AMProdItemSplit>();

			// Counts on index: AMMTranSplit_AMMTranSplitProdMatlLotSerial
			foreach (PXResult<AMMTranSplitProdMatlLotSerial, AMProdMatlLotSerial, AMProdItemSplit> result in SelectFrom<AMMTranSplitProdMatlLotSerial>
				.LeftJoin<AMProdMatlLotSerial>
					.On<AMMTranSplitProdMatlLotSerial.orderType.IsEqual<AMProdMatlLotSerial.orderType>
						.And<AMMTranSplitProdMatlLotSerial.prodOrdID.IsEqual<AMProdMatlLotSerial.prodOrdID>
						.And<AMMTranSplitProdMatlLotSerial.operationID.IsEqual<AMProdMatlLotSerial.operationID>
						.And<AMMTranSplitProdMatlLotSerial.matlLineId.IsEqual<AMProdMatlLotSerial.lineID>
						.And<AMMTranSplitProdMatlLotSerial.lotSerialNbr.IsEqual<AMProdMatlLotSerial.lotSerialNbr>
						.And<Brackets<AMMTranSplitProdMatlLotSerial.parentLotSerialNbr.IsNull
						.Or<AMMTranSplitProdMatlLotSerial.parentLotSerialNbr.IsEqual<AMProdMatlLotSerial.parentLotSerialNbr>>>>>>>>>
						.LeftJoin<AMProdItemSplit>
						.On<AMMTranSplitProdMatlLotSerial.orderType.IsEqual<AMProdItemSplit.orderType>
						.And<AMMTranSplitProdMatlLotSerial.prodOrdID.IsEqual<AMProdItemSplit.prodOrdID>
						.And<AMMTranSplitProdMatlLotSerial.parentLotSerialNbr.IsEqual<AMProdItemSplit.lotSerialNbr>>>>
				.Where<AMMTranSplitProdMatlLotSerial.docType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMMTranSplitProdMatlLotSerial.batNbr.IsEqual<@AMP.AsUnicodeString>>>.View.ReadOnly.Select(Base, docType, batnbr))
			{
				var split = result.GetItem<AMMTranSplitProdMatlLotSerial>();
				if (split?.LotSerialNbr == null)
				{
					continue;
				}

				var matlLot = FindCached(split, result.GetItem<AMProdMatlLotSerial>());

				var matlLineId = split.MatlLineId;
				if (matlLineId == null)
				{
					// Covers material added on the fly
					var tran = AMTransactions.Locate(new AMMTran { DocType = split.DocType, BatNbr = split.BatNbr, LineNbr = split.LineNbr });
					matlLineId = tran?.MatlLineId;

					matlLot = AMProdMatlLotSerial.PK.FindDirty(Base, split.OrderType, split.ProdOrdID, split.OperationID,
						matlLineId, split.LotSerialNbr, split.ParentLotSerialNbr);
				}

				var qtyIssued = split.TranType == AMTranType.Return ? -1 * split.BaseQty.GetValueOrDefault() : split.BaseQty.GetValueOrDefault();

				if (matlLot != null && !string.IsNullOrWhiteSpace(matlLot?.LotSerialNbr))
				{
					matlLot.QtyIssued += qtyIssued;
					if (matlLot.QtyIssued > 0)
						matlLot = MatlLotSerialRecs.Update(matlLot);
					else
					{
						//look up the parent splits and add them to the list to be rechecked
						var parentSplits = SelectFrom<AMProdItemSplit>.Where<AMProdItemSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>
							.And<AMProdItemSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>>
							.And<AMProdItemSplit.lotSerialNbr.IsEqual<@AMP.AsUnicodeString>>>.View.Select(Base, matlLot.OrderType, matlLot.ProdOrdID, matlLot.ParentLotSerialNbr);
						MatlLotSerialRecs.Delete(matlLot);
						foreach (var parentSplit in parentSplits)
							returnMaterialParents.Add(parentSplit);
					}
					continue;
				}

				if (matlLineId == null)
				{
					continue;
				}

				var newMatlLot = new AMProdMatlLotSerial
				{
					OrderType = split.OrderType,
					ProdOrdID = split.ProdOrdID,
					OperationID = split.OperationID,
					LineID = matlLineId,
					LotSerialNbr = split.LotSerialNbr,
					ParentLotSerialNbr = split.ParentLotSerialNbr ?? string.Empty,
					QtyIssued = qtyIssued
				};

				matlLot = MatlLotSerialRecs.Insert(newMatlLot);

				if (matlLot == null)
				{
					throw new Exception($"Error inserting AMProdMatlLotSerial record. {newMatlLot.DebuggerDisplay}");
				}
				var prodItemSplit = FindCached(split, result.GetItem<AMProdItemSplit>());
				if (!string.IsNullOrWhiteSpace(prodItemSplit?.LotSerialNbr) && prodItemSplit.IsMaterialLinked != true)
				{
					if (qtyIssued > 0)
					{
						prodItemSplit.IsMaterialLinked = true;
						ProdItemSplits.Update(prodItemSplit);
					}
					else
					{
						returnMaterialParents.Add(prodItemSplit);
					}
				}
			}
			SetMaterialLinkedItems(returnMaterialParents);
		}

		protected virtual void SetMaterialLinkedItems(List<AMProdItemSplit> aMProdItems)
		{
			if (aMProdItems != null && aMProdItems.Count > 0)
			{
				aMProdItems.Distinct(p => new { p.OrderType, p.ProdOrdID, p.SplitLineNbr });
			}

			var matlLotSerialCMD = new PXSelectGroupBy<AMProdMatlLotSerial,
									Aggregate<Sum<AMProdMatlLotSerial.qtyIssued>>>(Base);
			var cmdParams = new List<object>();

			foreach (AMProdItemSplit item in aMProdItems)
			{
				if (item?.LotSerialNbr == null) continue;
				var prodItem = (AMProdItem)Base.Caches[typeof(AMProdItem)].Locate(new AMProdItem { OrderType = item.OrderType, ProdOrdID = item.ProdOrdID });
				if (!(prodItem?.PreassignLotSerial == true)) continue;
				if (ProdItemSplits.Cache.Locate(item) == null) continue;

				var collection = MatlLotSerialRecs.Cache.Cached.RowCast<AMProdMatlLotSerial>().Where(l => l.OrderType == item.OrderType
																										&& l.ProdOrdID == item.ProdOrdID
																										&& l.ParentLotSerialNbr == item.LotSerialNbr);
				decimal deltaQtyIssued = CalculateCachedIssueDelta((PXCache<AMProdMatlLotSerial>)MatlLotSerialRecs.Cache, collection);
				if (deltaQtyIssued > 0)
				{
					item.IsMaterialLinked = deltaQtyIssued > 0;
					ProdItemSplits.Update(item);
				}
				else
				{
					matlLotSerialCMD.WhereOr<Where<AMProdMatlLotSerial.orderType.IsEqual<@P.AsString.Fixed.ASCII>
						.And<AMProdMatlLotSerial.prodOrdID.IsEqual<@AMP.AsUnicodeString>
						.And<AMProdMatlLotSerial.parentLotSerialNbr.IsEqual<@AMP.AsUnicodeString>>>>>();
					cmdParams.Add(item.OrderType);
					cmdParams.Add(item.ProdOrdID);
					cmdParams.Add(item.LotSerialNbr);
				}
			}
			if (!cmdParams.Any())
				return;

			foreach(PXResult<AMProdMatlLotSerial> result in matlLotSerialCMD.Select(cmdParams.ToArray()))
			{
				var matlLotSerialDB = (AMProdMatlLotSerial)result;
				AMProdItemSplit prodItemSplit = (AMProdItemSplit)ProdItemSplits.Cache.Cached.RowCast<AMProdItemSplit>().Where(x => x.OrderType == matlLotSerialDB.OrderType &&
					x.ProdOrdID == matlLotSerialDB.ProdOrdID && x.LotSerialNbr == matlLotSerialDB.ParentLotSerialNbr).FirstOrDefault_();

				var collection = MatlLotSerialRecs.Cache.Cached.RowCast<AMProdMatlLotSerial>().Where(l => l.OrderType == prodItemSplit.OrderType
																						&& l.ProdOrdID == prodItemSplit.ProdOrdID
																						&& l.ParentLotSerialNbr == prodItemSplit.LotSerialNbr);
				decimal deltaQtyIssued = CalculateCachedIssueDelta((PXCache<AMProdMatlLotSerial>)MatlLotSerialRecs.Cache, collection);
				prodItemSplit.IsMaterialLinked = matlLotSerialDB.QtyIssued.GetValueOrDefault() + deltaQtyIssued > 0;
				ProdItemSplits.Update(prodItemSplit);
			}

			return;
		}

		/// <summary>
		/// Calculate the net change from  data in the cache
		/// </summary>
		/// <param name="matlLotSerialCache"></param>
		/// <param name="collection"></param>
		/// <returns>Net change of the issued qty from the cache (can be negative or positive)</returns>
		protected virtual decimal CalculateCachedIssueDelta(PXCache<AMProdMatlLotSerial> matlLotSerialCache, IEnumerable<AMProdMatlLotSerial> collection)
		{
			decimal deltaQtyIssued = 0m;
			foreach (AMProdMatlLotSerial uItem in collection)
			{
				switch (matlLotSerialCache.GetStatus(uItem))
				{
					case PXEntryStatus.Updated:
						var original = matlLotSerialCache.GetOriginal(uItem);
						deltaQtyIssued += (uItem.QtyIssued - original?.QtyIssued).GetValueOrDefault();
						break;
					case PXEntryStatus.Inserted:
						deltaQtyIssued += uItem.QtyIssued.GetValueOrDefault();
						break;
					case PXEntryStatus.Deleted:
						deltaQtyIssued -= uItem.QtyIssued.GetValueOrDefault();
						break;
					default:
						break;
				}
			}
			return deltaQtyIssued;
		}

		private AMProdMatlLotSerial FindCached(AMMTranSplitProdMatlLotSerial split, AMProdMatlLotSerial matlLotSerial)
		{
			// Here we need to look in cache to see if this combination has already been looped on and cached
			if (matlLotSerial?.LotSerialNbr == null)
			{
				return (AMProdMatlLotSerial)MatlLotSerialRecs.Cache.Locate(new AMProdMatlLotSerial
				{
					OrderType = split.OrderType,
					ProdOrdID = split.ProdOrdID,
					OperationID = split.OperationID,
					LineID = split.MatlLineId,
					LotSerialNbr = split.LotSerialNbr,
					ParentLotSerialNbr = split.ParentLotSerialNbr ?? string.Empty
				});
			}

			return MatlLotSerialRecs.Cache.LocateElse(matlLotSerial);
		}

		private AMProdItemSplit FindCached(AMMTranSplitProdMatlLotSerial split, AMProdItemSplit itemSplit)
		{
			//in the queried object is empty for some reason, look it up from the cache based on lotserialnbr
			if (itemSplit?.ProdOrdID == null)
			{
				return ProdItemSplits.Cache.Cached.RowCast<AMProdItemSplit>().FirstOrDefault(x =>
					x.OrderType == split.OrderType && x.ProdOrdID == split.ProdOrdID && x.LotSerialNbr == split.ParentLotSerialNbr);
			}

			return ProdItemSplits.Cache.LocateElse(itemSplit);
		}

		protected virtual bool UpdateProductionMatlByInventoryID(AMMTran matlTran)
		{
			if (matlTran == null)
			{
				throw new PXArgumentException(nameof(matlTran));
			}

			var resultset = SelectFrom<AMProdMatl>
				.InnerJoin<AMProdItem>.On<AMProdMatl.orderType.IsEqual<AMProdItem.orderType>
					.And<AMProdMatl.prodOrdID.IsEqual<AMProdItem.prodOrdID>>>
				.Where<AMProdMatl.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdMatl.prodOrdID.IsEqual<@AMP.AsUnicodeString>
					.And<AMProdMatl.operationID.IsEqual<@P.AsInt>
					.And<AMProdMatl.inventoryID.IsEqual<@P.AsInt>>>>>
				.View.Select(Base, matlTran.OrderType, matlTran.ProdOrdID, matlTran.OperationID, matlTran.InventoryID);

			if (resultset == null
					|| !resultset.Any_())
			{
				return false;
			}

			decimal? ammTranAsProdQty = 0m;
			decimal? prodMatlUomQtyRT = 0m;
			decimal? amountRT = 0m;
			int counter = 0;
			string qtyUom = string.Empty;

			//foreach in case same material repeats in prod/oper
			//  accounts for ammtran in a diff uom than material uom
			foreach (PXResult<AMProdMatl, AMProdItem> result in resultset)
			{
				var amProdMatl = (AMProdMatl)result;
				var prodItem = (AMProdItem)result;
				var cacheStatus = amProdMatl == null
					? PXEntryStatus.Notchanged
					: ProdMatls.Cache.GetStatus(amProdMatl);
				counter++;
				if (counter == 1)
				{
					prodMatlUomQtyRT = matlTran.Qty;
					ammTranAsProdQty = prodMatlUomQtyRT;
					amountRT = matlTran.TranAmt;
					qtyUom = matlTran.UOM;
					if (matlTran.MatlLineId == null)
						AMTransactions.Cache.SetValueExt<AMMTran.matlLineId>(matlTran, amProdMatl.LineID);
				}

				if (prodMatlUomQtyRT == 0)
				{
					break;
				}

				if (!amProdMatl.UOM.EqualsWithTrim(qtyUom))
				{
					decimal qtyFrom = prodMatlUomQtyRT ?? 0;
					if (UomHelper.TryConvertFromToQty<AMProdMatl.inventoryID>(ProdMatls.Cache, amProdMatl, qtyUom,
							amProdMatl.UOM, qtyFrom, out decimal? qtyTo))
					{
						prodMatlUomQtyRT = qtyTo;

						if (counter == 1)
						{
							ammTranAsProdQty = prodMatlUomQtyRT;
						}

						// shows the UOM related to the current qty value - converted to prod uom
						qtyUom = amProdMatl.UOM.Trim();
					}
				}

				var expectedQtyComplete = amProdMatl.TotalQtyRequired.GetValueOrDefault();

				if (expectedQtyComplete < 0)
				{
					expectedQtyComplete = 0;
				}

				decimal? prodMatlQty = prodMatlUomQtyRT;
				decimal? prodAmount = amountRT;

				// if more than 1 matl only the last oper matl rec gets the full overflow qty - else use qty required

				if (prodMatlQty > expectedQtyComplete && counter != resultset.Count)
				{
					prodMatlQty = expectedQtyComplete;

					if (ammTranAsProdQty != 0)
					{
						prodAmount = prodAmount * (prodMatlQty / ammTranAsProdQty);
					}
				}

				if (prodMatlQty != 0)
				{
					//if multiple lines for the same part are being added on the fly within the same batch, increment the qtyreq 
					if (cacheStatus == PXEntryStatus.Inserted)
						amProdMatl.QtyReq += prodMatlQty;

					amProdMatl.QtyActual += prodMatlQty;
					amProdMatl.TotActCost += prodAmount;
					var matlStatus = Base.GetExtension<ProductionOrderBaseINReleaseProcess>()?.GetMaterialStatus(prodItem, amProdMatl);

					if (matlStatus != null)
					{
						amProdMatl.StatusID = matlStatus;
					}
					List<AMProdMatlSplit> splits = ProdMatlSplits.Cache.Cached.RowCast<AMProdMatlSplit>().Where(
						x => x.OrderType == amProdMatl.OrderType && x.ProdOrdID == amProdMatl.ProdOrdID && x.OperationID == amProdMatl.OperationID
						&& x.LineID == amProdMatl.LineID).ToList();
					UpdateProductionMatlSplits(matlTran, ProdMatls.Update(amProdMatl), splits);
				}
				prodMatlUomQtyRT -= prodMatlQty;
				amountRT -= prodAmount;
			}
			return true;
		}

		protected virtual void UpdateProductionMatlSplits(AMMTran ammTran, AMProdMatl amProdMatl)
		{
			var splitList = ProdMatlSplits.Cache.Cached.RowCast<AMProdMatlSplit>().Where(x => x.OrderType == amProdMatl.OrderType &&
				x.ProdOrdID == amProdMatl.ProdOrdID && x.OperationID == amProdMatl.OperationID && x.LineID == amProdMatl.LineID).ToList();
			UpdateProductionMatlSplits(ammTran, amProdMatl, splitList);
		}


		protected void UpdateProductionMatlSplits(AMMTran ammTran, AMProdMatl prodMatl, List<AMProdMatlSplit> prodMatlSplits)
		{
			if (prodMatl?.ProdOrdID == null || prodMatlSplits == null)
			{
				return;
			}

			AMProdMatlSplit insertedSplit = ProdMatlSplits.Cache.Cached.RowCast<AMProdMatlSplit>()
				.FirstOrDefault(s => s.OrderType == ammTran.OrderType && s.ProdOrdID == ammTran.ProdOrdID
					&& s.OperationID == ammTran.OperationID && s.LineID == ammTran.MatlLineId);
			if (!prodMatlSplits.Any()
				&& insertedSplit != null)
			{
				ResetSplitQty(ammTran, prodMatl, insertedSplit);
				prodMatlSplits.Insert(0, insertedSplit);
			}

			List<AMMTranSplit> tranSplits = PXParentAttribute.SelectChildren(AMTransactionSplits.Cache, ammTran, typeof(AMMTran)).RowCast<AMMTranSplit>().ToList();

			UpdateProductionMatlSplits(ammTran, tranSplits, prodMatl, prodMatlSplits);
		}

		protected virtual void ResetSplitQty(AMMTran ammTran, AMProdMatl prodMatl, AMProdMatlSplit insertedSplit)
		{
			if ((prodMatl.IsByproduct.GetValueOrDefault() && ammTran.Qty > 0) || ammTran.Qty < 0)
			{
				insertedSplit.Qty = 0;
				insertedSplit.BaseQty = 0;
			}
		}

		protected virtual void UpdateProductionMatlSplits(AMMTran ammTran, List<AMMTranSplit> tranSplits, AMProdMatl prodMatl, List<AMProdMatlSplit> prodMatlSplits)
		{
			var isIssue = ammTran.TranType == AMTranType.Issue && ammTran.Qty.GetValueOrDefault() > 0;
			var allocatedIssueQty = isIssue ? ammTran.Qty.GetValueOrDefault() : 0m;
			var allocatedIssueBaseQty = isIssue ? ammTran.BaseQty.GetValueOrDefault() : 0m;
			var issueQty = ammTran.Qty.GetValueOrDefault();
			var issueBaseQty = ammTran.BaseQty.GetValueOrDefault();

			//first, reduce prodmatl with matching lot/serial as the tran
			foreach (var transplit in tranSplits)
			{
				var matchSplit = prodMatlSplits.FirstOrDefault(x => x.LotSerialNbr == transplit.LotSerialNbr);
				if (matchSplit != null)
				{
					var tsallocatedIssueQty = isIssue ? transplit.Qty.GetValueOrDefault() : 0m;
					var tsallocatedIssueBaseQty = isIssue ? transplit.BaseQty.GetValueOrDefault() : 0m;
					var tsissueQty = transplit.Qty.GetValueOrDefault();
					var tsissueBaseQty = transplit.BaseQty.GetValueOrDefault();
					UpdateProductionMatlSplit(matchSplit, ref tsallocatedIssueQty, ref tsallocatedIssueBaseQty, ref tsissueQty, ref tsissueBaseQty);
					if (matchSplit.IsAllocated.GetValueOrDefault())
					{
						allocatedIssueQty -= isIssue ? transplit.Qty.GetValueOrDefault() - tsallocatedIssueQty : 0;
						allocatedIssueBaseQty -= isIssue ? transplit.BaseQty.GetValueOrDefault() - tsallocatedIssueBaseQty : 0;
						if (matchSplit.ParentSplitLineNbr == null)
						{
							issueQty -= transplit.Qty.GetValueOrDefault() - tsissueQty;
							issueBaseQty -= transplit.BaseQty.GetValueOrDefault() - tsissueBaseQty;
						}
						continue;
					}
					issueQty -= transplit.Qty.GetValueOrDefault() - tsissueQty;
					issueBaseQty -= transplit.BaseQty.GetValueOrDefault() - tsissueBaseQty;
				}
			}

			//second, if it's not lot/serial or there is remaining amount, reduce oldest planid first 
			foreach (var split in prodMatlSplits.OrderByDescending(x => x.IsAllocated).ThenBy(x => x.PlanID))
			{
				UpdateProductionMatlSplit(split, ref allocatedIssueQty, ref allocatedIssueBaseQty, ref issueQty, ref issueBaseQty);
			}
		}

		protected virtual void UpdateProductionMatlSplit(AMProdMatlSplit split, ref decimal allocatedIssueQty, ref decimal allocatedIssueBaseQty,
			ref decimal issueQty, ref decimal issueBaseQty)
		{
			// Need to find cached value in case already updated or deleted
			var splitCopy = ProdMatlSplits.Locate(split);

			if (splitCopy?.ProdOrdID == null || ProdMatlSplits.Cache.GetStatus(splitCopy) == PXEntryStatus.Deleted)
			{
				return;
			}

			if (splitCopy.IsAllocated.GetValueOrDefault())
			{
				if (allocatedIssueQty <= 0)
				{
					return;
				}

				var qty = allocatedIssueQty;
				var baseQty = allocatedIssueBaseQty;

				if (qty > splitCopy.Qty.GetValueOrDefault())
				{
					qty = splitCopy.Qty.GetValueOrDefault();
					baseQty = splitCopy.BaseQty.GetValueOrDefault();
				}

				allocatedIssueQty -= qty;
				allocatedIssueBaseQty -= baseQty;

				if (splitCopy.ParentSplitLineNbr == null)
				{
					//When not marked with a parent it was user allocated (not allocated from a PO) and as of writing this code the user allocated ...
					//  ... lines will reduce the non allocated lines so the total is total issued. Where partial receipts from a PO are not total.
					issueQty -= qty;
					issueBaseQty -= baseQty;
				}

				UpdateProductionMatlSplit(splitCopy, qty, baseQty);
				return;
			}

			var regQty = issueQty;
			var regBaseQty = issueBaseQty;

			if (regQty == 0m)
			{
				return;
			}

			if (regQty > splitCopy.Qty.GetValueOrDefault())
			{
				regQty = splitCopy.Qty.GetValueOrDefault();
				regBaseQty = splitCopy.BaseQty.GetValueOrDefault();
			}

			issueQty -= regQty;
			issueBaseQty -= regBaseQty;

			UpdateProductionMatlSplit(splitCopy, regQty, regBaseQty);
		}

		protected virtual void UpdateProductionMatlSplit(AMProdMatlSplit split, decimal qty, decimal baseQty)
		{
			split.Qty = (split.Qty.GetValueOrDefault() - qty).NotLessZero();
			split.BaseQty = (split.BaseQty.GetValueOrDefault() - baseQty).NotLessZero();

			//if split is tied to a po receipt, don't delete the split record
			if (split.Qty.GetValueOrDefault() <= 0 && split.POLineNbr == null)
			{
				// Mark the qty to zero to correctly delete the item plan record, then delete to get ride of the split record
				ProdMatlSplits.Delete(ProdMatlSplits.Update(split));
				return;
			}

			ProdMatlSplits.Update(split);
		}

		protected virtual void AddMaterialToOrder(AMMTran matlTran, ProdOperUpdate prodOperUpdate)
		{
			if (prodOperUpdate == null) return;

			var prodOper = AMProdOper.PK.Find(Base, matlTran.OrderType, matlTran.ProdOrdID, matlTran.OperationID);

			if (prodOperUpdate.LineCntrMatl == null) { prodOperUpdate.LineCntrMatl = prodOper.LineCntrMatl.GetValueOrDefault(); }

			var inventoryItem = InventoryItem.PK.Find(Base, matlTran.InventoryID);
			var newMatlLine = ProdMatls.Insert(new AMProdMatl
			{
				Descr = inventoryItem.Descr,
				InventoryID = matlTran.InventoryID,
				SubItemID = matlTran.SubItemID,
				OperationID = matlTran.OperationID,
				OrderType = matlTran.OrderType,
				ProdOrdID = matlTran.ProdOrdID,
				LineID = prodOperUpdate.LineCntrMatl + 1
				
			});

			if (newMatlLine == null)
			{
				throw new PXException(Messages.UnableToInsertMaterialToProductionOrder, inventoryItem.InventoryCD, prodOperUpdate.OrderType, prodOperUpdate.ProdOrdID, prodOper.OperationCD);
			}

			newMatlLine.BaseOperTotalQty = prodOperUpdate.BaseTotalQty + prodOperUpdate.BaseTotalQty.GetValueOrDefault();
			newMatlLine.UOM = matlTran.UOM;
			newMatlLine.QtyActual = matlTran.Qty.GetValueOrDefault();
			newMatlLine.QtyReq = matlTran.Qty.GetValueOrDefault();
			newMatlLine.BatchSize = 0m;
			newMatlLine.SiteID = matlTran.SiteID;
			newMatlLine.TotActCost = matlTran.TranAmt;
			newMatlLine.UnitCost = matlTran.UnitCost;
			newMatlLine.SortOrder = newMatlLine.LineNbr;
			newMatlLine.ProjectID = matlTran.ProjectID;
			newMatlLine.TaskID = matlTran.TaskID;

			newMatlLine = ProdMatls.Update(newMatlLine);
			var amProdItem = (AMProdItem)Base.Caches[typeof(AMProdItem)].Locate(new AMProdItem { OrderType = matlTran.OrderType, ProdOrdID = matlTran.ProdOrdID });
			var newMatlStatus = Base.GetExtension<ProductionOrderBaseINReleaseProcess>()?.GetMaterialStatus(amProdItem, newMatlLine);
			if (newMatlStatus != null && newMatlLine.StatusID != newMatlStatus)
			{
				newMatlLine.StatusID = newMatlStatus;
				ProdMatls.Update(newMatlLine);
			}

			if (newMatlLine == null)
			{
				throw new PXException(Messages.UnableToInsertMaterialToProductionOrder, inventoryItem.InventoryCD, prodOperUpdate.OrderType, prodOperUpdate.ProdOrdID, prodOper.OperationCD);
			}

			matlTran.MatlLineId = newMatlLine.LineID;
			AMTransactions.Update(matlTran);

			if (prodOperUpdate.LineCntrMatl.GetValueOrDefault() < newMatlLine.LineID.GetValueOrDefault())
			{
				prodOperUpdate.LineCntrMatl = newMatlLine.LineID;
				ProdOperAccumulator.Update(prodOperUpdate);
			}

		}

		protected virtual void UpdateProductionMatlByMatlLineID(AMMTran ammTran, AMProdMatl amProdMatl)
		{
			if (ammTran?.BatNbr == null)
			{
				throw new PXArgumentException(nameof(ammTran));
			}

			if (amProdMatl == null
			|| ammTran.MatlLineId == null
			|| ammTran.Qty.GetValueOrDefault() == 0
			|| string.IsNullOrWhiteSpace(ammTran.UOM))
			{
				return;
			}

			var prodMatlQty = ammTran.Qty.GetValueOrDefault();
			var prodMatlAmount = ammTran.TranAmt.GetValueOrDefault();
			if (ammTran.DocType == AMDocType.Disassembly)
			{
				var invtMult = ammTran.InvtMult.GetValueOrDefault() < 0 || ammTran.TranType == AMTranType.Adjustment ? -1 : 1;
				prodMatlQty *= invtMult;
				prodMatlAmount *= invtMult;
			}

			//Convert if different Units from transaction to production details
			if (!ammTran.UOM.EqualsWithTrim(amProdMatl.UOM))
			{
				if (UomHelper.TryConvertFromToQty<AMProdMatl.inventoryID>(ProdMatls.Cache, amProdMatl,
				ammTran.UOM, amProdMatl.UOM, prodMatlQty, out var convertedQty))
				{
					prodMatlQty = convertedQty.GetValueOrDefault();
				}
			}

			if (prodMatlQty == 0 && prodMatlAmount == 0)
			{
				return;
			}

			amProdMatl.QtyActual = amProdMatl.QtyActual.GetValueOrDefault() + prodMatlQty;
			amProdMatl.TotActCost = amProdMatl.TotActCost.GetValueOrDefault() + prodMatlAmount;
			amProdMatl = ProdMatls.Update(amProdMatl);
			var prodItem = (AMProdItem)Base.Caches[typeof(AMProdItem)].Locate(new AMProdItem { OrderType = amProdMatl.OrderType, ProdOrdID = amProdMatl.ProdOrdID });
			var matlStatus = Base.GetExtension<ProductionOrderBaseINReleaseProcess>()?.GetMaterialStatus(prodItem, amProdMatl);
			if (matlStatus != null)
			{
				amProdMatl.StatusID = matlStatus;
			}
			UpdateProductionMatlSplits(ammTran, ProdMatls.Update(amProdMatl));
		}

		protected virtual void UpdateClockEntries(AMBatch doc)
		{
			if (doc?.OrigDocType != AMDocType.Clock)
			{
				return;
			}

			foreach (PXResult<AMMTran, AMClockTran> result in PXSelectJoin<AMMTran, InnerJoin<AMClockTran,
				On<AMMTran.origBatNbr, Equal<AMClockTran.employeeID>,
					And<AMMTran.origLineNbr, Equal<AMClockTran.lineNbr>>>>,
				Where<AMMTran.docType, Equal<Required<AMMTran.docType>>,
					And<AMMTran.batNbr, Equal<Required<AMMTran.batNbr>>,
					And<AMMTran.origDocType, Equal<Required<AMMTran.origDocType>>>>>>
				.Select(Base, doc.DocType, doc.BatNbr, AMDocType.Clock))
			{
				var clock = (AMClockTran)result;
				if (clock?.EmployeeID == null) { continue; }
				clock.Closeflg = true;
				ClockTranRecs.Update(clock);
			}
		}
	}
}
