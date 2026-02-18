using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.AM.Attributes;
using PX.Objects.GL;
using PX.Objects.EP;
using PX.Objects.GL.FinPeriods;
using PX.Objects.CN.Common.Extensions;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.Common.Extensions;
using PX.Common;
using PX.Objects.Common;

namespace PX.Objects.AM
{
    public class ProductionTransactionHelper
    {
        public readonly AMReleaseProcess AmReleaseGraph;
        public bool IncludeScrap;

		public bool IsProductionGLTranBuilderInitialized => _ProductionGlTranBuilder != null;
        private ProductionGLTranBuilder _ProductionGlTranBuilder;
        public ProductionGLTranBuilder ProductionGlTranBuilder
        {
            get
			{
				return _ProductionGlTranBuilder ?? (_ProductionGlTranBuilder = new ProductionGLTranBuilder());
			}
			set
			{
				_ProductionGlTranBuilder = value;
			}
        }

        private MaterialEntry _ReleaseMatlGraph;
        public MaterialEntry ReleaseMatlGraph
        {
			get
			{
                if(_ReleaseMatlGraph == null)
                {
                    _ReleaseMatlGraph = PXGraph.CreateInstance<MaterialEntry>();
                    _ReleaseMatlGraph.Clear();
                    _ReleaseMatlGraph.IsImport = true;
                    _ReleaseMatlGraph.IsInternalCall = true;
                    if (_ReleaseMatlGraph.ampsetup.Current != null)
                    {
                        _ReleaseMatlGraph.ampsetup.Current.RequireControlTotal = false;
                    }
                }

				return _ReleaseMatlGraph;
			}
			set
			{
				_ReleaseMatlGraph = value;
			}
		}

        /// <summary>
        /// Is the related backflush material transaction released
        /// </summary>
        internal bool BackflushMaterialReleased;
        /// <summary>
        /// Is the related backflush material transaction's inventory batch released
        /// </summary>
        internal bool BackflushMaterialINRegisterReleased;

        private WIPAdjustmentEntry _WIPAdjustmentGraph;
        public WIPAdjustmentEntry WIPAdjustmentGraph
        {
			get
			{
                if(_WIPAdjustmentGraph == null)
                {
                    _WIPAdjustmentGraph = PXGraph.CreateInstance<WIPAdjustmentEntry>();
                    _WIPAdjustmentGraph.Clear();

                    if (_WIPAdjustmentGraph.ampsetup.Current != null)
                    {
                        _WIPAdjustmentGraph.ampsetup.Current.RequireControlTotal = false;
                    }
                }

				return _WIPAdjustmentGraph;
			}
			set
			{
				_WIPAdjustmentGraph = value;
			}
		}

        /// <summary>
        /// Container for released material transaction lines stored using row key values
        /// </summary>
        protected HashSet<string> refReleasedMaterialLines;

        public ProductionTransactionHelper(AMReleaseProcess graph)
        {
            AmReleaseGraph = graph ?? throw new ArgumentNullException(nameof(graph));
            IncludeScrap = false;
        }

        public bool HasWIPAdjustments => _WIPAdjustmentGraph != null && _WIPAdjustmentGraph.transactions.Select().Count > 0;
        public bool HasWIPAdjustmentChanges => _WIPAdjustmentGraph != null && _WIPAdjustmentGraph.transactions.Cache.IsDirty;

		/// <summary>
		/// Calculate operation quantity and build related production cost transactions (Labor, Machine, BF Material, Tools, Overhead)
		/// </summary>
		/// <param name="moveTransaction">Current production transaction object</param>
		/// <param name="moveOperQtyTotals">Pre-processed move qty totals related to the processing transaction</param>
		/// <param name="prodItem">Production order of processing moveTransaction</param>
		public virtual void BuildRelatedTransactions(AMMTran moveTransaction, MoveOperationQtyTotals moveOperQtyTotals, AMProdItem prodItem)
        {
            if (moveTransaction == null || string.IsNullOrWhiteSpace(moveTransaction.ProdOrdID))
            {
                return;
            }

            if (prodItem == null)
            {
                throw new PXException(Messages.GetLocal(Messages.RecordMissing,
                        Common.Cache.GetCacheName(typeof(AMProdItem))));
            }

            var orderUpdateOnly = AmReleaseGraph.UpdateProduction;
            var lastOperQtyComplete = prodItem.QtytoProd.GetValueOrDefault();
            var lastOperQtyCompleteBase = prodItem.BaseQtytoProd.GetValueOrDefault();

            if (moveOperQtyTotals == null || moveOperQtyTotals.OperationTotals.Count == 0)
            {
                throw new PXArgumentException(nameof(moveOperQtyTotals));
            }

            var hasReleasedBfMaterial = !orderUpdateOnly && HasReleasedBflushMaterial(moveTransaction);

            // Operation totals are stored in reverse order of operations (highest oper first) - make sure we are processing lowest to highest order
            foreach (var operationQtyTotal in moveOperQtyTotals.OperationTotals.Values.OrderBy(x => x.ProdOper.OperationCD))
            {
                var amProdOper = AmReleaseGraph.ProductionOpers.Cache.LocateElseCopy(operationQtyTotal.ProdOper);
				var oldOperStatus = amProdOper.StatusID;
                var reverseCost = moveTransaction.DocType == AMDocType.Disassembly && moveTransaction.TranType == AMTranType.Adjustment;
                if (operationQtyTotal.CurrentMoveBaseQty != 0)
                {
                    BackflushLabor(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty,
                        operationQtyTotal.CurrentMoveVarLaborTime + operationQtyTotal.CurrentMoveFixLaborTime, orderUpdateOnly, reverseCost, prodItem);
                    Machine(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, orderUpdateOnly, reverseCost, prodItem);
                    if (!orderUpdateOnly && !hasReleasedBfMaterial && prodItem.Function == OrderTypeFunction.Regular && !BackflushMaterialReleased && !BackflushMaterialINRegisterReleased)
                    {
                        BackflushMaterial(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, prodItem);
                    }
                    Tool(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, orderUpdateOnly, reverseCost, prodItem);
                    Overhead(amProdOper, moveTransaction, operationQtyTotal.CurrentMoveBaseQty, orderUpdateOnly, reverseCost, prodItem);
                }

                var scrapQty = moveTransaction.OperationsEqual(amProdOper)
                    ? moveTransaction.BaseQtyScrapped.GetValueOrDefault()
                    : 0m;
                var qtyComp = operationQtyTotal.CurrentMoveBaseQty - scrapQty;
				if ((operationQtyTotal.CurrentMoveBaseQty == 0 && scrapQty < 0)
					|| (operationQtyTotal.CurrentMoveBaseQty > 0 && qtyComp < 0))
                {
                    qtyComp = 0;
                }

                var qtyCompInProdUom = GetTranUomQty(moveTransaction, qtyComp);

                amProdOper.QtyComplete += qtyCompInProdUom;
                amProdOper.BaseQtyComplete += qtyComp;

                //this should cover neg move putting the order back into zero complete
                amProdOper.StatusID = ProductionOrderStatus.Released;

                if (amProdOper.QtyComplete.GetValueOrDefault() != 0
                    || amProdOper.QtyScrapped.GetValueOrDefault() != 0
                    || amProdOper.ActualLabor.GetValueOrDefault() != 0
                    || amProdOper.ActualMachine.GetValueOrDefault() != 0
                    || amProdOper.ActualLaborTime.GetValueOrDefault() != 0
                    || amProdOper.ActualMachineTime.GetValueOrDefault() != 0
                    || OperationHasMaterialIssued(amProdOper))
                {
                    if (Common.Dates.IsDateNull(amProdOper.ActStartDate) &&
                        (amProdOper.StatusID == ProductionOrderStatus.Released
                         || amProdOper.StatusID == ProductionOrderStatus.Planned))
                    {
                        amProdOper.ActStartDate = PX.Objects.AM.Common.Dates.Now;
                    }

                    amProdOper.StatusID = ProductionOrderStatus.InProcess;

                    if (IsOperationComplete(amProdOper, prodItem))
                    {
                        amProdOper.StatusID = ProductionOrderStatus.Completed;
						if (!oldOperStatus.Equals(ProductionOrderStatus.Completed))
						{
							amProdOper.ActEndDate = PX.Objects.AM.Common.Dates.Now;
						}
					}
                }

				if (prodItem.AutoBackwardReporting.GetValueOrDefault())
				{
                amProdOper.QtytoProd = lastOperQtyComplete;
                amProdOper.BaseQtytoProd = lastOperQtyCompleteBase;
                lastOperQtyComplete = amProdOper.QtyComplete.GetValueOrDefault();
                lastOperQtyCompleteBase = amProdOper.BaseQtyComplete.GetValueOrDefault();
				}

                AmReleaseGraph.ProductionOpers.Update(amProdOper);
            }
        }

        //Necessary when user is modifying operations
        internal static void ResetOperationValues(PXCache operationCache, List<AMProdOper> operations, AMProdItem prodItem)
        {
            if(operationCache == null || prodItem == null || operations == null || operations.Count == 0)
            {
                return;
            }

            var operationsOrdered = operations.OrderOperations().ToList();

            var lastOper = new AMProdOper
            {
                QtyComplete = prodItem.QtytoProd.GetValueOrDefault(),
                BaseQtyComplete = prodItem.BaseQtytoProd.GetValueOrDefault(),
                StartDate = prodItem.StartDate,
                EndDate = prodItem.EndDate
            };

			var disableDatesAutoUpdate = prodItem.SchedulingMethod == ScheduleMethod.UserDates;
            foreach(var oper in operationsOrdered)
            {
                var locatedOper = operationCache.LocateElse(oper);
                var updated = false;
				if (ProductionStatus.IsOpenOrder(prodItem))
                {
					updated = locatedOper.QtytoProd != lastOper?.QtyComplete.GetValueOrDefault();
                    locatedOper.QtytoProd = lastOper?.QtyComplete.GetValueOrDefault();
					locatedOper.BaseQtytoProd = lastOper?.BaseQtyComplete.GetValueOrDefault();

					if (!disableDatesAutoUpdate && locatedOper.StartDate == null)
					{
						updated |= locatedOper.StartDate != lastOper.EndDate;
						locatedOper.StartDate = lastOper.EndDate;
						locatedOper.EndDate = lastOper.EndDate;
					}
                }
                
				if(disableDatesAutoUpdate)
				{
					updated |= (locatedOper.StartDate == null || locatedOper.EndDate == null);
					locatedOper.StartDate = locatedOper.StartDate?? lastOper.StartDate;
                    locatedOper.EndDate = locatedOper.EndDate?? lastOper.EndDate;
				}              

                if (updated)
                {
                    operationCache.Update(locatedOper);
                }

				if(!disableDatesAutoUpdate) lastOper = locatedOper;
            }
        }

        protected virtual HashSet<string> GetRefReleasedMaterialLines(string docType, string batNbr)
        {
            var hash = new HashSet<string>();
            foreach (AMMTran matlTran in PXSelectJoin<
                AMMTran,
                InnerJoin<AMBatch,
                    On<AMMTran.docType, Equal<AMBatch.docType>,
                    And<AMMTran.batNbr, Equal<AMBatch.batNbr>>>>,
                Where<AMBatch.docType, Equal<AMDocType.material>,
                    And<AMBatch.released, Equal<True>,
                    And<AMBatch.origDocType, Equal<Required<AMBatch.origDocType>>,
                    And<AMBatch.origBatNbr, Equal<Required<AMBatch.origBatNbr>>>>>>>
                .Select(AmReleaseGraph, docType, batNbr))
            {
                if (string.IsNullOrWhiteSpace(matlTran.OrigBatNbr))
                {
                    continue;
                }

                hash.Add(string.Join(":", matlTran.OrigDocType.TrimIfNotNullEmpty(),
                    matlTran.OrigBatNbr.TrimIfNotNullEmpty(), matlTran.OrigLineNbr));
            }

            return hash;
        }

        /// <summary>
        /// Does the given move/labor transaction contain released material references.
        /// </summary>
        /// <param name="moveLine">Move/Labor transaction line</param>
        /// <returns>True if released material backflush transactions exist</returns>
        protected virtual bool HasReleasedBflushMaterial(AMMTran moveLine)
        {
            if (refReleasedMaterialLines == null)
            {
                refReleasedMaterialLines = GetRefReleasedMaterialLines(moveLine.DocType, moveLine.BatNbr);
            }

            return moveLine != null && refReleasedMaterialLines != null
                                    && refReleasedMaterialLines.Contains(string.Join(":",
                                        moveLine.DocType.TrimIfNotNullEmpty(),
                                        moveLine.BatNbr.TrimIfNotNullEmpty(), moveLine.LineNbr));
        }

        /// <summary>
        /// Returns the converted qty based on the tran UOM
        /// </summary>
        /// <param name="tran">transaction being processed</param>
        /// <param name="baseQty">processing quantity in base units</param>
        /// <returns></returns>
        protected static decimal GetTranUomQty(AMMTran tran, decimal baseQty)
        {
            if (baseQty == 0)
            {
                return 0m;
            }

            var conversion = tran.BaseQty.GetValueOrDefault() == 0
                ? 0m
                : tran.Qty.GetValueOrDefault() / tran.BaseQty.GetValueOrDefault();
            if (conversion == 0)
            {
                conversion = tran.BaseQtyScrapped.GetValueOrDefault() == 0
                    ? 0m
                    : tran.QtyScrapped.GetValueOrDefault() / tran.BaseQtyScrapped.GetValueOrDefault();
            }
            if (conversion != 1)
            {
                //Must be a conversion involved..
                return UomHelper.QuantityRound(conversion * baseQty);
            }
            return baseQty;
        }

        public virtual void CreateScrapWipAdjustements(List<Tuple<AMMTran, MoveOperationQtyTotals>> transactions)
        {
            if (transactions == null)
            {
                return;
            }

            foreach (Tuple<AMMTran, MoveOperationQtyTotals> transaction in transactions)
            {
                CreateScrapWipAdjustment(transaction.Item1, transaction.Item2);
            }
        }

        public void DeleteLinkedWIPAdjustmentLines(AMMTran tran)
        {
            if(_WIPAdjustmentGraph?.batch?.Current == null)
            {
                return;
            }

            foreach(AMMTran scrapTran in _WIPAdjustmentGraph.transactions.Cache.Cached.RowCast<AMMTran>()
                .Where(r => r.OrigDocType == tran.DocType && r.OrigBatNbr == tran.BatNbr && r.OrigLineNbr == tran.LineNbr))
            {
                var scrapRowStatus = _WIPAdjustmentGraph.transactions.Cache.GetStatus(scrapTran);
                if(scrapRowStatus == PXEntryStatus.Deleted || scrapRowStatus == PXEntryStatus.InsertedDeleted)
                {
                    continue;
                }

                _WIPAdjustmentGraph.transactions.Delete(scrapTran);
            }
        }

        public void SetCurrentScrapWIPAdjustment(AMMTran productionAmmTran)
        {
            AMBatch existingBatch = null;
            foreach(AMBatch batch in PXSelect<AMBatch,
                Where<AMBatch.origBatNbr, Equal<Required<AMBatch.origBatNbr>>,
                    And<AMBatch.origDocType, Equal<Required<AMBatch.origDocType>>,
                        And<AMBatch.docType, Equal<AMDocType.wipAdjust>>
                    >>>.Select(WIPAdjustmentGraph, productionAmmTran.BatNbr, productionAmmTran.DocType))
            {
                if(existingBatch == null || !batch.Released.GetValueOrDefault())
                {
                    existingBatch = batch;
                }
            }

            if (existingBatch != null && existingBatch.Released.GetValueOrDefault())
            {
                PXTraceHelper.WriteInformation($"Existing WIP Batch {existingBatch.BatNbr.TrimIfNotNullEmpty()} Released. Creating a new batch");
                existingBatch = null;
            }

            var amBatch = existingBatch == null
                ? (AMBatch)WIPAdjustmentGraph.batch.Insert()
                : (AMBatch)WIPAdjustmentGraph.batch.Cache.CreateCopy(existingBatch);

            amBatch.Hold = true;
            amBatch.TranDate = productionAmmTran.TranDate;
            amBatch.FinPeriodID = productionAmmTran.FinPeriodID;
            amBatch.TranDesc = Messages.ScrapTransaction;
            amBatch.OrigBatNbr = productionAmmTran.BatNbr;
            amBatch.OrigDocType = productionAmmTran.DocType;
            amBatch = WIPAdjustmentGraph.batch.Update(amBatch);
            WIPAdjustmentGraph.batch.Current = amBatch;

            if(existingBatch != null)
            {
                foreach(AMMTran tran in WIPAdjustmentGraph.transactions.Select())
                {
                    WIPAdjustmentGraph.transactions.Cache.SetStatus(tran, PXEntryStatus.Held);
                }
            }
        }

        private void CreateScrapWipAdjustment(AMMTran productionAmmTran, MoveOperationQtyTotals moveOperQtyTotals)
        {
            if (productionAmmTran == null || productionAmmTran.Released.GetValueOrDefault() || moveOperQtyTotals == null)
            {
                return;
            }

            var result = (PXResult<AMProdItem, InventoryItem>)PXSelectJoin<AMProdItem,
                InnerJoin<InventoryItem, On<AMProdItem.inventoryID, Equal<InventoryItem.inventoryID>>>,
                Where<AMProdItem.orderType, Equal<Required<AMProdItem.orderType>>,
                And<AMProdItem.prodOrdID, Equal<Required<AMProdItem.prodOrdID>>
                >>>.SelectWindowed(WIPAdjustmentGraph, 0, 1, productionAmmTran.OrderType, productionAmmTran.ProdOrdID);

            var amProdItem = (AMProdItem) result;
            if (amProdItem == null)
            {
                return;
            }

			if(AmReleaseGraph.ProductionOvhd.Cache.Dirty.Any_())
			{
				var operations = moveOperQtyTotals.OperationsList.OrderBy(x => x.OperationCD).ToList();
				var allOperations = SelectFrom<AMProdOvhd>
					.Where<AMProdOvhd.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdOvhd.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(AmReleaseGraph, amProdItem.OrderType, amProdItem.ProdOrdID).ToFirstTableList();
				foreach (var prodOper in operations)
				{
					var overheads = allOperations.Where(r => r.OperationID == prodOper.OperationID);
					if(overheads.Any_())
					{
						foreach (var item in overheads)
						{
							WIPAdjustmentGraph.Caches<AMProdOvhd>().SetStatus(item, PXEntryStatus.Held);
						}
					}
				}
			}

            if (WIPAdjustmentGraph.batch.Current == null)
            {
                SetCurrentScrapWIPAdjustment(productionAmmTran);
            }

            foreach (var scrapTransaction in WIPAdjustmentGraph.CreateScrapTransactions(productionAmmTran, result, amProdItem, moveOperQtyTotals, AmReleaseGraph.ProductionOpers.Cache))
            {
                var insertedWipAdj = WIPAdjustmentGraph.transactions.Insert(new AMMTran());

                if (insertedWipAdj == null)
                {
                    throw new PXException($"unable to insert WIP scrap transaction for {AMDocType.GetDocTypeDesc(productionAmmTran.DocType)} batch {productionAmmTran.BatNbr.TrimIfNotNullEmpty()} line {productionAmmTran.LineNbr}");
                }

                scrapTransaction.AcctID = null;
                scrapTransaction.SubID = null;
                scrapTransaction.DocType = insertedWipAdj.DocType;
                scrapTransaction.BatNbr = insertedWipAdj.BatNbr;
                scrapTransaction.LineNbr = insertedWipAdj.LineNbr;
                scrapTransaction.OrigDocType = productionAmmTran.DocType;
                scrapTransaction.OrigBatNbr = productionAmmTran.BatNbr;
                scrapTransaction.OrigLineNbr = productionAmmTran.LineNbr;
                scrapTransaction.NoteID = insertedWipAdj.NoteID;
                scrapTransaction.CreatedByID = insertedWipAdj.CreatedByID;
                scrapTransaction.CreatedByScreenID = insertedWipAdj.CreatedByScreenID;
                scrapTransaction.CreatedDateTime = insertedWipAdj.CreatedDateTime;
                scrapTransaction.LastModifiedByID = insertedWipAdj.CreatedByID;
                scrapTransaction.LastModifiedByScreenID = insertedWipAdj.LastModifiedByScreenID;
                scrapTransaction.LastModifiedDateTime = insertedWipAdj.LastModifiedDateTime;

                WIPAdjustmentGraph.transactions.Update(scrapTransaction);
            }
        }

        protected static List<AMProdOper> GetOperationList(PXGraph graph, AMMTran ammTran)
        {
            var list = new List<AMProdOper>();
            foreach (AMProdOper prodOper in PXSelect<AMProdOper,
                Where<AMProdOper.orderType, Equal<Required<AMProdOper.orderType>>,
                    And<AMProdOper.prodOrdID, Equal<Required<AMProdOper.prodOrdID>>>>
            >.Select(graph, ammTran.OrderType, ammTran.ProdOrdID))
            {
                list.Add(prodOper);
            }
            return list;
        }

        /// <summary>
        /// Indicates of the given operation has material issued or not
        /// </summary>
        /// <param name="amProdOper"></param>
        /// <returns>True when issued material found</returns>
        protected virtual bool OperationHasMaterialIssued(AMProdOper amProdOper)
        {
            if (amProdOper == null || string.IsNullOrWhiteSpace(amProdOper.ProdOrdID))
            {
                throw new PXArgumentException("amProdOper");
            }

            var q = PXSelect<AMProdMatl,
                Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
                    And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
                    And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>,
                        And<AMProdMatl.baseQtyActual, NotEqual<decimal0>>>>>
                >.SelectWindowed(AmReleaseGraph, 0, 1, amProdOper.OrderType, amProdOper.ProdOrdID, amProdOper.OperationID);
            return q != null && q.Count != 0;
        }

        /// <summary>
        /// Indicates if the operation has been completed
        /// </summary>
        /// <param name="amProdOper">production operation</param>
        /// <param name="prodItem">related production order</param>
        /// <returns>True if completed</returns>
        protected virtual bool IsOperationComplete(AMProdOper amProdOper, AMProdItem prodItem)
        {
            decimal? prodItemQtyComplete = IncludeScrap
                ? prodItem.QtyComplete.GetValueOrDefault() + prodItem.QtyScrapped.GetValueOrDefault()
                : prodItem.QtyComplete.GetValueOrDefault();

            decimal? operQtyRemaining = amProdOper.TotalQty.GetValueOrDefault() - amProdOper.QtyComplete.GetValueOrDefault()
                - amProdOper.QtyScrapped.GetValueOrDefault();

            return prodItemQtyComplete.GetValueOrDefault() >= prodItem.QtytoProd.GetValueOrDefault()
                || operQtyRemaining <= 0m;
        }

		/// <summary>
		/// Update the labor cost related to the production operation.
		/// </summary>
		/// <param name="amProdOper">Production Operation</param>
		/// <param name="productionAmmTran">Move transaction</param>
		/// <param name="currentFgQty">Base move quantity</param>
		/// <param name="laborTime">Move labor time and fixed labor time</param>
		/// <param name="orderUpdateOnly">Determine whether order is update only or not</param>
		/// <param name="reverseCost">Determine whether it has reverse cost or not</param>
		/// <param name="prodItem">Production order</param>
		/// <exception cref="PXException"></exception>
        protected virtual void BackflushLabor(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, int laborTime,
            bool orderUpdateOnly, bool reverseCost, AMProdItem prodItem)
        {
            if (!amProdOper.BFlush.GetValueOrDefault() || currentFgQty == 0 || laborTime == 0)
            {
                return;
            }

            var wcResult = (PXResult<AMWC, AMShift, AMLaborCode>)PXSelectJoin<AMWC,
                InnerJoin<AMShift, On<AMWC.wcID, Equal<AMShift.wcID>>,
                        InnerJoin<AMLaborCode, On<AMShift.laborCodeID, Equal<AMLaborCode.laborCodeID>>>>,
                Where<AMWC.wcID, Equal<Required<AMWC.wcID>>>,
                OrderBy<Asc<AMShift.shiftCD>>>.SelectWindowed(AmReleaseGraph, 0, 1, amProdOper.WcID);

            AMWC amwc = wcResult;
            AMShift amShift = wcResult;
            AMLaborCode amLaborCode = wcResult;

            if (string.IsNullOrWhiteSpace(amwc?.WcID))
            {
                var missingRecord = AM.Messages.GetLocal(Messages.RecordMissing, Common.Cache.GetCacheName(typeof(AMWC)));
				// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [A legacy string, doesn't contain any message which can be localized. All are property values]
                throw new PXException($"{productionAmmTran.DocType.TrimIfNotNullEmpty()}-{productionAmmTran.BatNbr.TrimIfNotNullEmpty()}-{productionAmmTran.LineNbr}. {missingRecord}");
            }

            if (string.IsNullOrWhiteSpace(amShift?.WcID))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(amLaborCode?.LaborCodeID))
            {
                throw new PXException(Messages.GetLocal(Messages.MissingLaborCode), amShift.LaborCodeID.TrimIfNotNullEmpty());
            }

            var lt = laborTime * 1;
            if (lt < 0 && (amProdOper.ActualLaborTime.GetValueOrDefault() + laborTime) < 0)
            {
                // Make sure not returning more labor that originally issued
                lt = amProdOper.ActualLaborTime.GetValueOrDefault() * -1;
            }

            if (lt == 0)
            {
                return;
            }

            var wcCost = ShiftDiffType.GetShiftDifferentialCost(AmReleaseGraph, amwc.WcID);
            var tranAmount = UomHelper.PriceCostRound(lt.ToHours(9) * wcCost) * (reverseCost ? -1 : 1);

            if (!orderUpdateOnly)
            {
                var descCodes = string.IsNullOrWhiteSpace(amwc?.WcID)
                    ? amLaborCode.LaborCodeID
                    : $"{amLaborCode.LaborCodeID.TrimIfNotNullEmpty()}, {amwc.WcID.TrimIfNotNullEmpty()}";

                ProductionGlTranBuilder.CreateAmGlLine(prodItem, productionAmmTran, tranAmount,
                    amLaborCode.LaborAccountID,
                    amLaborCode.LaborSubID, AMTranType.BFLabor, amProdOper.OperationID,
                    BuildTransactionDescription(AMTranType.BFLabor, descCodes),
                    laborTime, amwc?.WcID);
            }

            //These only work when not order update to feed overhead calculations for example when calculating pre-update transactions. The values will get updated later on in UpdateProdOperActualCostTotals
            amProdOper.ActualLabor += tranAmount;
            amProdOper.ActualLaborTime += laborTime;

            AmReleaseGraph.ProductionOpers.Update(amProdOper);
        }

        internal static decimal GetMachineUnitsPerHour(AMProdOper prodOper)
        {
            if (prodOper == null)
            {
                throw new ArgumentNullException(nameof(prodOper));
            }

            return prodOper.MachineUnitTime.GetValueOrDefault() == 0 ? 0m
                : UomHelper.Round(60m * prodOper.MachineUnits.GetValueOrDefault() / prodOper.MachineUnitTime.GetValueOrDefault(), 10);
        }

        protected virtual void Machine(AMProdOper amProdOper, AMMTran productionAmmTran, decimal currentFgQty, bool orderUpdateOnly,
            bool reverseCost, AMProdItem prodItem)
        {
            if (amProdOper.MachineUnitTime == 0)
            {
                return;
            }

            decimal? newHours = 0m;
            var machUnitsPerHour = GetMachineUnitsPerHour(amProdOper);
            if (currentFgQty != 0m && machUnitsPerHour != 0m)
            {
                newHours = currentFgQty / machUnitsPerHour;
            }

            if (newHours.GetValueOrDefault() != 0)
            {
                decimal totalMachCost = 0;
                foreach (PXResult<AMWCMach, AMWCMachCury, AMMach, AMMachCurySettings> result in SelectFrom<AMWCMach>.
				LeftJoin<AMWCMachCury>.On<AMWCMachCury.FK.WCMach.And<AMWCMachCury.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>.
				InnerJoin<AMMach>.On<AMWCMach.machID.IsEqual<AMMach.machID>>.
					LeftJoin<AMMachCurySettings>.On<AMMachCurySettings.FK.Machine.And<AMMachCurySettings.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>.
				Where<AMWCMach.wcID.IsEqual<@AMP.AsUnicodeString>>
				.View.Select(AmReleaseGraph, amProdOper.WcID))
                {
                    var wcMachine = (AMWCMach)result;
                    var machine = (AMMach)result;
					var wcMachCury = (AMWCMachCury)result;
					var machineCury = (AMMachCurySettings)result;

					if (wcMachine == null || string.IsNullOrWhiteSpace(wcMachine.MachID)
                        || machine == null || string.IsNullOrWhiteSpace(machine.MachID)
                        || !machine.ActiveFlg.GetValueOrDefault())
                    {
                        continue;
                    }

                    int? machineAcctID = machine.MachAcctID;
                    int? machineSubID = machine.MachSubID;
                    var standardCost = machineCury?.StdCost ?? 0;
                    if (wcMachine.MachineOverride.GetValueOrDefault())
                    {
                        standardCost = wcMachCury?.StdCost ?? 0;
                        machineAcctID = wcMachine.MachAcctID;
                        machineSubID = wcMachine.MachSubID;
                    }

                    var tranAmount = newHours.GetValueOrDefault() * standardCost * (reverseCost ? -1 : 1);
                    if (tranAmount != 0 && !orderUpdateOnly)
                    {
                        ProductionGlTranBuilder.CreateAmGlLine(prodItem, productionAmmTran, tranAmount,
                            machineAcctID, machineSubID, AMTranType.Machine, amProdOper.OperationID, BuildTransactionDescription(AMTranType.Machine, wcMachine.MachID), null, wcMachine.MachID);
                    }

                    totalMachCost += tranAmount;
                }

                amProdOper.ActualMachine += totalMachCost;
                amProdOper.ActualMachineTime += (int)(newHours.GetValueOrDefault() * 60);
                AmReleaseGraph.ProductionOpers.Update(amProdOper);
            }
        }

        /// <summary>
        /// Grab the current <see cref="AMMTran"/> and <see cref="AMMTranSplit"/> inserted into cache and return as a list to use for processing additional transactions
        /// </summary>
        /// <returns></returns>
        private List<AMMTran> GetMatlGraphInsertedTrans()
        {
            var list = new List<AMMTran>();
            if(_ReleaseMatlGraph == null)
            {
                return list;
            }

            foreach (AMMTranSplit insertedProdMatlSplit in ReleaseMatlGraph.splits.Cache.Inserted)
            {
                var tranFromSplit = (AMMTran)insertedProdMatlSplit;
                if (tranFromSplit == null)
                {
                    continue;
                }

                var parent = (AMMTran)ReleaseMatlGraph.transactions.Cache.Locate(tranFromSplit);
                if (parent != null)
                {
                    if (parent.Qty.GetValueOrDefault() < 0 && tranFromSplit.Qty.GetValueOrDefault() > 0)
                    {
                        tranFromSplit.Qty *= -1;
                        tranFromSplit.BaseQty *= -1;
                    }

                    tranFromSplit.OrderType = parent.OrderType;
                    tranFromSplit.ProdOrdID = parent.ProdOrdID;
                    tranFromSplit.OperationID = parent.OperationID;
                    tranFromSplit.MatlLineId = parent.MatlLineId;
                }

                list.Add(tranFromSplit);
            }

            return list;
        }

		public static decimal GetQuantityToIssue(AMProdMatl prodMatl, decimal? productionMoveQty) => prodMatl == null
			|| (prodMatl.QtyActual.GetValueOrDefault() != 0 && prodMatl.IsFixedMaterial.GetValueOrDefault())
					? 0m
					: UomHelper.QuantityRound(prodMatl.GetTotalReqQty(productionMoveQty.GetValueOrDefault()));

        protected virtual void BackflushMaterial(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, AMProdItem prodItem)
        {
            var exceptionList = new List<string>();
            var matlbuilder = new MaterialTranBuilder(AmReleaseGraph)
            {
                IsBackflush = true
            };
            var ammTrans = new List<AMMTran>();

            foreach (var t in GetMatlGraphInsertedTrans())
            {
                //Assist in tracking what has already been issued from previously inserted backflush lines...
                // Need to look at splits and convert to trans. Need splits for lot/serial nbr now that we are setting them via backflush
                matlbuilder.AddBuiltTranLine(t);
            }

            foreach (PXResult<AMProdMatl, AMOrderType, InventoryItem, INLotSerClass> result in PXSelectJoin<AMProdMatl,
                InnerJoin<AMOrderType, On<AMProdMatl.orderType, Equal<AMOrderType.orderType>>,
                InnerJoin<InventoryItem, On<AMProdMatl.inventoryID, Equal<InventoryItem.inventoryID>>,
                LeftJoin<INLotSerClass, On<InventoryItem.lotSerClassID, Equal<INLotSerClass.lotSerClassID>>>>>,
                Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
                    And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
                    And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>,
                    And<AMProdMatl.bFlush, Equal<True>>>>>
                >.Select(AmReleaseGraph, amProdOper.OrderType, amProdOper.ProdOrdID, amProdOper.OperationID))
            {
                var amProdMatlBflush = AmReleaseGraph.ProductionMatl.Cache.LocateElseCopy((AMProdMatl)result);
                var inventoryItem = (InventoryItem) result;
                var orderType = (AMOrderType) result;

                if (string.IsNullOrWhiteSpace(amProdMatlBflush?.ProdOrdID) || string.IsNullOrWhiteSpace(inventoryItem?.InventoryCD))
                {
                    continue;
                }

                var siteId = prodItem.SiteID;
                int? locationId = null;
                if (amProdMatlBflush.SiteID != null)
                {
                    siteId = amProdMatlBflush.SiteID;
                    locationId = amProdMatlBflush.LocationID;
                }

                var trans = matlbuilder.BuildTransactions(
                        amProdMatlBflush,
                        (InventoryItem) result,
                        (INLotSerClass) result,
						GetQuantityToIssue(amProdMatlBflush, currentFgQty),
                        amProdMatlBflush.UOM,
                        siteId,
                        locationId,
                        out var newException
                    );

                if (newException != null && orderType != null && orderType.BackflushUnderIssueMaterial == SetupMessage.ErrorMsg)
                {
                    exceptionList.Add(newException);
                }

                if (trans != null && trans.Count > 0)
                {
                    ammTrans.AddRange(trans);
                }
            }

            if (exceptionList.Count > 0)
            {
                throw new PXException(string.Join("; ", exceptionList));
            }

			MaterialTranBuilder.CacheProdMatlToGraph(ReleaseMatlGraph, matlbuilder.CachedProdMatl);
            MaterialTranBuilder.CreateMaterialTransaction(ReleaseMatlGraph, ammTrans, productionAmmTran);
        }

        protected virtual void Tool(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, bool orderUpdateOnly,
            bool reverseCost, AMProdItem prodItem)
        {
            foreach (PXResult<AMProdTool, AMToolMst, AMToolMstCurySettings> result in PXSelectJoin<AMProdTool,
                InnerJoin<AMToolMst, On<AMProdTool.toolID, Equal<AMToolMst.toolID>>,
				LeftJoin<AMToolMstCurySettings, On<AMProdTool.toolID, Equal<AMToolMstCurySettings.toolID>,
					And<AMToolMstCurySettings.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>,
                Where<AMProdTool.orderType, Equal<Required<AMProdTool.orderType>>,
                    And<AMProdTool.prodOrdID, Equal<Required<AMProdTool.prodOrdID>>,
                    And<AMProdTool.operationID, Equal<Required<AMProdTool.operationID>>,
                    And<AMProdTool.qtyReq, Greater<decimal0>>>>
                >>.Select(AmReleaseGraph, productionAmmTran.OrderType, productionAmmTran.ProdOrdID, amProdOper.OperationID))
            {
                var amProdTool = result.GetItem<AMProdTool>();
                var amToolMst = AmReleaseGraph.ToolMaster.Cache.LocateElse(result.GetItem<AMToolMst>());
				var toolCurySettings = AmReleaseGraph.ToolMasterCury.Cache.LocateElse(result.GetItem<AMToolMstCurySettings>());

				if (string.IsNullOrWhiteSpace(amToolMst?.ToolID) || string.IsNullOrWhiteSpace(amProdTool?.ToolID))
                {
                    continue;
                }

                var actualUses = currentFgQty.GetValueOrDefault() * amProdTool.QtyReq.GetValueOrDefault();
                if (actualUses == 0)
                {
                    continue;
                }

				if(toolCurySettings?.CuryID == null)
				{
					toolCurySettings = AmReleaseGraph.ToolMasterCury.Insert(new AMToolMstCurySettings
					{
						ToolID = amToolMst.ToolID,
						CuryID = AmReleaseGraph.Accessinfo.BaseCuryID,
						UnitCost = 0,
						ActualCost = 0,
						TotalCost = 0
					});
				}

                var tranAmount = actualUses * amProdTool?.UnitCost ?? 0 * (reverseCost ? -1 : 1);
                if (tranAmount != 0)
                {
                    if (!orderUpdateOnly)
                    {
                        ProductionGlTranBuilder.CreateAmGlLine(prodItem, productionAmmTran,
                            tranAmount, amToolMst.AcctID, amToolMst.SubID,
                            AMTranType.Tool, amProdOper.OperationID, BuildTransactionDescription(AMTranType.Tool, amToolMst.ToolID), null, amToolMst.ToolID, amProdTool.LineID);
                    }

					toolCurySettings.ActualCost = toolCurySettings.ActualCost.GetValueOrDefault() + tranAmount;
                    amProdTool.TotActCost = amProdTool.TotActCost.GetValueOrDefault() + tranAmount;
                }

                amToolMst.ActualUses += actualUses;
                amProdTool.TotActUses += actualUses;

                AmReleaseGraph.ToolMaster.Update(amToolMst);
                AmReleaseGraph.ProductionTool.Update(amProdTool);
				AmReleaseGraph.ToolMasterCury.Update(toolCurySettings);
            }
        }

        protected virtual void Overhead(AMProdOper amProdOper, AMMTran productionAmmTran, decimal? currentFgQty, bool orderUpdateOnly,
            bool reverseCost, AMProdItem prodItem)
        {
            var scrapQty = productionAmmTran.OrderType.EqualsWithTrim(amProdOper.OrderType) &&
                           productionAmmTran.ProdOrdID.EqualsWithTrim(amProdOper.ProdOrdID) &&
                           productionAmmTran.OperationID == amProdOper.OperationID
                ? productionAmmTran.BaseQtyScrapped.GetValueOrDefault()
                : 0m;

            foreach (PXResult<AMProdOvhd, AMOverhead, AMOverheadCurySettings> result in PXSelectJoin<AMProdOvhd,
                InnerJoin<AMOverhead, On<AMProdOvhd.ovhdID, Equal<AMOverhead.ovhdID>>,
				LeftJoin<AMOverheadCurySettings, On<AMOverheadCurySettings.ovhdID, Equal<AMOverhead.ovhdID>,
					And<AMOverheadCurySettings.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>,
				Where<AMProdOvhd.orderType, Equal<Required<AMProdOvhd.orderType>>,
                    And<AMProdOvhd.prodOrdID, Equal<Required<AMProdOvhd.prodOrdID>>,
                    And<AMProdOvhd.operationID, Equal<Required<AMProdOvhd.operationID>>,
                    And<AMProdOvhd.ovhdID, NotEqual<StringEmpty>>>>>
                        >.Select(AmReleaseGraph, productionAmmTran.OrderType, productionAmmTran.ProdOrdID, amProdOper.OperationID))
            {
                var amProdOvhd = AmReleaseGraph.ProductionOvhd.Cache.LocateElse((AMProdOvhd)result);
                var amOverhead = (AMOverhead) result;
				var ovhdCury = (AMOverheadCurySettings)result;

                var isReversingEntry = currentFgQty < 0 || scrapQty < 0;

				var matlList = new List<AMProdMatl>();
				decimal ovhdAmt;
				if (isReversingEntry)
				{
					var origProdOper = (AMProdOper)AmReleaseGraph.ProductionOpers.Cache.GetOriginal(amProdOper);
					ovhdAmt = CalcReturnOverheadAmount(amProdOper, origProdOper, amProdOvhd, amOverhead, currentFgQty.GetValueOrDefault(), scrapQty, ovhdCury);
				}
				else 
				{
					if (amOverhead.OvhdType == OverheadType.VarMatlCost)
						matlList = PXSelect<AMProdMatl,
						Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
							And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
							And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>>>>
							>.Select(AmReleaseGraph, amProdOper.OrderType, amProdOper.ProdOrdID, amProdOper.OperationID).RowCast<AMProdMatl>().ToList();

					ovhdAmt = CalcOverheadAmount(amProdOper, amProdOvhd, amOverhead, currentFgQty.GetValueOrDefault(),
					scrapQty, ovhdCury, matlList);
				}
				ovhdAmt = ovhdAmt * (reverseCost ? -1 : 1);
				if (ovhdAmt == 0)
                {
                    continue;
                }

                if (!orderUpdateOnly)
                {
                    var tranType = amOverhead.OvhdType == OverheadType.FixedType
                        ? AMTranType.FixOvhd
                        : AMTranType.VarOvhd;

                    ProductionGlTranBuilder.CreateAmGlLine(
						prodItem,
                        productionAmmTran,
                        ovhdAmt,
                        amOverhead.AcctID,
                        amOverhead.SubID,
                        tranType,
                        amProdOper.OperationID,
                        BuildTransactionDescription(tranType, amProdOvhd.OvhdID), null, amProdOvhd.OvhdID, amProdOvhd.LineID);
                }

                amProdOvhd.TotActCost += ovhdAmt;
                AmReleaseGraph.ProductionOvhd.Update(amProdOvhd);
            }
        }

		protected virtual decimal CalcOverheadAmount(AMProdOper amProdOper, AMProdOvhd amProdOvhd,
			AMOverhead amOverhead, decimal baseMoveQty, decimal scrapQty, AMOverheadCurySettings ovhdCury)
		{
			var matlList = PXSelect<AMProdMatl,
						Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
							And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
							And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>>>>
							>.Select(AmReleaseGraph, amProdOper.OrderType, amProdOper.ProdOrdID, amProdOper.OperationID).RowCast<AMProdMatl>().ToList();
			return CalcOverheadAmount(amProdOper, amProdOvhd, amOverhead, baseMoveQty, scrapQty, ovhdCury, matlList);
		}

		public virtual decimal CalcOverheadAmount(AMProdOper amProdOper, AMProdOvhd amProdOvhd,
            AMOverhead amOverhead, decimal baseMoveQty, decimal scrapQty, AMOverheadCurySettings ovhdCury, List<AMProdMatl> matlList)
        {
            if (amOverhead == null || string.IsNullOrWhiteSpace(amOverhead.OvhdID)
                || amProdOvhd == null || string.IsNullOrWhiteSpace(amProdOvhd.OvhdID)
                || amProdOper?.ProdOrdID == null)
            {
                return 0;
            }

            var ovhdAmt = 0m;

            var checkAgainstTotal = true;
            var factorCostRate = amProdOvhd.OFactor.GetValueOrDefault() * ovhdCury?.CostRate ?? 0;
            switch (amOverhead.OvhdType)
            {
                case OverheadType.FixedType:
                    if (amProdOvhd.TotActCost.GetValueOrDefault() == 0)
                    {
                        ovhdAmt = 0;
                        if (baseMoveQty > 0)
                        {
                            ovhdAmt = factorCostRate;
                        }
                    }
                    else
                    {
                        checkAgainstTotal = false;
                        ovhdAmt = 0;
                    }
                    break;

                case OverheadType.VarLaborHrs:
                    ovhdAmt = factorCostRate * amProdOper.ActualLaborTime.ToHours(9).GetValueOrDefault();
                    break;

                case OverheadType.VarMachHrs:
                    ovhdAmt = factorCostRate * amProdOper.ActualMachineTime.ToHours(9).GetValueOrDefault();
                    break;

                case OverheadType.VarLaborCost:
                    ovhdAmt = factorCostRate * amProdOper.ActualLabor.GetValueOrDefault();
                    break;

                case OverheadType.VarMatlCost:
                    decimal matlTotActCostSum = 0;
                    foreach (AMProdMatl amProdMatl in matlList)
                    {
                        matlTotActCostSum += amProdMatl.TotActCost.GetValueOrDefault();
                    }

                    if (matlTotActCostSum != 0)
                    {
                        ovhdAmt = factorCostRate * matlTotActCostSum;
                    }

                    break;
                case OverheadType.VarQtyComp:
                    checkAgainstTotal = false;
                    var qtyComp = baseMoveQty - scrapQty;
                    if (qtyComp < 0)
                    {
                        qtyComp = 0;
                    }

                    ovhdAmt = factorCostRate * qtyComp;
                    break;
                default:
                    checkAgainstTotal = false;
                    ovhdAmt = factorCostRate * baseMoveQty;
                    break;
            }

            if (ovhdAmt == 0)
            {
                return 0;
            }

            if (checkAgainstTotal)
            {
                ovhdAmt = ovhdAmt - amProdOvhd.TotActCost.GetValueOrDefault();
            }

            return PXCurrencyAttribute.BaseRound(AmReleaseGraph, ovhdAmt);
        }

		protected virtual decimal CalcReturnOverheadAmount(AMProdOper amProdOper, AMProdOvhd amProdOvhd,
			AMOverhead amOverhead, decimal baseMoveQty, decimal scrapQty, AMOverheadCurySettings ovhdCury)
		{
			var origProdOper = (AMProdOper)AmReleaseGraph.ProductionOpers.Cache.GetOriginal(amProdOper);
			return CalcReturnOverheadAmount(amProdOper, origProdOper, amProdOvhd, amOverhead, baseMoveQty, scrapQty, ovhdCury);
		}


		public virtual decimal CalcReturnOverheadAmount(AMProdOper amProdOper, AMProdOper origProdOper, AMProdOvhd amProdOvhd,
            AMOverhead amOverhead, decimal baseMoveQty, decimal scrapQty, AMOverheadCurySettings ovhdCury)
        {
            var ovhdAmt = 0m;
            if (amOverhead == null || string.IsNullOrWhiteSpace(amOverhead.OvhdID)
                || amProdOvhd == null || string.IsNullOrWhiteSpace(amProdOvhd.OvhdID)
                || amProdOper?.ProdOrdID == null)
            {
                return ovhdAmt;
            }

            if (origProdOper?.ProdOrdID == null)
            {
                return ovhdAmt;
            }

            var returnQty = Math.Abs(baseMoveQty);
            var returnScrap = Math.Abs(scrapQty);

            var operBaseQtyComplete = (amProdOper.BaseQtyComplete.GetValueOrDefault() - returnQty - scrapQty).NotLessZero();

            var factorCostRate = amProdOvhd.OFactor.GetValueOrDefault() * ovhdCury?.CostRate ?? 0;
            switch (amOverhead.OvhdType)
            {
                case OverheadType.FixedType:
                    if (operBaseQtyComplete == 0)
                    {
                        ovhdAmt = amProdOvhd.TotActCost.GetValueOrDefault();
                    }

                    break;

                case OverheadType.VarLaborHrs:
                    var laborTimeReturn = (origProdOper.ActualLaborTime.GetValueOrDefault() - amProdOper.ActualLaborTime.GetValueOrDefault()).NotLessZero();
                    ovhdAmt = factorCostRate * laborTimeReturn.ToHours(9);
                    break;

                case OverheadType.VarMachHrs:
                    var machineTimeReturn = (origProdOper.ActualMachineTime.GetValueOrDefault() - amProdOper.ActualMachineTime.GetValueOrDefault()).NotLessZero();
                    ovhdAmt = factorCostRate * machineTimeReturn.ToHours(9);
                    break;

                case OverheadType.VarLaborCost:
                    var laborCostReturn = (origProdOper.ActualLabor.GetValueOrDefault() - amProdOper.ActualLabor.GetValueOrDefault()).NotLessZero();
                    ovhdAmt = factorCostRate * laborCostReturn;
                    break;

                case OverheadType.VarMatlCost:

                    // If full qty returning just return the full overhead amount
                    if (operBaseQtyComplete == 0)
                    {
                        ovhdAmt = amProdOvhd.TotActCost.GetValueOrDefault();
                        break;
                    }

                    //else calculate material per each using totactcost for a per unit cost
                    // This is incorrect because we really do not know what was used from the last transaction.
                    //  Task #2908 to calc overhead by matl on the material transaction.

                    // TEMP REMOVAL UNTIL 2908 is resolved
                    //var planMatlTotalCost = ProductionCostCalculator.GetPlannedMaterialCost(AmReleaseGraph, amProdOper, amProdOper.BaseTotalQty.GetValueOrDefault())?.TotalCost ?? 0m;
                    //if (planMatlTotalCost != 0 && amProdOper.BaseTotalQty.GetValueOrDefault() != 0)
                    //{
                    //    var perUnit = planMatlTotalCost / amProdOper.BaseTotalQty.GetValueOrDefault();
                    //    var totalReturn = PXCurrencyAttribute.BaseRound(AmReleaseGraph, (returnQty + returnScrap) * perUnit);
                    //    ovhdAmt = factorCostRate * totalReturn;
                    //}

                    break;
                case OverheadType.VarQtyComp:
                    var qtyComp = returnQty + returnScrap;
                    ovhdAmt = factorCostRate * qtyComp;
                    break;
                default:
                    ovhdAmt = factorCostRate * returnQty;
                    break;
            }

            if (ovhdAmt > amProdOvhd.TotActCost.GetValueOrDefault())
            {
                ovhdAmt = amProdOvhd.TotActCost.GetValueOrDefault();
            }

            return PXCurrencyAttribute.BaseRound(AmReleaseGraph, ovhdAmt * -1);
        }

        /// <summary>
        /// WIP Complete by operation is not calculated as a record in the cost batch (one record for each operation)
        /// </summary>
        public virtual void CreateWipCompleteCostEntry(AMMTran moveTran, AMProdOper wipCompleteProdOper, decimal wipCompleteTotal, decimal moveQty)
        {
            if (wipCompleteTotal == 0)
            {
                return;
            }

            if (moveTran?.DocType == null)
            {
                throw new PXArgumentException(nameof(moveTran));
            }

            if (wipCompleteProdOper?.ProdOrdID == null)
            {
                throw new PXArgumentException(nameof(wipCompleteProdOper));
            }

            ProductionGlTranBuilder.CreateNonGLCostBatchEntry(
                moveTran,
                wipCompleteProdOper.OperationID,
                wipCompleteTotal,
                moveQty,
                AMTranType.OperWIPComplete,
                BuildTransactionDescription(AMTranType.OperWIPComplete, wipCompleteProdOper.OperationCD));
        }

        public virtual void CreateInventoryCostAdjEntry(AMBatch costBatch, AMMTran moveTran, decimal costTranAmt, decimal moveQty)
        {
            if (costTranAmt == 0)
            {
                return;
            }

            if (moveTran?.DocType == null)
            {
                throw new PXArgumentException(nameof(moveTran));
            }

            //initialize GL graph
            JournalEntry journalEntryGraph = PXGraph.CreateInstance<JournalEntry>();
            journalEntryGraph.Clear();

            //Used for JAMS GL batches that are stored in AMMtran
            ProductionCostEntry amGlTranGraph = PXGraph.CreateInstance<ProductionCostEntry>();
            amGlTranGraph.Clear();
            amGlTranGraph.batch.Current = costBatch;

            var newTranBuilder = new ProductionGLTranBuilder(journalEntryGraph, amGlTranGraph);

            var newCostTran = newTranBuilder.CreateNonGLCostBatchEntry(
                moveTran,
                moveTran.OperationID,
                costTranAmt,
                moveQty,
                AMTranType.InventoryCostAdj,
                BuildTransactionDescription(AMTranType.InventoryCostAdj));

            newTranBuilder.Save();
        }

        public static bool UsingAlternativeUom(AMMTran moveTran)
        {
            return moveTran != null
                && (moveTran.Qty.GetValueOrDefault() != moveTran.BaseQty.GetValueOrDefault()
                || moveTran.QtyScrapped.GetValueOrDefault() != moveTran.BaseQtyScrapped.GetValueOrDefault());
        }

        public static string BuildTransactionDescription(string tranType, string costDesc = "")
        {
            string tranDesc = AMTranType.GetTranDescription(tranType);

            if (!string.IsNullOrWhiteSpace(tranDesc) && !string.IsNullOrWhiteSpace(costDesc))
            {
                tranDesc = $"{tranDesc.Trim()}: {costDesc.Trim()}";
            }

            return tranDesc;
        }

        /// <summary>
        /// Finds the correct operation record to use for calculating operation totals.
        /// </summary>
        /// <param name="graph">Calling graph</param>
        /// <param name="amProdOper">Selected AMProdOper record</param>
        /// <param name="updatedOperations">processing storage of updated operations</param>
        /// <returns>The correct AMProdOper record to use during processing</returns>
        private static AMProdOper FindProdOperForActualCost(PXGraph graph, AMProdOper amProdOper, ref Dictionary<int, AMProdOper> updatedOperations)
        {
            if(amProdOper == null || string.IsNullOrWhiteSpace(amProdOper.ProdOrdID) || amProdOper.OperationID == null)
            {
                throw new PXArgumentException(nameof(amProdOper));
            }

            if (updatedOperations.ContainsKey(amProdOper.OperationID.GetValueOrDefault()))
            {
                return updatedOperations[amProdOper.OperationID.GetValueOrDefault()];
            }

            AMProdOper prodOper = graph.Caches<AMProdOper>().LocateElseCopy(amProdOper);

            //Set operation costs to zero to add up later. Call the update at the end should still allow sumcalc to work.
            prodOper.ActualLabor = 0m;
            prodOper.ActualLaborTime = 0;
            prodOper.ActualMachine = 0m;
            prodOper.ActualMaterial = 0m;
            prodOper.ActualTool = 0m;
            prodOper.ActualFixedOverhead = 0m;
            prodOper.ActualVariableOverhead = 0m;
            prodOper.WIPAdjustment = 0m;
            prodOper.ScrapAmount = 0m;
            prodOper.WIPComp = 0m;
            prodOper.ActualSubcontract = 0m;
			prodOper.BaseMaterialQty = 0m;

            updatedOperations.Add(prodOper.OperationID.GetValueOrDefault(), prodOper);

            return prodOper;
        }

        public static void UpdateProdOperActualCostTotals(PXGraph graph, AMProdItem amproditem)
        {
            if (graph == null)
            {
                throw new PXArgumentException(nameof(graph));
            }

            if (amproditem == null
                || string.IsNullOrWhiteSpace(amproditem.OrderType)
                || string.IsNullOrWhiteSpace(amproditem.ProdOrdID))
            {
                throw new PXArgumentException(nameof(amproditem));
            }

            AMProdTotal amprodtotal = PXSelect<AMProdTotal,
                Where<AMProdTotal.orderType, Equal<Required<AMProdTotal.orderType>>,
                    And<AMProdTotal.prodOrdID, Equal<Required<AMProdTotal.prodOrdID>>>>
            >.Select(graph, amproditem.OrderType, amproditem.ProdOrdID);

            UpdateProdOperActualCostTotals(graph, amproditem, amprodtotal);
        }

		/// <summary>
		/// Calculates all costs for the <see cref="AMProdOper"/> and <see cref="AMProdTotal"/> actual values
		/// </summary>
		/// <param name="graph">Calling graph</param>
		/// <param name="amproditem">Production Item DAC to update costs</param>
		/// <param name="amprodtotal"></param>
		public static void UpdateProdOperActualCostTotals(PXGraph graph, AMProdItem amproditem, AMProdTotal amprodtotal)
		{
			if (graph == null)
			{
				throw new PXArgumentException(nameof(graph));
			}

			if (string.IsNullOrWhiteSpace(amproditem?.OrderType) || string.IsNullOrWhiteSpace(amproditem.ProdOrdID))
			{
				throw new PXArgumentException(nameof(amproditem));
			}

			// Check ProdTotal for record, add new if null
			if (amprodtotal == null)
			{
				amprodtotal = new AMProdTotal
				{
					OrderType = amproditem.OrderType,
					ProdOrdID = amproditem.ProdOrdID
				};

				if (graph.Caches[typeof(AMProdTotal)].IsDirty != true)
				{
					amprodtotal = (AMProdTotal)graph.Caches[typeof(AMProdTotal)].Insert(amprodtotal);
				}
			}

			if (amprodtotal.PlanCostDate == null)
			{
				amprodtotal.PlanCostDate = amprodtotal.CreatedDateTime ?? amproditem.ProdDate;
				amprodtotal = (AMProdTotal)graph.Caches[typeof(AMProdTotal)].Update(amprodtotal);
			}

			graph.Caches[typeof(AMProdTotal)].Current = amprodtotal;
			// DO NOT UPDATE AMPRODTOTAL BELOW HERE...

			var prodItemWipCompDirect = 0m;
			var updatedOperations = new Dictionary<int, AMProdOper>();
			var isStandardCostItem = amproditem.CostMethod == CostMethod.Standard;

			//Index: AMMTran_IX_ReleasedByOrder
			PXResultset<AMMTranCostTotals, AMProdOper> results = PXSelectJoin<AMMTranCostTotals,
				InnerJoin<AMProdOper, On<AMMTranCostTotals.orderType, Equal<AMProdOper.orderType>,
					And<AMMTranCostTotals.prodOrdID, Equal<AMProdOper.prodOrdID>,
					And<AMMTranCostTotals.operationID, Equal<AMProdOper.operationID>>>>>,
				Where<AMMTranCostTotals.orderType, Equal<Required<AMMTranCostTotals.orderType>>,
					And<AMMTranCostTotals.prodOrdID, Equal<Required<AMMTranCostTotals.prodOrdID>>>>
			>.Select<PXResultset<AMMTranCostTotals, AMProdOper>>(graph, amproditem.OrderType, amproditem.ProdOrdID);

			// Released transactions as marked in the database
			UpdateProdOperActualCostTotals<AMMTranCostTotals>(graph, amproditem, updatedOperations, results, out var prodItemWipCompDirectOut);
			prodItemWipCompDirect += prodItemWipCompDirectOut;

			// Released transaction as marked in cache (not yet as released in the DB)
			UpdateProdOperActualCostTotals<AMMTran>(graph, amproditem, updatedOperations,
				GetCachedReleasedTransactions(graph, amproditem, updatedOperations),
				out prodItemWipCompDirectOut);
			prodItemWipCompDirect += prodItemWipCompDirectOut;

			if ((amproditem.Function == OrderTypeFunction.Disassemble || isStandardCostItem) && amproditem.WIPComp.GetValueOrDefault() != prodItemWipCompDirect)
			{
				// Not tracking WIP Complete by Operation for (Direct update to the order):
				//  + disassemble order types. 
				//  + standard cost items of regular orders.
				amproditem.WIPComp = prodItemWipCompDirect;
				amproditem = (AMProdItem)graph.Caches<AMProdItem>().Update(amproditem);
			}

			foreach (var updatedOper in updatedOperations.Values)
			{
				var operHasCost = updatedOper.HasActualCost.GetValueOrDefault();
				if ((operHasCost || updatedOper.BaseMaterialQty.GetValueOrDefault() != 0) &&
					updatedOper.StatusID == ProductionOrderStatus.Released)
				{
					updatedOper.StatusID = ProductionOrderStatus.InProcess;

					if (amproditem.Released == true && amproditem.HasTransactions == false)
					{
						amproditem.HasTransactions = true;
						amproditem = ProdDetail.RaiseProdItemEvent(graph, amproditem, AMProdItem.Events.Select(ev => ev.UpdateStatus));
					}
				}

				if (!operHasCost &&
					updatedOper.BaseMaterialQty.GetValueOrDefault() == 0 &&
					updatedOper.QtyComplete.GetValueOrDefault() == 0 &&
					updatedOper.StatusID == ProductionOrderStatus.InProcess)
				{
					updatedOper.StatusID = ProductionOrderStatus.Released;
				}

				if (updatedOper.PlanCostDate == null)
				{
					updatedOper.PlanCostDate = updatedOper.CreatedDateTime ?? amproditem.ProdDate;
				}

				if (updatedOper.ActStartDate == null && (updatedOper.HasActualCost.GetValueOrDefault() ||
														 updatedOper.QtyComplete.GetValueOrDefault() != 0m ||
														 updatedOper.QtyScrapped.GetValueOrDefault() != 0m ||
														 updatedOper.ActualLaborTime.GetValueOrDefault() != 0 ||
														 updatedOper.ActualMachineTime.GetValueOrDefault() != 0))
				{
					updatedOper.ActStartDate = PX.Objects.AM.Common.Dates.Now;
				}

				graph.Caches<AMProdOper>().Update(updatedOper);
			}
		}

		private static void UpdateProdOperActualCostTotals<T>(PXGraph graph, AMProdItem amproditem,
			Dictionary<int, AMProdOper> updatedOperations, PXResultset<T, AMProdOper> results, out decimal prodItemWipCompDirect)
			where T : class, IBqlTable, IProdCostTran, new()
		{
			prodItemWipCompDirect = 0m;
			if(results == null)
			{
				return;
			}

			var isStandardCostItem = amproditem.CostMethod == CostMethod.Standard;

			foreach (PXResult<T, AMProdOper> result in results)
			{
				var tranLine = result.GetItem<T>();
				var prodOper = FindProdOperForActualCost(graph, result, ref updatedOperations);

				if (string.IsNullOrWhiteSpace(tranLine?.ProdOrdID) || string.IsNullOrWhiteSpace(prodOper?.ProdOrdID))
				{
					continue;
				}

				var isMoveTran = tranLine.DocType == AMDocType.Labor || tranLine.DocType == AMDocType.Move;
				switch (tranLine.TranType)
				{
					case AMTranType.BFLabor:        //Labor Totals
					case AMTranType.Labor:
						prodOper.ActualLabor += tranLine.TranAmt.GetValueOrDefault();
						prodOper.ActualLaborTime += tranLine.LaborTime.GetValueOrDefault();
						break;
					case AMTranType.Machine:        //Machine Totals
						prodOper.ActualMachine += tranLine.TranAmt.GetValueOrDefault();
						break;
					case AMTranType.Return:
					case AMTranType.Issue:          //Material/Sub Totals
						if (tranLine.SubcontractSource == null || tranLine.SubcontractSource == AMSubcontractSource.None)
						{
							prodOper.ActualMaterial += tranLine.TranAmt.GetValueOrDefault();
							// Assists in determining operation status
							prodOper.BaseMaterialQty = prodOper.BaseMaterialQty.GetValueOrDefault() + tranLine.BaseQty.GetValueOrDefault();
							break;
						}

						if (tranLine.SubcontractSource == AMSubcontractSource.Purchase ||
							tranLine.SubcontractSource == AMSubcontractSource.PurchaseAndMove ||
							tranLine.SubcontractSource == AMSubcontractSource.DropShip ||
							tranLine.SubcontractSource == AMSubcontractSource.ShipToVendor)
						{
							prodOper.ActualSubcontract += tranLine.TranAmt.GetValueOrDefault();
							// Assists in determining operation status
							prodOper.BaseMaterialQty = prodOper.BaseMaterialQty.GetValueOrDefault() + tranLine.BaseQty.GetValueOrDefault();
						}
						break;
					case AMTranType.Tool:           //Tool Totals
						prodOper.ActualTool += tranLine.TranAmt.GetValueOrDefault();
						break;
					case AMTranType.FixOvhd:        //Fixed Overhead Totals
						prodOper.ActualFixedOverhead += tranLine.TranAmt.GetValueOrDefault();
						break;
					case AMTranType.VarOvhd:        //Variable Overhead Totals
						prodOper.ActualVariableOverhead += tranLine.TranAmt.GetValueOrDefault();
						break;
					case AMTranType.WIPadjustment:
					case AMTranType.WIPvariance:
						prodOper.WIPAdjustment += tranLine.TranAmt.GetValueOrDefault();
						break;
					case AMTranType.OperWIPComplete: //WIP Complete Total
					case AMTranType.InventoryCostAdj: //Inventory Cost Adjustment
						if (!isStandardCostItem)
						{
							prodOper.WIPComp += tranLine.TranAmt.GetValueOrDefault();
						}
						break;
					case AMTranType.Disassembly:
						prodItemWipCompDirect += tranLine.TranAmt.GetValueOrDefault() * -1;
						break;
					case AMTranType.Receipt:
						if (tranLine.DocType == AMDocType.Material && tranLine.IsByproduct.GetValueOrDefault())
						{
							prodOper.ActualMaterial += tranLine.TranAmt.GetValueOrDefault();
							break;
						}
						if (tranLine.DocType == AMDocType.Disassembly)
						{
							if (tranLine.IsScrap.GetValueOrDefault())
							{
								prodOper.ScrapAmount += tranLine.TranAmt.GetValueOrDefault();
								break;
							}

							prodOper.ActualMaterial += tranLine.TranAmt.GetValueOrDefault() * -1;
							break;
						}
						if (isMoveTran && isStandardCostItem && tranLine.LastOper.GetValueOrDefault())
						{
							prodItemWipCompDirect += tranLine.TranAmt.GetValueOrDefault();
						}
						break;
					case AMTranType.Adjustment:
						if (tranLine.DocType == AMDocType.Disassembly)
						{
							if(tranLine.LineNbr == 0)
							{
								// Assumes this is the main disassembly item which also shows a tran line and when "Correcting" results in an Adjustment
								prodItemWipCompDirect += tranLine.TranAmt.GetValueOrDefault();
								break;
							}
							if (tranLine.IsScrap.GetValueOrDefault())
							{
								prodOper.ScrapAmount += tranLine.TranAmt.GetValueOrDefault() * -1;
								break;
							}

							prodOper.ActualMaterial += tranLine.TranAmt.GetValueOrDefault();
						}
						else if (isMoveTran && isStandardCostItem && tranLine.LastOper.GetValueOrDefault())
						{
							prodItemWipCompDirect += tranLine.TranAmt.GetValueOrDefault();
						}
						break;
					case AMTranType.ScrapWriteOff:
					case AMTranType.ScrapQuarantine:
						prodOper.ScrapAmount += tranLine.TranAmt.GetValueOrDefault();
						break;
				}
			}
		}

		private static PXResultset<AMMTran, AMProdOper> GetCachedReleasedTransactions(PXGraph graph, AMProdItem amproditem,
			Dictionary<int, AMProdOper> updatedOperations)
		{
			var resultset = new PXResultset<AMMTran, AMProdOper>();

			var cache = graph.Caches[typeof(AMMTran)];
			foreach(AMMTran tran in cache.Updated.RowCast<AMMTran>()
				.Where(r => r.OrderType == amproditem.OrderType && r.ProdOrdID == amproditem.ProdOrdID && r.Released == true))
			{
				var origReleased = cache.GetValueOriginal<AMMTran.released>(tran) as bool?;
				if(origReleased.GetValueOrDefault())
				{
					// already released and not what we want here
					continue;
				}

				var prodOper = GetProdOper(graph, tran, updatedOperations);
				if(prodOper?.ProdOrdID == null || tran?.ProdOrdID == null)
				{
					continue;
				}

				resultset.Add(new PXResult<AMMTran, AMProdOper>(tran, prodOper));
			}

			return resultset;
		}

		private static AMProdOper GetProdOper(PXGraph graph, IProdOper prodOper, Dictionary<int, AMProdOper> updatedOperations)
		{
			var operationID = prodOper?.OperationID ?? 0;
			if(operationID == 0)
			{
				return null;
			}

			if(updatedOperations != null && updatedOperations.ContainsKey(operationID))
			{
				return updatedOperations[operationID];
			}

			// Find will use cached value otherwise a trip to the DB
			return AMProdOper.PK.Find(graph, prodOper.OrderType, prodOper.ProdOrdID, operationID);
		}

        /// <summary>
        /// Calculates costs for the list of production ids
        /// </summary>
        /// <param name="list">list of production item keys</param>
        /// <param name="graph">Calling graph</param>
        public static void UpdateProdItemCosts(List<AMProdItem> list, PXGraph graph)
        {
            AMProdItem currentAMProdItem = null;

            try
            {
                foreach (var prodItem in list)
                {
                    currentAMProdItem = prodItem;

					AMProdItem prodrec = (AMProdItem)graph.Caches[typeof(AMProdItem)].Locate(prodItem)
						?? PXSelect<AMProdItem,
						Where<AMProdItem.orderType, Equal<Required<AMProdItem.orderType>>,
							And<AMProdItem.prodOrdID, Equal<Required<AMProdItem.prodOrdID>>>>
						>.Select(graph, currentAMProdItem.OrderType, currentAMProdItem.ProdOrdID);

                    UpdateProdOperActualCostTotals(graph, prodrec);
                }
            }
            catch (Exception)
            {
                if (currentAMProdItem != null)
                {
                    PXTrace.WriteWarning(Messages.GetLocal(Messages.ExceptionInUpdatingProductionCosts,
                        currentAMProdItem.OrderType.TrimIfNotNullEmpty(), currentAMProdItem.ProdOrdID.TrimIfNotNullEmpty()));
                }
                throw;
            }
        }

        protected static decimal GetPlanOperQty(PXGraph graph, AMProdItem amProdItem)
        {
            if (amProdItem.BaseQtytoProd.GetValueOrDefault() <= 0 && amProdItem.QtytoProd.GetValueOrDefault() > 0)
            {
                decimal? qtyInBase = 0;
                if (UomHelper.TryConvertToBaseQty<AMProdItem.inventoryID>(graph.Caches[typeof(AMProdItem)],
                    amProdItem, amProdItem.UOM, amProdItem.QtytoProd.GetValueOrDefault(), out qtyInBase))
                {
                    return qtyInBase.GetValueOrDefault();
                }
            }

            return amProdItem.BaseQtytoProd.GetValueOrDefault();
        }

        public static AMProdOper UpdatePlannedOperTotal(PXGraph graph, AMProdItem amProdItem, AMProdOper amProdOper)
        {
            return UpdatePlannedOperTotal(graph, amProdItem, amProdOper, GetPlanOperQty(graph, amProdItem));
        }

        protected static AMProdOper UpdatePlannedOperTotal(PXGraph graph, AMProdItem amProdItem, AMProdOper amProdOper, decimal planQty)
        {
            var laborHours = ProductionCostCalculator.GetPlannedLaborHoursTotal(amProdOper, planQty);
            var laborCosts = ProductionCostCalculator.GetPlannedLaborCost(graph, amProdOper, planQty, planQty, laborHours);
            var machineTime = ProductionCostCalculator.GetPlannedMachineTimeTotalRaw(amProdOper, planQty);
            var machineHours = machineTime.ToHours(9);
            var machineCosts = ProductionCostCalculator.GetPlannedMachineCost(graph, amProdOper, planQty, machineHours);
            var materialCosts = ProductionCostCalculator.GetPlannedMaterialCost(graph, amProdOper, planQty);
            var toolCosts = ProductionCostCalculator.GetPlannedToolCost(graph, amProdOper, planQty);
            var fixedOverheadCosts = ProductionCostCalculator.GetPlannedFixedOverheadCost(graph, amProdOper, planQty);
            var variableOverheadCosts = ProductionCostCalculator.GetPlannedVariableOverheadCost(graph, amProdOper, planQty, planQty, planQty,
                laborCosts?.UnitCost.GetValueOrDefault(), ((materialCosts?.RegularMaterial?.UnitCost).GetValueOrDefault() + (materialCosts?.Subcontract?.UnitCost).GetValueOrDefault()),
                laborHours.GetValueOrDefault(), machineHours.GetValueOrDefault());

            amProdOper.PlanQtyToProduce = planQty;
            amProdOper.PlanLaborTime = (laborHours*60m).ToCeilingInt();
            amProdOper.PlanLabor = laborCosts?.TotalCost.GetValueOrDefault();
            amProdOper.PlanMachineTime = machineTime.ToCeilingInt();
            amProdOper.PlanMachine = machineCosts.TotalCost.GetValueOrDefault();
            amProdOper.PlanMaterial = (materialCosts?.RegularMaterial?.TotalCost).GetValueOrDefault() * (amProdItem.Function == OrderTypeFunction.Disassemble ? -1 : 1);
            amProdOper.PlanTool = toolCosts.TotalCost.GetValueOrDefault();
            amProdOper.PlanFixedOverhead = fixedOverheadCosts.TotalCost.GetValueOrDefault();
            amProdOper.PlanVariableOverhead = variableOverheadCosts.TotalCost.GetValueOrDefault();
            amProdOper.PlanCostDate = graph.Accessinfo.BusinessDate;
            amProdOper.PlanSubcontract = (materialCosts?.Subcontract?.TotalCost).GetValueOrDefault();
            amProdOper.PlanReferenceMaterial = (materialCosts?.ReferenceMaterial?.TotalCost).GetValueOrDefault();

            return graph.Caches[typeof(AMProdOper)].Update(amProdOper) as AMProdOper;
        }

        public static void UpdatePlannedProductionTotals(PXGraph graph, AMProdItem amProdItem, AMProdTotal amProdTotal)
        {
            if(graph == null || amProdItem == null || amProdTotal == null
                || !amProdItem.ProdOrdID.EqualsWithTrim(amProdTotal.ProdOrdID))
            {
                return;
            }

            UpdatePlannedProductionTotals(graph, amProdItem, amProdTotal, PXSelect<AMProdOper,
                Where<AMProdOper.orderType, Equal<Required<AMProdOper.orderType>>,
                    And<AMProdOper.prodOrdID, Equal<Required<AMProdOper.prodOrdID>>>>
            >.Select(graph, amProdItem.OrderType, amProdItem.ProdOrdID).ToLocatedFirstTableList(graph));
        }

        public static void UpdatePlannedProductionTotals(PXGraph graph, AMProdItem amProdItem, AMProdTotal amProdTotal, List<AMProdOper> amProdOpers)
        {
            if (graph == null || amProdItem == null || amProdTotal == null
                || !amProdItem.ProdOrdID.EqualsWithTrim(amProdTotal.ProdOrdID))
            {
                return;
            }

            var planQty = GetPlanOperQty(graph, amProdItem);

            foreach (AMProdOper amProdOper in amProdOpers.Where(x => x.StatusID != ProductionOrderStatus.Completed))
            {
                UpdatePlannedOperTotal(graph, amProdItem, graph.Caches[typeof(AMProdOper)].LocateElse2(amProdOper), planQty);
            }

            amProdTotal.PlanQtyToProduce = planQty;
            amProdTotal.PlanCostDate = graph.Accessinfo.BusinessDate;

            graph.Caches[typeof(AMProdTotal)].Update(amProdTotal);
        }

		public struct MaterialReturnSummary
		{
			public decimal? BaseQuantity;
			public decimal? BaseUnitCost;
			public decimal? TranUnitCost;
			public decimal? TotalCost;
			/// <summary>
			/// Returning more than issued?
			/// </summary>
			public bool IsOverReturn;
			public string Message;
		}

        /// <summary>
        /// Check a dac decimal field to see if the new value had the sign changed [ (+/-) to (-/+) ]
        /// </summary>
        /// <returns>True if the signs have changed, false for all other conditions</returns>
        public static bool SignsChanged(decimal? newValue, object oldValue)
        {
            if (newValue == null || oldValue == null)
            {
                return false;
            }

            decimal? nullableDecimal = Convert.ToDecimal(oldValue);

            return (newValue < 0 && nullableDecimal >= 0)
                    || (nullableDecimal < 0 && newValue >= 0);
        }

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
        public static bool CheckUnderIssuedMaterial(PXGraph graph, AMMTran ammTran, string setupMessageLevel, bool stopOnFirstCheckException, out AMTransactionFailedCheckException exception)
        {
            exception = null;
            if (ammTran?.DocType == null || ammTran.OrderType == null || ammTran.ProdOrdID == null || ammTran.OperationID == null)
            {
                return false;
            }

            return CheckUnderIssuedMaterial(graph, ammTran, MoveOperationQtyBuilder.ConstructSingleBuilder(graph, ammTran), setupMessageLevel, stopOnFirstCheckException, out exception);
        }

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
        public static bool CheckUnderIssuedMaterial(PXGraph graph, AMMTran ammTran,
            MoveOperationQtyTotals operationTotals, string setupMessageLevel, bool stopOnFirstCheckException,
            out AMTransactionFailedCheckException exception)
        {
            exception = null;
            if (ammTran?.DocType == null
                || ammTran.OrderType == null
                || ammTran.ProdOrdID == null
                || (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0)
                || string.IsNullOrWhiteSpace(setupMessageLevel)
                || setupMessageLevel == SetupMessage.AllowMsg
                || (setupMessageLevel == SetupMessage.WarningMsg
                    && (graph.IsImport || graph.IsContractBasedAPI))
                || operationTotals == null)
            {
                return false;
            }

            if (ammTran.DocType != AMDocType.Move
                && ammTran.DocType != AMDocType.Labor
                && ammTran.DocType != AMDocType.Disassembly)
            {
                throw new PXException(Messages.GetLocal(Messages.IncorrectDocTypeForProcess, AMDocType.GetDocTypeDesc(ammTran.DocType)));
            }

            if (operationTotals.OperationTotals.Count == 0)
            {
                return false;
            }

            var maxMaterial = 8;
            var materialCntr = 0;
            var sb = new StringBuilder();
            var transactionTotal = operationTotals.GetTransactionOperationTotal();
            if (transactionTotal?.ProdOper == null)
            {
                return false;
            }

            foreach (AMProdMatlInventory prodMatl in PXSelect<
                AMProdMatlInventory,
                Where<AMProdMatlInventory.orderType, Equal<Required<AMProdMatlInventory.orderType>>,
                    And<AMProdMatlInventory.prodOrdID, Equal<Required<AMProdMatlInventory.prodOrdID>>,
                    And<AMProdMatlInventory.operationCD, LessEqual<Required<AMProdMatlInventory.operationCD>>,
                    And<AMProdMatlInventory.bFlush, Equal<False>>>>>>
                .Select(graph, transactionTotal.ProdOper.OrderType, transactionTotal.ProdOper.ProdOrdID, transactionTotal.ProdOper.OperationCD))
            {
                if (prodMatl?.ProdOrdID == null ||
                    prodMatl.QtyReq.GetValueOrDefault() <= 0)
                {
                    continue;
                }

                var oper = operationTotals.GetOperationTotal(prodMatl);
                if (oper == null)
                {
                    continue;
                }

                //Using the BaseQtyComplete from the MoveOperationQtyTotal will contain the total from previous and current transaction
                var totalExpected = prodMatl.GetTotalReqQtyCompanyRounded(oper.ProdOper?.BaseQtyComplete ?? 0m);
                if (UomHelper.QuantityRound(prodMatl.QtyActual.GetValueOrDefault()) >= totalExpected || totalExpected <= 0)
                {
                    continue;
                }

                sb.AppendLine(Messages.GetLocal(
                    Messages.UnderIssuedMaterial,
                    prodMatl.InventoryCD.TrimIfNotNullEmpty(),
                    prodMatl.OrderType.TrimIfNotNullEmpty(),
                    prodMatl.ProdOrdID.TrimIfNotNullEmpty(),
                    prodMatl.OperationCD,
                    prodMatl.LineID.GetValueOrDefault(),
                    prodMatl.UOM.TrimIfNotNullEmpty(),
                    UomHelper.FormatQty(prodMatl.QtyActual),
                    UomHelper.FormatQty(totalExpected)));

                materialCntr++;

                if (stopOnFirstCheckException || materialCntr >= maxMaterial)
                {
                    break;
                }
            }

            if (sb.Length == 0)
            {
                return false;
            }

            exception = new AMTransactionFailedCheckException(sb.ToString())
            {
                IsWarning = setupMessageLevel != SetupMessage.ErrorMsg
            };
            return true;
        }

		public static void CheckControlPointQuantity(AMMTran tran, MoveOperationQtyTotals operationTotals, AMProdItem prodItem, out string errorMessage)
		{
			errorMessage = null;
			if(operationTotals == null || !operationTotals.HasControlPoints)
			{
				return;
			}

			var operTotalList = operationTotals.OperationTotalsList;
			var tranTotal = operTotalList.Where(t => t.ProdOper.OperationID == tran.OperationID).FirstOrDefault();
			if (tranTotal == null)
			{
				return;
			}

			var isNegativeTransaction = tran.Qty < 0 || tran.QtyScrapped < 0;

			if (!prodItem.AutoBackwardReporting.GetValueOrDefault() && tran.LastOper == false)
			{
				return;
			}
			else if(!prodItem.AutoBackwardReporting.GetValueOrDefault() && tran.LastOper == true)
			{
				tranTotal.ProdOper.BaseQtytoProd = operTotalList.Select(s=>s.ProdOper).Where(t => t.ControlPoint == true).Min(m => m.BaseQtyComplete);
			}

			if (!prodItem.AutoBackwardReporting.GetValueOrDefault() && operationTotals.HasControlPoints && tran.LastOper == true
				&& tranTotal.ProdOper.BaseQtyComplete.GetValueOrDefault() > tranTotal.ProdOper.BaseQtytoProd.GetValueOrDefault())
			{
				errorMessage = Messages.GetLocal(Messages.MoveControlPointQtyAvailableWithoutBackwardReporting, tranTotal.ProdOper?.OrderType, tranTotal.ProdOper?.ProdOrdID, tranTotal.ProdOper?.OperationCD);
				return;
			}

			var oparationID = isNegativeTransaction
			? tranTotal.NextControlPointOperationID
			: tranTotal.PriorControlPointOperationID;

			if (oparationID == null)
			{
				return;
			}
			var controlPointOper = operTotalList.Where(t => t.ProdOper.OperationID == oparationID).FirstOrDefault();


			if (isNegativeTransaction && tranTotal.ProdOper.BaseQtyComplete + tranTotal.ProdOper.BaseQtyScrapped >= controlPointOper.ProdOper.BaseQtyComplete + controlPointOper.ProdOper.BaseQtyScrapped)
			{
				return;
			}
			else if(!isNegativeTransaction && tranTotal.ProdOper.BaseQtyComplete + tranTotal.ProdOper.BaseQtyScrapped <= controlPointOper.ProdOper.BaseQtyComplete + controlPointOper.ProdOper.BaseQtyScrapped)
			{
				return;
			}

			if (isNegativeTransaction)
			{
                errorMessage = Messages.GetLocal(Messages.MoveConstrolPointReversalQty, UomHelper.FormatQty(Math.Abs(tranTotal.CurrentMoveBaseQty)), UomHelper.FormatQty(controlPointOper.ProdOper.QtyComplete),
					controlPointOper.ProdOper.OperationCD, UomHelper.FormatQty(tranTotal.ProdOper.QtyComplete), tranTotal.ProdOper.OperationCD, tranTotal.ProdOper?.OrderType, tranTotal.ProdOper?.ProdOrdID);
			}
			else
			{
                errorMessage = Messages.GetLocal(Messages.MoveControlPointQtyAvailable, tranTotal.ProdOper?.OrderType, tranTotal.ProdOper?.ProdOrdID, tranTotal.ProdOper?.OperationCD);
			}			
		}

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
		public static bool CheckMoveOnCompletedOperation(PXCache cache, AMMTran ammTran, string setupMessageLevel, out AMTransactionFailedCheckException exception)
        {
            exception = null;

            if (ammTran == null
                || ammTran.DocType == null
                || ammTran.OrderType == null
                || ammTran.ProdOrdID == null
                || (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0)
                || string.IsNullOrWhiteSpace(setupMessageLevel)
                || setupMessageLevel == SetupMessage.AllowMsg
                || (setupMessageLevel == SetupMessage.WarningMsg
                    && (cache.Graph.IsImport || cache.Graph.IsContractBasedAPI)))
            {
                return false;
            }

            var prodOper = (AMProdOper)PXSelectorAttribute.Select<AMMTran.operationID>(cache, ammTran);
            var prodItem = (AMProdItem)PXSelectorAttribute.Select<AMMTran.prodOrdID>(cache, ammTran);

            return CheckMoveOnCompletedOperation(cache, ammTran, prodOper, prodItem, setupMessageLevel, out exception);
        }

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
        public static bool CheckMoveOnCompletedOperation(PXCache cache, AMMTran ammTran, AMProdOper prodOper, AMProdItem prodItem, string setupMessageLevel, out AMTransactionFailedCheckException exception)
        {
            exception = null;

            if (ammTran == null
                || ammTran.DocType == null
                || ammTran.OrderType == null
                || ammTran.ProdOrdID == null
                || (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0)
                || string.IsNullOrWhiteSpace(setupMessageLevel)
                || setupMessageLevel == SetupMessage.AllowMsg
                || (setupMessageLevel == SetupMessage.WarningMsg
                    && (cache.Graph.IsImport || cache.Graph.IsContractBasedAPI))
                || prodOper == null
                || prodItem == null)
            {
                return false;
            }

            var isWarning = setupMessageLevel == SetupMessage.WarningMsg ||
                            ammTran.Qty.GetValueOrDefault() < 0 ||
                            ammTran.QtyScrapped.GetValueOrDefault() < 0;


            if (prodItem.Completed == true)
            {
                exception = new AMTransactionFailedCheckException(
                Messages.GetLocal(Messages.ProductionComplete,
                Messages.GetLocal(Messages.Order),
                prodOper.OrderType.TrimIfNotNullEmpty(),
                prodOper.ProdOrdID.TrimIfNotNullEmpty(),
                string.Empty))
                {
                    IsWarning = isWarning
                };
                return true;
            }

            if (prodOper.StatusID == ProductionOrderStatus.Completed)
            {
                exception = new AMTransactionFailedCheckException(
                Messages.GetLocal(Messages.ProductionComplete,
                Messages.GetLocal(Messages.Operation),
                prodOper.OrderType.TrimIfNotNullEmpty(),
                prodOper.ProdOrdID.TrimIfNotNullEmpty(),
                prodOper.OperationCD))
                {
                    IsWarning = isWarning
                };
                return true;
            }

            return false;
        }

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
        public static bool CheckOverCompletedOrders(PXCache cache, AMMTran ammTran, string setupMessageLevel, bool includeScrapInCompletion, out AMTransactionFailedCheckException exception)
        {
            exception = null;

            if (ammTran == null)
            {
                return false;
            }

            var prodItem = (AMProdItem)PXSelectorAttribute.Select<AMMTran.prodOrdID>(cache, ammTran);

            return CheckOverCompletedOrders(cache, ammTran, prodItem, setupMessageLevel, includeScrapInCompletion, out exception);
        }

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
		public static bool CheckOverCompletedOrders(PXCache cache, AMMTran ammTran, AMProdItem prodItem, string setupMessageLevel, bool includeScrapInCompletion, out AMTransactionFailedCheckException exception)
        {
            exception = null;

            if (ammTran == null
                || ammTran.DocType == null
                || ammTran.OrderType == null
                || ammTran.ProdOrdID == null
                || (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0)
                || string.IsNullOrWhiteSpace(setupMessageLevel)
                || setupMessageLevel == SetupMessage.AllowMsg
                || (setupMessageLevel == SetupMessage.WarningMsg
                    && (cache.Graph.IsImport || cache.Graph.IsContractBasedAPI))
                || prodItem == null)
            {
                return false;
            }

			var tranQty = ammTran.IsScrap == true ? 0 : ammTran.Qty.GetValueOrDefault();
			var moveQty = tranQty + (includeScrapInCompletion ? ammTran.QtyScrapped.GetValueOrDefault() : 0m);

            if (prodItem.QtyRemaining.GetValueOrDefault() >= moveQty)
            {
                return false;
            }

            exception = new AMTransactionFailedCheckException(
                Messages.GetLocal(Messages.TransactionQtyOverCompleteRemaining,
                ammTran.UOM.TrimIfNotNullEmpty(),
                UomHelper.FormatQty(moveQty),
                UomHelper.FormatQty(prodItem.QtyRemaining.GetValueOrDefault()),
                ammTran.OrderType.TrimIfNotNullEmpty(),
                ammTran.ProdOrdID.TrimIfNotNullEmpty()))
            {
                IsWarning = setupMessageLevel != SetupMessage.ErrorMsg
            };
            return true;
        }

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
		public static bool CheckOverCompletedOrders(PXGraph graph, AMMTran ammTran, AMProdItem prodItem,
            MoveOperationQtyTotals operationTotals, string setupMessageLevel, bool includeScrap,
            out AMTransactionFailedCheckException exception)
        {
            exception = null;
            if (ammTran?.DocType == null || ammTran.OrderType == null || ammTran.ProdOrdID == null ||
                (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0) ||
                !ammTran.LastOper.GetValueOrDefault() || string.IsNullOrWhiteSpace(setupMessageLevel) ||
                setupMessageLevel == SetupMessage.AllowMsg || (setupMessageLevel == SetupMessage.WarningMsg
                && (graph.IsImport || graph.IsContractBasedAPI)) || operationTotals == null || operationTotals.OperationTotals.Count == 0)
            {
                return false;
            }

            if (ammTran.DocType != AMDocType.Move
                && ammTran.DocType != AMDocType.Labor
                && ammTran.DocType != AMDocType.Disassembly)
            {
                throw new PXException(Messages.GetLocal(Messages.IncorrectDocTypeForProcess, AMDocType.GetDocTypeDesc(ammTran.DocType)));
            }

            var sb = new StringBuilder();

            var operTotal = operationTotals.GetOperationTotal(new AMProdOper { OrderType = ammTran.OrderType, ProdOrdID = ammTran.ProdOrdID, OperationID = ammTran.OperationID });
            if (operTotal == null)
            {
                return false;
            }

			var moveQty = operTotal.TransactionTotalMoveBaseQty - (includeScrap ? 0m : operTotal.TransactionTotalScrapBaseQty);
            var qtyRemaining = prodItem.BaseQtyRemaining.GetValueOrDefault();
            if (moveQty > qtyRemaining)
            {
                if (UomHelper.TryConvertFromBaseQty<AMMTran.inventoryID>(graph.Caches<AMMTran>(), ammTran,
                    ammTran.UOM,
                    moveQty,
                    out var moveQtyTranUom) && moveQtyTranUom != null)
                {
                    moveQty = moveQtyTranUom.GetValueOrDefault();
                    qtyRemaining = prodItem.QtyRemaining.GetValueOrDefault();
                }

                sb.AppendLine(Messages.GetLocal(Messages.TransactionQtyOverCompleteRemaining,
                    ammTran.UOM.TrimIfNotNullEmpty(),
                    UomHelper.FormatQty(moveQty),
                    UomHelper.FormatQty(qtyRemaining),
                    ammTran.OrderType.TrimIfNotNullEmpty(),
                    ammTran.ProdOrdID.TrimIfNotNullEmpty()));
            }

            if (sb.Length == 0)
            {
                return false;
            }

            exception = new AMTransactionFailedCheckException(sb.ToString())
            {
                IsWarning = setupMessageLevel != SetupMessage.ErrorMsg
            };
            return true;

        }

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
		public static bool CheckOverCompletedOperation(PXCache cache, AMMTran ammTran, string setupMessageLevel, bool includeScrapInCompletion, out AMTransactionFailedCheckException exception)
		{
			exception = null;

			if (ammTran == null)
			{
				return false;
			}

			var amprodOper = (AMProdOper)PXSelectorAttribute.Select<AMMTran.operationID>(cache, ammTran);

			return CheckOverCompletedOperation(cache, ammTran, amprodOper, setupMessageLevel, includeScrapInCompletion, out exception);
		}

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
		public static bool CheckOverCompletedOperation(PXCache cache, AMMTran ammTran, AMProdOper prodOper, string setupMessageLevel, bool includeScrapInCompletion, out AMTransactionFailedCheckException exception)
		{
			exception = null;

			if (ammTran == null
				|| ammTran.DocType == null
				|| ammTran.OrderType == null
				|| ammTran.ProdOrdID == null
				|| (ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0)
				|| string.IsNullOrWhiteSpace(setupMessageLevel)
				|| setupMessageLevel == SetupMessage.AllowMsg
				|| prodOper == null)
			{
				return false;
			}

			var moveQty = ammTran.Qty.GetValueOrDefault() + (includeScrapInCompletion ? ammTran.QtyScrapped.GetValueOrDefault() : 0m);

			if (prodOper.QtyRemaining.GetValueOrDefault() >= moveQty)
			{
				return false;
			}

			exception = new AMTransactionFailedCheckException(
				Messages.GetLocal(setupMessageLevel == SetupMessage.WarningMsg ?
					Messages.TransactionQtyOverCompleteOperWarning : Messages.TransactionQtyOverCompleteOperError,
				prodOper.OperationCD.TrimIfNotNullEmpty(),
				ammTran.OrderType.TrimIfNotNullEmpty(),
				ammTran.ProdOrdID.TrimIfNotNullEmpty(),
				UomHelper.FormatQty(prodOper.QtyRemaining.GetValueOrDefault())))
			{
				IsWarning = setupMessageLevel == SetupMessage.WarningMsg
			};

			return true;
		}

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
		public static bool CheckOverCompletedOperation(PXGraph graph, AMMTran ammTran, AMProdOper prodOper, MoveOperationQtyTotals operationTotals,
			string setupMessageLevel, bool includeScrap, out AMTransactionFailedCheckException exception)
		{
			exception = null;
			if (ammTran?.DocType == null || ammTran.OrderType == null || ammTran.ProdOrdID == null || ammTran.OperationID == null ||
				(ammTran.Qty.GetValueOrDefault() == 0 && ammTran.QtyScrapped.GetValueOrDefault() == 0) ||
				string.IsNullOrWhiteSpace(setupMessageLevel) ||
				setupMessageLevel == SetupMessage.AllowMsg || (setupMessageLevel == SetupMessage.WarningMsg
				&& (graph.IsImport || graph.IsContractBasedAPI)) || operationTotals == null || operationTotals.OperationTotals.Count == 0 ||
				prodOper == null)
			{
				return false;
			}

			if (ammTran.DocType != AMDocType.Move
				&& ammTran.DocType != AMDocType.Labor
				&& ammTran.DocType != AMDocType.Disassembly)
			{
				throw new PXException(Messages.GetLocal(Messages.IncorrectDocTypeForProcess, AMDocType.GetDocTypeDesc(ammTran.DocType)));
			}

			var operTotal = operationTotals.GetOperationTotal(new AMProdOper { OrderType = ammTran.OrderType, ProdOrdID = ammTran.ProdOrdID, OperationID = ammTran.OperationID });
			if (operTotal == null)
			{
				return false;
			}

			var moveQty = operTotal.TransactionTotalMoveBaseQty - (includeScrap ? 0m : operTotal.TransactionTotalScrapBaseQty);
			var qtyRemaining = prodOper.BaseQtyRemaining.GetValueOrDefault();
			var sb = new StringBuilder();
			if (moveQty > qtyRemaining)
			{
				if (UomHelper.TryConvertFromBaseQty<AMMTran.inventoryID>(graph.Caches<AMMTran>(), ammTran,
					ammTran.UOM,
					moveQty,
					out var moveQtyTranUom) && moveQtyTranUom != null)
				{
					qtyRemaining = prodOper.QtyRemaining.GetValueOrDefault();
				}

				sb.AppendLine(Messages.GetLocal(Messages.TransactionQtyOverCompleteOperError,
					prodOper.OperationCD.TrimIfNotNullEmpty(),
					ammTran.OrderType.TrimIfNotNullEmpty(),
					ammTran.ProdOrdID.TrimIfNotNullEmpty(),
					UomHelper.FormatQty(qtyRemaining)));
			}

			if (sb.Length == 0)
			{
				return false;
			}

			exception = new AMTransactionFailedCheckException(sb.ToString())
			{
				IsWarning = setupMessageLevel != SetupMessage.ErrorMsg
			};

			return true;
		}

        public static bool CanSkipOrderTypeCheck<TField>(PXGraph graph, AMOrderType orderType)
            where TField : class, IBqlField
        {
            if (orderType == null || graph == null)
            {
                return false;
            }

            var checkValue = (string)graph.Caches<AMOrderType>()?.GetValue<TField>(orderType);

            if (string.IsNullOrWhiteSpace(checkValue))
            {
                return false;
            }

            return checkValue == SetupMessage.AllowMsg
                   || checkValue == SetupMessage.WarningMsg &&
                   (graph.IsImport || graph.IsContractBasedAPI);
        }

        /// <summary>
        /// Checks for Over Issue of Material for a given material entry.
        /// If over issue found related to check level. cache received raised exception handling.
        /// </summary>
		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
        public static bool TryCheckOverIssueMaterialSetPropertyException(PXCache sender, AMMTran ammTran, decimal? newQty, out PXSetPropertyException exception)
        {
            if (sender == null)
            {
                throw new ArgumentNullException(nameof(sender));
            }

            exception = null;
            if (ammTran?.DocType == null || ammTran.OrderType == null || ammTran.ProdOrdID == null || newQty.GetValueOrDefault() == 0 || ammTran.DocType != AMDocType.Material)
            {
                return false;
            }

            var amOrderType = (AMOrderType)PXSelect<AMOrderType,
                Where<AMOrderType.orderType, Equal<Required<AMOrderType.orderType>>>>
                .Select(sender.Graph, ammTran.OrderType);

            if (CanSkipOrderTypeCheck<AMOrderType.overIssueMaterial>(sender.Graph, amOrderType))
            {
                return false;
            }

            AMProdMatl amProdMatl = PXSelect<AMProdMatl,
                Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
                And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
                And<AMProdMatl.operationID, Equal<Required<AMProdMatl.operationID>>,
                And<AMProdMatl.lineID, Equal<Required<AMProdMatl.lineID>>
                >>>>>.Select(sender.Graph, ammTran.OrderType, ammTran.ProdOrdID, ammTran.OperationID, ammTran.MatlLineId);

            if (amProdMatl == null)
            {
                return false;
            }

            var qtyRemaining = amProdMatl.QtyRemaining.GetValueOrDefault();
            if (ammTran.UOM != null && !amProdMatl.UOM.EqualsWithTrim(ammTran.UOM))
            {
                //Convert production UOM qty remaining...
                if (UomHelper.TryConvertFromToQty<AMProdMatl.inventoryID>(sender.Graph.Caches<AMProdMatl>(), amProdMatl,
                    amProdMatl.UOM, ammTran.UOM, qtyRemaining, out var convertedQty))
                {
                    qtyRemaining = convertedQty.GetValueOrDefault();
                }
            }

            var unreleasedQty = amOrderType.IncludeUnreleasedOverIssueMaterial.GetValueOrDefault()
                ? GetUnreleasedMaterialQty(sender, amProdMatl, ammTran.UOM, ammTran)
                : 0m;

            qtyRemaining -= unreleasedQty;

            if (newQty.GetValueOrDefault() <= qtyRemaining)
            {
                return exception != null;
            }

            var currentInventoryId = sender.Graph.Caches<AMMTran>().GetStateExt<AMMTran.inventoryID>(ammTran);
            var currentOperationCd = sender.Graph.Caches<AMMTran>().GetStateExt<AMMTran.operationID>(ammTran);
            var msgParams = new List<object>
            {
                ammTran.UOM,
                UomHelper.FormatQty(newQty.GetValueOrDefault()),
                UomHelper.FormatQty(qtyRemaining.NotLessZero()),
                $"{ammTran.OrderType} {ammTran.ProdOrdID.TrimIfNotNullEmpty()}",
                currentOperationCd ?? ammTran.OperationID,
                currentInventoryId == null ? string.Empty : Convert.ToString(currentInventoryId).TrimIfNotNullEmpty(),
                amProdMatl.LineNbr
            };
            var containsUnreleasedQty = unreleasedQty != 0m;

            if (containsUnreleasedQty)
            {
                msgParams.Add(UomHelper.FormatQty(unreleasedQty));
            }

            var exceptionMsg =
                Messages.GetLocal(
                    containsUnreleasedQty
                        ? Messages.MaterialQuantityOverIssueWithUnreleasedQty
                        : Messages.MaterialQuantityOverIssue,
                    msgParams.ToArray());

            exception = new PXSetPropertyException(
                exceptionMsg,
                amOrderType.OverIssueMaterial == SetupMessage.WarningMsg ? PXErrorLevel.Warning : PXErrorLevel.Error);

            return true;
        }

        public static decimal GetUnreleasedMaterialQty(PXCache cache, AMProdMatl prodMatl, string tranUom, AMMTran excludingTran)
        {
            var baseQty = GetUnreleasedMaterialBaseQty(cache.Graph, prodMatl, excludingTran);

			if (baseQty != 0 && UomHelper.TryConvertFromBaseQty<AMMTran.inventoryID>(cache, excludingTran,
                tranUom,
                baseQty,
                out var tranQty))
            {
                return tranQty.GetValueOrDefault();
            }

            return baseQty;
        }

        public static decimal GetUnreleasedMaterialBaseQty(PXGraph graph, AMProdMatl prodMatl)
        {
            return GetUnreleasedMaterialBaseQty(graph, prodMatl, null);
        }

        /// <summary>
        /// Uses SQL Index: AMMTran_IX_GetUnreleasedMaterialBaseQty
        /// </summary>
        protected static decimal GetUnreleasedMaterialBaseQty(PXGraph graph, AMProdMatl prodMatl, AMMTran excludingTran)
        {
            //For some reason (in some random cases) the Projection doesn't work unless the graph contains a cache for AMMTran.
            Common.Cache.AddCache<AMMTran>(graph);

            PXSelectBase<UnreleasedMaterialTran> bqlCmd = new PXSelectGroupBy<UnreleasedMaterialTran,
                Where<UnreleasedMaterialTran.orderType, Equal<Required<UnreleasedMaterialTran.orderType>>,
                    And<UnreleasedMaterialTran.prodOrdID, Equal<Required<UnreleasedMaterialTran.prodOrdID>>,
                        And<UnreleasedMaterialTran.operationID, Equal<Required<UnreleasedMaterialTran.operationID>>,
                            And<UnreleasedMaterialTran.matlLineId, Equal<Required<UnreleasedMaterialTran.matlLineId>>>>>>,
                Aggregate<Sum<UnreleasedMaterialTran.baseQty, Sum<UnreleasedMaterialTran.qty, Sum<UnreleasedMaterialTran.tranAmt>>>>>(graph);

            var bqlParams = new List<object>
            {
                prodMatl?.OrderType,
                prodMatl?.ProdOrdID,
                prodMatl?.OperationID,
                prodMatl?.LineID
            };

            if (excludingTran?.LineNbr != null && excludingTran.DocType == AMDocType.Material)
            {
                bqlCmd.WhereAnd<Where<UnreleasedMaterialTran.batNbr, NotEqual<Required<UnreleasedMaterialTran.batNbr>>>>();
                bqlParams.Add(excludingTran.BatNbr);
            }

            return ((UnreleasedMaterialTran)bqlCmd.Select(bqlParams.ToArray()))?.BaseQty ?? 0m;
        }

		/// <summary>
        /// Validate the production order for unreleased transactions before change the status of it from release to plan
        /// </summary>
		public static bool ValidateTrans(PXGraph graph, AMProdItem prodItem)
		{
			var records = SelectFrom<AMBatch>.InnerJoin<AMMTran>
					.On<AMBatch.docType.IsEqual<AMMTran.docType>
						.And<AMBatch.batNbr.IsEqual<AMMTran.batNbr>>>
				.Where<AMMTran.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMMTran.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
				.View.Select(graph, prodItem.OrderType, prodItem.ProdOrdID).RowCast<AMBatch>().ToList();
			var docTypeAndBatNumbers = string.Join(",",records.Select(s=> $"{s.DocType} - {s.BatNbr}"));
			if(records.Count() > 0)
			{
				throw new PXException(Messages.CannotPlanUnreleasedTransactionsExist, prodItem.OrderType, prodItem.ProdOrdID, docTypeAndBatNumbers);
			}
			return true;
		}

        [PXHidden]
        [Serializable]
        [PXProjection(typeof(Select<
            AMMTran,
            Where<AMMTran.docType, Equal<AMDocType.material>,
                And<AMMTran.released, Equal<False>>>>))]
        public class UnreleasedMaterialTran : PXBqlTable, IBqlTable
        {
            #region DocType

            public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

            protected String _DocType;
            [PXDBString(1, IsFixed = true, BqlField = typeof(AMMTran.docType))]
            public virtual String DocType
            {
                get
                {
                    return this._DocType;
                }
                set
                {
                    this._DocType = value;
                }
            }
            #endregion
            #region BatNbr
            public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

            protected String _BatNbr;
            [PXDBString(15, IsUnicode = true, BqlField = typeof(AMMTran.batNbr))]
            public virtual String BatNbr
            {
                get
                {
                    return this._BatNbr;
                }
                set
                {
                    this._BatNbr = value;
                }
            }
            #endregion
            #region Qty
            public abstract class qty : PX.Data.BQL.BqlDecimal.Field<qty> { }

            protected Decimal? _Qty;
            [PXDBQuantity(BqlField = typeof(AMMTran.qty))]
            [PXUIField(DisplayName = "Quantity")]
            public virtual Decimal? Qty
            {
                get
                {
                    return this._Qty;
                }
                set
                {
                    this._Qty = value;
                }
            }
            #endregion
            #region BaseQty
            public abstract class baseQty : PX.Data.BQL.BqlDecimal.Field<baseQty> { }

            protected Decimal? _BaseQty;
            [PXDBQuantity(BqlField = typeof(AMMTran.baseQty))]
            [PXUIField(DisplayName = "Base Qty")]
            public virtual Decimal? BaseQty
            {
                get
                {
                    return this._BaseQty;
                }
                set
                {
                    this._BaseQty = value;
                }
            }
            #endregion
            #region TranAmt
            public abstract class tranAmt : PX.Data.BQL.BqlDecimal.Field<tranAmt> { }

            protected Decimal? _TranAmt;
            [PXDBBaseCury(BqlField = typeof(AMMTran.tranAmt))]
            [PXUIField(DisplayName = "Ext. Cost", Enabled = false)]
            public virtual Decimal? TranAmt

            {
                get
                {
                    return this._TranAmt;
                }
                set
                {
                    this._TranAmt = value;
                }
            }
            #endregion
            #region OrderType
            public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

            protected String _OrderType;
            [AMOrderTypeField(IsKey = true, BqlField = typeof(AMMTran.orderType))]
            [AMOrderTypeSelector]
            public virtual String OrderType
            {
                get
                {
                    return this._OrderType;
                }
                set
                {
                    this._OrderType = value;
                }
            }
            #endregion
            #region ProdOrdID
            public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

            protected String _ProdOrdID;
            [ProductionNbr(IsKey = true, BqlField = typeof(AMMTran.prodOrdID))]
            [ProductionOrderSelector(typeof(UnreleasedMaterialTran.orderType))]
            public virtual String ProdOrdID
            {
                get
                {
                    return this._ProdOrdID;
                }
                set
                {
                    this._ProdOrdID = value;
                }
            }
            #endregion
            #region OperationID
            public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

            protected int? _OperationID;
            [OperationIDField(IsKey = true, BqlField = typeof(AMMTran.operationID))]
            public virtual int? OperationID
            {
                get
                {
                    return this._OperationID;
                }
                set
                {
                    this._OperationID = value;
                }
            }
            #endregion
            #region MatlLineId
            public abstract class matlLineId : PX.Data.BQL.BqlInt.Field<matlLineId> { }

            protected Int32? _MatlLineId;
            [PXDBInt(IsKey = true, BqlField = typeof(AMMTran.matlLineId))]
            [PXUIField(DisplayName = "Material Line ID")]
            public virtual Int32? MatlLineId
            {
                get
                {
                    return this._MatlLineId;
                }
                set
                {
                    this._MatlLineId = value;
                }
            }
            #endregion
        }

		[PXProjection(typeof(Select4<AMMTran, Where<AMMTran.released, Equal<boolTrue>>,
					 Aggregate<
						   GroupBy<AMMTran.orderType,
						   GroupBy<AMMTran.prodOrdID,
						   GroupBy<AMMTran.operationID,
						   GroupBy<AMMTran.docType,
						   GroupBy<AMMTran.tranType,
						   GroupBy<AMMTran.subcontractSource,
						   GroupBy<AMMTran.isScrap,
						   GroupBy<AMMTran.isByproduct,
						   GroupBy<AMMTran.lastOper,
						   Sum<AMMTran.tranAmt,
						   Sum<AMMTran.laborTime,
						   Sum<AMMTran.baseQty,
						   Sum<AMMTran.lineNbr>
						   >>>>>>>>>>>>>>), Persistent = false)]
		[PXHidden]
		[Serializable]
		public partial class AMMTranCostTotals : PXBqlTable, IBqlTable, IProdCostTran
		{
			#region OrderType
			public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

			protected String _OrderType;
			[AMOrderTypeField(IsKey = true, BqlField = typeof(AMMTran.orderType))]
			public virtual String OrderType
			{
				get
				{
					return this._OrderType;
				}
				set
				{
					this._OrderType = value;
				}
			}
			#endregion
			#region ProdOrdID
			public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

			protected String _ProdOrdID;
			[ProductionNbr(IsKey = true, BqlField = typeof(AMMTran.prodOrdID))]
			public virtual String ProdOrdID
			{
				get
				{
					return this._ProdOrdID;
				}
				set
				{
					this._ProdOrdID = value;
				}
			}
			#endregion
			#region OperationID
			public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

			protected int? _OperationID;
			[OperationIDField(IsKey = true, BqlField = typeof(AMMTran.operationID))]
			public virtual int? OperationID
			{
				get
				{
					return this._OperationID;
				}
				set
				{
					this._OperationID = value;
				}
			}
			#endregion
			#region DocType

			public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

			protected String _DocType;
			[PXDBString(1, IsFixed = true, IsKey = true, BqlField = typeof(AMMTran.docType))]
			public virtual String DocType
			{
				get
				{
					return this._DocType;
				}
				set
				{
					this._DocType = value;
				}
			}
			#endregion
			#region TranType

			public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }

			protected String _TranType;
			[PXDBString(3, IsKey = true, IsFixed = true, BqlField = typeof(AMMTran.tranType))]
			public virtual String TranType
			{
				get
				{
					return this._TranType;
				}
				set
				{
					this._TranType = value;
				}
			}
			#endregion
			#region SubcontractSource
			public abstract class subcontractSource : PX.Data.BQL.BqlInt.Field<subcontractSource> { }

			protected int? _SubcontractSource;
			[PXInt(IsKey = true)]
			[PXDBCalced(typeof(IsNull<AMMTran.subcontractSource, AMSubcontractSource.none>), typeof(int))]
			public virtual int? SubcontractSource
			{
				get
				{
					return this._SubcontractSource;
				}
				set
				{
					this._SubcontractSource = value;
				}
			}
			#endregion
			#region IsScrap
			public abstract class isScrap : PX.Data.BQL.BqlBool.Field<isScrap> { }

			protected Boolean? _IsScrap;
			[PXDBBool(IsKey = true, BqlField = typeof(AMMTran.isScrap))]
			public virtual Boolean? IsScrap
			{
				get
				{
					return this._IsScrap;
				}
				set
				{
					this._IsScrap = value;
				}
			}
			#endregion
			#region IsByproduct
			public abstract class isByproduct : PX.Data.BQL.BqlBool.Field<isByproduct> { }

			protected Boolean? _IsByproduct;
			[PXDBBool(IsKey = true, BqlField = typeof(AMMTran.isByproduct))]
			public virtual Boolean? IsByproduct
			{
				get
				{
					return this._IsByproduct;
				}
				set
				{
					this._IsByproduct = value;
				}
			}
			#endregion
			#region LastOper
			public abstract class lastOper : PX.Data.BQL.BqlBool.Field<lastOper> { }

			protected Boolean? _LastOper;
			[PXDBBool(IsKey = true, BqlField = typeof(AMMTran.lastOper))]
			public virtual Boolean? LastOper
			{
				get
				{
					return this._LastOper;
				}
				set
				{
					this._LastOper = value;
				}
			}
			#endregion
			#region TranAmt
			public abstract class tranAmt : PX.Data.BQL.BqlDecimal.Field<tranAmt> { }

			protected Decimal? _TranAmt;
			[PXDBBaseCury(BqlField = typeof(AMMTran.tranAmt))]
			public virtual Decimal? TranAmt

			{
				get
				{
					return this._TranAmt;
				}
				set
				{
					this._TranAmt = value;
				}
			}
			#endregion
			#region LaborTime
			public abstract class laborTime : PX.Data.BQL.BqlInt.Field<laborTime> { }

			protected Int32? _LaborTime;
			[PXDBInt(BqlField = typeof(AMMTran.laborTime))]
			public virtual Int32? LaborTime
			{
				get
				{
					return this._LaborTime;
				}
				set
				{
					this._LaborTime = value;
				}
			}
			#endregion
			#region BaseQty
			public abstract class baseQty : PX.Data.BQL.BqlDecimal.Field<baseQty> { }

			protected Decimal? _BaseQty;
			[PXDecimal()]
			[PXDBCalced(typeof(Mult<Data.Abs<AMMTran.baseQty>, AMMTran.invtMult>), typeof(Decimal))]
			public virtual Decimal? BaseQty
			{
				get
				{
					return this._BaseQty;
				}
				set
				{
					this._BaseQty = value;
				}
			}
			#endregion
			#region LineNbr
			public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

			protected Int32? _LineNbr;
			[PXInt()]
			[PXDBCalced(typeof(Switch<Case<Where<AMMTran.lineNbr, Equal<int0>>, int0>, int1>), typeof(Int32))]
			public virtual Int32? LineNbr
			{
				get
				{
					return this._LineNbr;
				}
				set
				{
					this._LineNbr = value;
				}
			}
			#endregion

			int? IProdCostTran.WIPAcctID { get; set; }
			int? IProdCostTran.GLLineNbr { get; set; }
			int? IProdCostTran.AcctID { get; set; }
			int? IProdCostTran.WIPSubID { get; set; }
			int? IProdCostTran.SubID { get; set; }
			int? IProdCostTran.ProjectID { get; set; }
			int? IProdCostTran.TaskID { get; set; }
			int? IProdCostTran.CostCodeID { get; set; }
			string IProdCostTran.TranDesc { get; set; }
			DateTime? IProdCostTran.TranDate { get; set; }
			int? IProdCostTran.BranchID { get; set; }
			bool? IProdCostTran.IsGLEntry { get; set; }
			bool? IProdCostTran.IsWIPDebit { get; set; }
			string IProdCostTran.BatNbr { get; set; }
		}

		[Obsolete("Use AMTransactionValidationExtension. This method will be removed in 2026R1")]
        public static bool IsInventoryOnProductionOrder(PXGraph graph, int? inventoryId, string orderType, string prodOrdId)
        {
            if (graph == null || inventoryId.GetValueOrDefault() == 0 || string.IsNullOrWhiteSpace(orderType) ||
                string.IsNullOrWhiteSpace(prodOrdId))
            {
                return false;
            }

            return (AMProdMatl)PXSelect<AMProdMatl,
                Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
                    And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>,
                        And<AMProdMatl.inventoryID, Equal<Required<AMProdMatl.inventoryID>>>>>>
                .SelectWindowed(graph, 0, 1, orderType, prodOrdId, inventoryId) != null;
        }

        public static bool TryCheckNegativeMoveQty(PXCache cache, AMMTran ammTran, decimal moveQty, List<AMMTran> allRows, out Exception exception)
        {
            exception = null;
            if (ammTran == null || moveQty >= 0 || ammTran.IsScrap.GetValueOrDefault())
            {
                return false;
            }

            var oper = (AMProdOper) PXSelectorAttribute.Select<AMMTran.operationID>(cache, ammTran)
                // For some reason during the release process it cannot find the correct row using the above line.
                ?? (AMProdOper) PXSelect<AMProdOper,
                Where<AMProdOper.orderType, Equal<Required<AMProdOper.orderType>>,
                    And<AMProdOper.prodOrdID, Equal<Required<AMProdOper.prodOrdID>>,
                        And<AMProdOper.operationID, Equal<Required<AMProdOper.operationID>>>>
                >>.Select(cache.Graph, ammTran.OrderType, ammTran.ProdOrdID, ammTran.OperationID);

            if (oper == null)
            {
                exception = new PXException(
                    Messages.GetLocal(Messages.UnableToVerifyQtyforNegMove),
                    ammTran.OrderType,
                    ammTran.ProdOrdID);
                return true;
            }

            var totalNegQty = GetTotalTranNegativeMoveQty(cache, ammTran, moveQty, allRows);
            var absTotalNegQty = Math.Abs(totalNegQty);
            if (absTotalNegQty > oper.QtyComplete.GetValueOrDefault())
            {
                exception = new PXSetPropertyException(
                    Messages.GetLocal(Messages.NegQtyGreaterThanOperQtyComplete),
                    UomHelper.FormatQty(totalNegQty),
                    UomHelper.FormatQty(oper.QtyComplete.GetValueOrDefault()),
                    ammTran.UOM.TrimIfNotNullEmpty(),
                    ammTran.OrderType,
                    ammTran.ProdOrdID,
                    oper.OperationCD);
                return true;
            }

            if (ammTran.LastOper.GetValueOrDefault())
            {
                return false;
            }

            var item = (AMProdItem)PXSelectorAttribute.Select<AMMTran.prodOrdID>(cache, ammTran);

            if (item != null && (oper.AutoReportQty.GetValueOrDefault() || oper.ControlPoint.GetValueOrDefault())
				&& absTotalNegQty > oper.QtyComplete.GetValueOrDefault() - item.QtyComplete.GetValueOrDefault())
            {
                exception = new PXSetPropertyException(
                    Messages.GetLocal(Messages.NegQtyGreaterThanTotQtyComplete),
                    UomHelper.FormatQty(totalNegQty),
                    UomHelper.FormatQty(oper.QtyComplete.GetValueOrDefault()),
                    UomHelper.FormatQty(item.QtyComplete.GetValueOrDefault()),
                    item.UOM.TrimIfNotNullEmpty(),
                    ammTran.OrderType,
                    ammTran.ProdOrdID,
                    oper.OperationCD);
                return true;
            }

            return false;
        }

        protected static decimal GetTotalTranNegativeMoveQty(PXCache cache, AMMTran ammTran, decimal moveQty, List<AMMTran> allRows)
        {
            var qty = moveQty;
            if (allRows == null)
            {
                return qty;
            }
            foreach (var row in allRows)
            {
                if (!cache.ObjectsEqual<AMMTran.orderType>(ammTran, row) ||
                    !cache.ObjectsEqual<AMMTran.prodOrdID>(ammTran, row) ||
                    !cache.ObjectsEqual<AMMTran.operationID>(ammTran, row) ||
                    row.LineNbr == ammTran.LineNbr ||
                    row.Qty.GetValueOrDefault() >= 0)
                {
                    continue;
                }

                qty += row.Qty.GetValueOrDefault();
            }
            return qty;
        }

        public static Dictionary<string, decimal> GetUnreleasedWipByOperation(PXGraph graph, AMBatch amBatch)
        {
            if (amBatch == null)
            {
                throw new PXArgumentException(nameof(amBatch));
            }

            return GetUnreleasedWipByOperation(graph, amBatch.DocType, amBatch.BatNbr);
        }

        internal static Dictionary<string, decimal> GetUnreleasedWipByOperation(PXGraph graph, string docType, string batNbr)
        {
            if (string.IsNullOrWhiteSpace(docType))
            {
                throw new PXArgumentException(nameof(docType));
            }

            var dic = new Dictionary<string, decimal>();
            foreach (AMMTranUnreleasedWipByOperation result in PXSelect<
                    AMMTranUnreleasedWipByOperation,
                    Where<AMMTranUnreleasedWipByOperation.origDocType, Equal<Required<AMMTranUnreleasedWipByOperation.origDocType>>,
                                    And<AMMTranUnreleasedWipByOperation.origBatNbr, Equal<Required<AMMTranUnreleasedWipByOperation.origBatNbr>>>>>
                .Select(graph, docType, batNbr))
            {
#if DEBUG
                AMDebug.TraceWriteMethodName($"[AMMTranUnreleasedWipByOperation] {result.DebuggerDisplay}");
#endif
                dic[MakeOrderDicKey(result)] = result.TranAmt.GetValueOrDefault();
            }

            return dic;
        }

        internal static string MakeOrderDicKey(AMMTranUnreleasedWipByOperation ammTran)
        {
            return string.Join("~", ammTran.OrderType.TrimIfNotNullEmpty(), ammTran.ProdOrdID.TrimIfNotNullEmpty(), ammTran.OperationID);
        }

        public static bool ProductionOrderHasUnreleasedTransactions(PXGraph graph, AMProdItem prodItem, out string msg)
        {
			var result = CheckProductionOrderHasUnreleasedTransactions(graph, new List<AMProdItem> { prodItem });
			return result.TryGetValue(GetKeysString(prodItem), out msg);
        }

		public static Dictionary<string, string> CheckProductionOrderHasUnreleasedTransactions(PXGraph graph, List<AMProdItem> prodItems, int batchSize)
		{
			var ret = new Dictionary<string, string>();
			if (prodItems == null || prodItems.Count == 0) { return ret; }

			if (batchSize <= 0)
			{
				batchSize = prodItems.Count;
			}

			foreach (var prodItemsChunk in prodItems.ChunkBy(batchSize))
			{
				ret.AddRange(CheckProductionOrderHasUnreleasedTransactions(graph, prodItemsChunk));
			}

			return ret;
		}

		public static Dictionary<string, string> CheckProductionOrderHasUnreleasedTransactions(PXGraph graph, List<AMProdItem> prodItems)
		{
			var ret = new Dictionary<string, string>();
			if (prodItems == null || prodItems.Count == 0) { return ret; }

			var tranCmd = new PXSelect<AMMTranUnreleasedProductionOrder>(graph);
			var vendorShipLineCmd = new PXSelect<AMVendorShipLineUnreleasedProductionOrder>(graph);
			var clockItemCmd = new PXSelect<AMClockItemUnreleasedProductionOrder>(graph);
			var clockTranCmd = new PXSelect<AMClockTranUnreleasedProductionOrder>(graph);

			var prodOrderParams = new List<object>();
			foreach (var prodItem in prodItems)
			{
				tranCmd.WhereOr<Where<AMMTranUnreleasedProductionOrder.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMMTranUnreleasedProductionOrder.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>>();

				vendorShipLineCmd.WhereOr<Where<AMVendorShipLineUnreleasedProductionOrder.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMVendorShipLineUnreleasedProductionOrder.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>>();

				clockItemCmd.WhereOr<Where<AMClockItemUnreleasedProductionOrder.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMClockItemUnreleasedProductionOrder.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>>();

				clockTranCmd.WhereOr<Where<AMClockTranUnreleasedProductionOrder.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMClockTranUnreleasedProductionOrder.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>>();

				prodOrderParams.Add(prodItem.OrderType);
				prodOrderParams.Add(prodItem.ProdOrdID);
			}

			foreach (AMMTranUnreleasedProductionOrder tran in tranCmd.Select(prodOrderParams.ToArray()))
			{
				var prodKey = GetKeysString(tran);
				if (ret.TryGetValue(prodKey, out var currentMsg))
				{
					ret[prodKey] = $"{currentMsg}, {AMDocType.GetDocTypeDesc(tran.DocType)} {tran.BatNbr}";
					continue;
				}

				var ammTranMsg = Messages.GetLocal(Messages.ProductionOrderUnreleasedTransactions, tran.OrderType, tran.ProdOrdID);
				ret[prodKey] = $"{ammTranMsg} {AMDocType.GetDocTypeDesc(tran.DocType)} {tran.BatNbr}";
			}

			var vendShipLineOrderHash = new HashSet<string>();
			foreach (AMVendorShipLineUnreleasedProductionOrder tran in vendorShipLineCmd.Select(prodOrderParams.ToArray()))
			{
				var prodKey = GetKeysString(tran);
				var isFirst = vendShipLineOrderHash.Add(prodKey);
				var firstMsg = isFirst ? $"{Messages.GetLocal(Messages.ProductionOrderUnreleasedVendorShipments, tran.OrderType, tran.ProdOrdID)} {tran.ShipmentNbr}" : string.Empty;

				if (ret.TryGetValue(prodKey, out var currentMsg))
				{
					if (isFirst)
					{
						ret[prodKey] = $"{currentMsg}; {firstMsg}";
						continue;
					}

					ret[prodKey] = $"{currentMsg}, {tran.ShipmentNbr}";
					continue;
				}

				ret[prodKey] = firstMsg;
			}

			var clockOrderHash = new HashSet<string>();
			var clockOrderEmpHash = new HashSet<string>();
			foreach (AMClockItemUnreleasedProductionOrder tran in clockItemCmd.Select(prodOrderParams.ToArray()))
			{
				var prodKey = GetKeysString(tran);
				var isFirst = clockOrderHash.Add(prodKey);
				var firstMsg = isFirst ? $"{Messages.GetLocal(Messages.ProductionOrderUnreleasedClockEntries, tran.OrderType, tran.ProdOrdID)} {tran.AcctCD}" : string.Empty;
				clockOrderEmpHash.Add($"{prodKey};{tran.AcctCD}");
				if (ret.TryGetValue(prodKey, out var currentMsg))
				{
					if (isFirst)
					{
						ret[prodKey] = $"{currentMsg}; {firstMsg}";
						continue;
					}

					ret[prodKey] = $"{currentMsg}, {tran.AcctCD}";
					continue;
				}

				ret[prodKey] = firstMsg;
			}

			foreach (AMClockTranUnreleasedProductionOrder tran in clockTranCmd.Select(prodOrderParams.ToArray()))
			{
				var prodKey = GetKeysString(tran);
				if (!clockOrderEmpHash.Add($"{prodKey};{tran.AcctCD}")) { continue; }

				var isFirst = clockOrderHash.Add(prodKey);
				var firstMsg = isFirst ? $"{Messages.GetLocal(Messages.ProductionOrderUnreleasedClockEntries, tran.OrderType, tran.ProdOrdID)} {tran.AcctCD}" : string.Empty;

				if (ret.TryGetValue(prodKey, out var currentMsg))
				{
					if (isFirst)
					{
						ret[prodKey] = $"{currentMsg}; {firstMsg}";
						continue;
					}

					ret[prodKey] = $"{currentMsg}, {tran.AcctCD}";
					continue;
				}

				ret[prodKey] = firstMsg;
			}

			return ret;
		}

		public static string GetKeysString(IProdOrder prodItem) => GetKeysString(prodItem?.OrderType, prodItem?.ProdOrdID);
		public static string GetKeysString(string orderType, string prodOrdID) => string.Join(";", orderType, prodOrdID);

        /// <summary>
        /// Returns PeriodID from the given date.
        /// </summary>
        public static string PeriodFromDate(PXGraph graph, DateTime? date)
        {
			var orgID = PXAccess.GetParentOrganizationID(graph.Accessinfo.BranchID);
			var finPeriodRepo = graph.GetService<IFinPeriodRepository>();
            var finPeriod = finPeriodRepo.GetFinPeriodByDate(date,
                orgID ?? GL.FinPeriods.TableDefinition.FinPeriod.organizationID.MasterValue);
            return finPeriod?.FinPeriodID;
        }

        /// <summary>
        /// Remove all <see cref="AMDocType.ProdCost"/> records from cache from the given <see cref="PXGraph"/>
        /// </summary>
        internal static void RemoveProdCostFromCache(PXGraph graph)
        {
            RemoveProdCostFromCache<AMMTranSplit>(graph);
            RemoveProdCostFromCache<AMMTran>(graph);
            RemoveProdCostFromCache<AMBatch>(graph);
        }

        internal static void RemoveProdCostFromCache<Dac>(PXGraph graph) where Dac : class, IBqlTable, IAMBatch, new()
        {
            foreach (var row in graph.Caches[typeof(Dac)].Cached.RowCast<Dac>().Where(r => r.DocType == AMDocType.ProdCost))
            {
                graph.Caches[typeof(Dac)].Remove(row);
            }
        }

		internal static void CheckForUnreleasedBatches(Events.RowPersisting<AMBatch> e)
		{
			if (e != null && e.Cancel == false && e.Operation == PXDBOperation.Update && e.Row.Released == false)
			{
				AMBatch oldRow = (AMBatch)e.Cache.GetOriginal(e.Row);
				if (oldRow != null && oldRow.Released.GetValueOrDefault())
				{
					throw new PXException(Messages.CannotUnreleasedAReleasedDocument, AMDocType.GetDocTypeDesc(e.Row.DocType), e.Row.BatNbr);
				}
			}
		}
    }
}
