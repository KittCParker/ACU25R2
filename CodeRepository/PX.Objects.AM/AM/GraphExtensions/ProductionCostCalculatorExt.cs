#nullable enable
using PX.Data;
using PX.Objects.IN;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.Projections;
using System.Collections.Generic;
using System.Linq;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using System;
using PX.Objects.CS;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Replacement and overridable cost logic previously found in <see cref="ProductionCostCalculator"/>.
	/// </summary>
	public class ProductionCostCalculatorExt : PXGraphExtension<AMReleaseProcess2>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		public virtual bool IncludeScrap() => Base.ProductionSetup != null && Base.ProductionSetup.Current.InclScrap.GetValueOrDefault();

		protected virtual decimal GetPendingBackflushAmountByOper(IProdOper prodOper)
		{
			if (!Base.BackflushMaterialGraph.IsValueCreated) return 0;

			var cache = Base.BackflushMaterialGraph.Value.transactions.Cache;
			return cache.Cached.RowCast<AMMTran>()
				.Where(r => !cache.GetStatus(r).IsDeleted()
					&& r.OrderType == prodOper.OrderType
					&& r.ProdOrdID == prodOper.ProdOrdID
					&& r.OperationID == prodOper.OperationID)
				.Sum(s => s.TranAmt.GetValueOrDefault());
		}

		protected virtual decimal GetTranAmount(List<AMTranCost> tranCosts, IProdOper prodOper)
			=> tranCosts.Where(
					r => r.OrderType == prodOper.OrderType
					&& r.ProdOrdID == prodOper.ProdOrdID
					&& r.OperationID == prodOper.OperationID
					&& r.TranType != AMTranType.OperWIPComplete)
				.Sum(s => s.TranAmt.GetValueOrDefault());

		public delegate ProductionOperationCostResults CalculateOperationReturnCostDelegate(AMMTran tran, AMProdItem prodItem, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperationQtyTotals);

		/// Overrides <seealso cref="AMReleaseProcess2.CalculateOperationReturnCost(AMMTran, AMProdItem, InventoryItem, MoveOperationQtyTotals)"/>
		/// <summary>
		/// Does not call base method. Replaces <see cref="ProductionCostCalculator.CalculateReturnUnitCost(AMMTran, AMProdItem, MoveOperationQtyTotals, decimal?)"/>.
		/// </summary>
		[PXOverride]
		public ProductionOperationCostResults CalculateOperationReturnCost(AMMTran tran, AMProdItem prodItem, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperationQtyTotals,
			CalculateOperationReturnCostDelegate base_CalculateOperationReturnCost) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			// Not calling base method

			var operCostResults = new ProductionOperationCostResults(prodItem);
			if (inventoryItem.ValMethod == INValMethod.Standard)
			{
				operCostResults.UnitAmount = GetStandardUnitCost(tran, inventoryItem).GetValueOrDefault();
				operCostResults.TotalAmount = operCostResults.UnitAmount * tran.BaseQty.GetValueOrDefault();
				return operCostResults;
			}

			var operWipCompleteResults = PXSelect<
				AMMTran,
				Where<AMMTran.released, Equal<True>,
					And<AMMTran.tranType, Equal<AMTranType.operWIPComplete>,
					And<AMMTran.orderType, Equal<Required<AMMTran.orderType>>,
					And<AMMTran.prodOrdID, Equal<Required<AMMTran.prodOrdID>>>>>>,
				OrderBy<
					Desc<AMMTran.tranDate,
					Desc<AMMTran.batNbr,
					Desc<AMMTran.lineNbr>>>>>
				.Select(Base, prodItem.OrderType, prodItem.ProdOrdID)
				.ToFirstTableList();

			var releasedTransactions = PXSelect<
				AMMTran,
				Where<AMMTran.orderType, Equal<Required<AMMTran.orderType>>,
					And<AMMTran.prodOrdID, Equal<Required<AMMTran.prodOrdID>>,
					And<AMMTran.released, Equal<True>,
					And2<
						Where<AMMTran.docType, Equal<AMDocType.move>,
							Or<AMMTran.docType, Equal<AMDocType.labor>>>,
						And<AMMTran.qty, NotEqual<decimal0>>>>>>,
				OrderBy<
					Desc<AMMTran.tranDate,
					Desc<AMMTran.batNbr,
					Desc<AMMTran.lineNbr>>>>>
				.Select(Base, prodItem.OrderType, prodItem.ProdOrdID)
				.ToFirstTableList();

			var previouslyReturnedBaseQty = Base.TranRecs.Cache.Updated.RowCast<AMMTran>()
				.Where(r => r.Selected == true && r.BaseQty.GetValueOrDefault() < 0 && r.IsSameOrderOperation(tran))
				.Sum(s => s.BaseQty.GetValueOrDefault());
			return CalculateOperationReturnCost(operCostResults, tran, inventoryItem, previouslyReturnedBaseQty, releasedTransactions, operWipCompleteResults, moveOperationQtyTotals.OperationsList);
		}

		public virtual ProductionOperationCostResults CalculateOperationReturnCost(ProductionOperationCostResults operCostResults,
			AMMTran tran, InventoryItem inventoryItem, decimal? previouslyReturnedBaseQty,
			List<AMMTran> releasedTransactions, List<AMMTran> operWipCompleteResults, List<AMProdOper> operations)
			=> new ProductionCostCalculator(Base).CalculateReturnUnitCost(operCostResults, tran, inventoryItem, previouslyReturnedBaseQty, releasedTransactions, operWipCompleteResults, operations);

		public delegate ProductionOperationCostResults CalculateOperationCostsDelegate(AMMTran tran, AMProdItem prodItem, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperationQtyTotals, List<AMTranCost> tranCosts);

		/// Overrides <seealso cref="AMReleaseProcess2.CalculateOperationCosts(AMMTran, AMProdItem, InventoryItem, MoveOperationQtyTotals, List{AMTranCost})"/>
		/// <summary>
		/// Does not call base method. Replaces <see cref="ProductionCostCalculator.CalculateCompletedUnitCostByOperation(AMMTran, AMProdItem, MoveOperationQtyTotals)"/>.
		/// </summary>
		[PXOverride]
		public ProductionOperationCostResults CalculateOperationCosts(AMMTran tran, AMProdItem prodItem, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperationQtyTotals, List<AMTranCost> tranCosts,
			CalculateOperationCostsDelegate base_CalculateOperationCosts)
		{
			// Not calling base method

			if (inventoryItem.ValMethod == INValMethod.Standard)
			{
				var prodOperCostResults = GetEstimatedUnitCostByOperation(tran, inventoryItem, prodItem, moveOperationQtyTotals);
				prodOperCostResults.UnitAmount = GetStandardUnitCost(tran, inventoryItem).GetValueOrDefault();
				return prodOperCostResults;
			}
			
			if (prodItem.CostMethod == CostMethod.Actual)
			{
				return GetActualUnitCostByOperations(tran, prodItem, inventoryItem, moveOperationQtyTotals, tranCosts);
			}
			
			return GetEstimatedUnitCostByOperation(tran, inventoryItem, prodItem, moveOperationQtyTotals);
		}

		/// <summary>
		/// Get the standard cost of the production item
		/// </summary>
		protected decimal? GetStandardUnitCost(AMMTran ammTran, InventoryItem inventoryItem)
		{
			if (inventoryItem == null || ammTran == null
				|| inventoryItem.InventoryID == null || ammTran.InventoryID == null
				|| ammTran.InventoryID != inventoryItem.InventoryID)
			{
				return 0;
			}

			if (inventoryItem.ValMethod != INValMethod.Standard)
			{
				throw new PXException(Messages.ItemIsNotStandardCost);
			}

			INItemSite inItemSite = PXSelect
			<INItemSite, Where<INItemSite.inventoryID, Equal<Required<INItemSite.inventoryID>>
					, And<INItemSite.siteID, Equal<Required<INItemSite.siteID>>>>
			>.Select(Base, ammTran.InventoryID, ammTran.SiteID);

			decimal baseUnitCost;
			if (inItemSite != null && inItemSite.StdCost.GetValueOrDefault() != 0)
				baseUnitCost = inItemSite.StdCost.GetValueOrDefault();
			else
			{
				var itemCury = InventoryItemCurySettings.PK.Find(Base, inventoryItem.InventoryID, Base.Accessinfo.BaseCuryID);
				baseUnitCost = itemCury != null ? itemCury.StdCost.GetValueOrDefault() : 0m;
			}

			return UomHelper.PriceCostRound(ConvertUnitCost(ammTran, inventoryItem.BaseUnit, baseUnitCost));
		}

		protected virtual decimal ConvertUnitCost(AMMTran ammTran, string baseUom, decimal? baseUnitCost)
		{
			if (baseUnitCost.GetValueOrDefault() != 0 &&
				UomHelper.TryConvertFromToCost<AMMTran.inventoryID>(Base.TranRecs.Cache, ammTran, baseUom, ammTran.UOM, baseUnitCost.GetValueOrDefault(), out var tranUnitCost) && tranUnitCost != null)
			{
				return tranUnitCost.GetValueOrDefault();
			}
			return baseUnitCost.GetValueOrDefault();
		}

		protected virtual ProductionOperationCostResults GetActualUnitCostByOperations(AMMTran ammTran, AMProdItem amProdItem, InventoryItem inventoryItem, MoveOperationQtyTotals moveOperationQtyTotals, List<AMTranCost> tranCosts)
		{
			var operResults = new ProductionOperationCostResults(amProdItem);

			// For actual cost its all based on the current moving qty for the last operation (for all operations) + total of all transaction lines
			var transactionBaseQty = 0m;
			if (ammTran.LastOper.GetValueOrDefault())
			{
				var lastOper = moveOperationQtyTotals.GetLastOperation(amProdItem);
				transactionBaseQty = lastOper?.TransactionTotalMoveBaseQty ?? ammTran.BaseQty.GetValueOrDefault() + ammTran.BaseQtyScrapped.GetValueOrDefault();
				//The qty used for unit cost calculation should be the total quantity - qty scrapped, unless it is write-off at the last operation
				if (IncludeScrap() && ammTran.ScrapAction == ScrapAction.NoAction)
				{
					transactionBaseQty -= ammTran.BaseQtyScrapped.GetValueOrDefault();
				}
			}

			foreach (var operationTotal in moveOperationQtyTotals.OperationTotalsOrderedList)
			{
				var oper = operationTotal.ProdOper;
				var bfAmount = GetPendingBackflushAmountByOper(oper);
				var prodCosts = GetTranAmount(tranCosts, oper);
				var costResults = GetActualCostByOperation(ammTran,
					inventoryItem,
					oper,
					transactionBaseQty,
					bfAmount + prodCosts
					);

				operResults.AddOperationCost(operationTotal.ProdOper,
					costResults?.UnitCost ?? 0m,
					costResults?.TotalCost ?? 0m);
			}
			return operResults;
		}

		/// <summary>
		/// Calculate the actual unit cost for the production item and transaction.
		/// </summary>
		protected virtual PlannedCosts GetActualCostByOperation(AMMTran ammTran, InventoryItem inventoryItem, AMProdOper amProdOper, decimal transactionBaseQty, decimal additionalWip)
		{
			if (ammTran == null || string.IsNullOrWhiteSpace(ammTran.ProdOrdID) || ammTran.InventoryID == null)
			{
				return new PlannedCosts(0, 0);
			}

			var wipBalance = amProdOper.WIPBalance.GetValueOrDefault() + additionalWip;

			var unitCostByBase = transactionBaseQty == 0 ? 0 : (wipBalance / transactionBaseQty);
			var unitCost = ConvertUnitCost(ammTran, inventoryItem.BaseUnit, unitCostByBase);
#if DEBUG
			AMDebug.TraceWriteMethodName($"Operation Actual Cost (WIP Bal) {amProdOper.WIPBalance.GetValueOrDefault(-1)} (Additional Wip) {additionalWip}; Tran Base Qty {transactionBaseQty}; Unit Cost {unitCost}; ProdOrdID {ammTran.OrderType}-{ammTran.ProdOrdID}[{amProdOper.OperationCD}]; BatNbr {ammTran.BatNbr.TrimIfNotNullEmpty()}; Line Nbr {ammTran.LineNbr}; Tran/Base UOM {ammTran.UOM.TrimIfNotNullEmpty()}/{inventoryItem.BaseUnit.TrimIfNotNullEmpty()}");
#endif
			// Unit cost ok to be negative. Ex: byproduct operation (negative material)
			return new PlannedCosts(unitCost, wipBalance);
		}

		/// <summary>
		/// Calculate the estimated actual unit cost for the production item 
		/// based on actual and remaining units.
		/// </summary>
		protected virtual ProductionOperationCostResults GetEstimatedUnitCostByOperation(AMMTran ammTran, InventoryItem inventoryItem, AMProdItem amProdItem, MoveOperationQtyTotals moveOperationQtyTotals)
		{
			return GetEstimatedUnitCostByOperation(ammTran, inventoryItem, amProdItem, moveOperationQtyTotals, new List<AMProdOper>());
		}

		/// <summary>
		/// Calculate the estimated actual unit cost for the production item 
		/// based on actual and remaining units.
		/// </summary>
		public virtual ProductionOperationCostResults GetEstimatedUnitCostByOperation(AMMTran ammTran, InventoryItem inventoryItem, AMProdItem amProdItem, MoveOperationQtyTotals moveOperationQtyTotals, List<AMProdOper> excludedOperations)
		{
			if (ammTran == null) throw new PXArgumentException(nameof(ammTran));
			if (amProdItem == null) throw new PXArgumentException(nameof(amProdItem));
			if (inventoryItem == null) throw new PXArgumentException(nameof(inventoryItem));
			if (moveOperationQtyTotals == null) throw new PXArgumentException(nameof(moveOperationQtyTotals));

			var lastOperTotal = ammTran.LastOper.GetValueOrDefault()
				? moveOperationQtyTotals.GetOperationTotal(ammTran)
				: null;
			var orderQtyCompl = amProdItem.BaseQtyComplete.GetValueOrDefault();
			if (IncludeScrap())
			{
				orderQtyCompl += amProdItem.BaseQtyScrapped.GetValueOrDefault();
			}

			var orderQtyTot = amProdItem.BaseQtytoProd.GetValueOrDefault();
			var overCompleteQty = (orderQtyCompl + (lastOperTotal?.TransactionTotalMoveBaseQty ?? 0m) - orderQtyTot).NotLessZero();
			var orderQtyRem = (orderQtyTot + overCompleteQty - orderQtyCompl).NotLessZero();

			var unitCostQty = orderQtyRem.NotLessZero();
			//if scrap is included in completions, we want to subtract out the qty scrapped so that the good units absorb the scrap cost
			if (IncludeScrap() && ammTran.ScrapAction == ScrapAction.NoAction)
			{
				// Only for no action scrap transaction where scrap cost is not moved out of wip
				unitCostQty -= lastOperTotal?.TransactionTotalScrapBaseQty ?? 0m;
			}

#if DEBUG
			AMDebug.TraceWriteMethodName($"Order total Qty {orderQtyTot}; Order Qty Complete {orderQtyCompl}; Over Complete Qty {overCompleteQty}; Order Qty Remaining {orderQtyRem}; UnitCostQty {unitCostQty}; Last Oper Tran Total Qty {lastOperTotal?.TransactionTotalMoveBaseQty}");
#endif
			var operResults = new ProductionOperationCostResults(amProdItem);
			var totExpectedCost = 0m;

			var allMaterials = PXSelect<AMProdMatl,
				Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
					And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>>>>
				.Select(Base, amProdItem.OrderType, amProdItem.ProdOrdID).ToFirstTableList();

			var allTools = Base.CanQueryTools
				? SelectFrom<AMProdTool>
					.Where<AMProdTool.orderType.IsEqual<@P.AsString.Fixed.ASCII>
						.And<AMProdTool.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(Base, amProdItem.OrderType, amProdItem.ProdOrdID).ToFirstTableList()
				: new List<AMProdTool>();

			int[] excludedOperationIDs = excludedOperations?.Select(s => s.OperationID.GetValueOrDefault()).ToArray() ?? new int[] {};
			string[] uniqueWorkcenters = moveOperationQtyTotals.OperationsList.Where(r => !excludedOperationIDs.Contains(r.OperationID.GetValueOrDefault())).Select(o => o.WcID).Distinct().ToArray() ?? new string[] { };
			var allWCMachines = Base.CanQueryMachines
				? SelectFrom<AMWorkCenterMachine>
					.Where<AMWorkCenterMachine.curyIDMachine.IsEqual<AccessInfo.baseCuryID.FromCurrent>
					.And<AMWorkCenterMachine.curyIDWorkcenter.IsEqual<AccessInfo.baseCuryID.FromCurrent>>
					.And<AMWorkCenterMachine.wcID.IsIn<@AMP.AsUnicodeString>>>
					.View.Select(Base, new[] { uniqueWorkcenters }).ToFirstTableList()
				: new List<AMWorkCenterMachine>();

			var allOverheads = Base.CanQueryOverheads
				? SelectFrom<AMProdOverhead>
					.Where<AMProdOverhead.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>
					.And<AMProdOverhead.orderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMProdOverhead.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>>
					.View.Select(Base, amProdItem.OrderType, amProdItem.ProdOrdID).ToFirstTableList()
				: new List<AMProdOverhead>();

			foreach (var operationTotal in moveOperationQtyTotals.OperationTotalsOrderedList)
			{
				if (excludedOperationIDs.Contains(operationTotal.ProdOper.OperationID.GetValueOrDefault()))
				{
					continue;
				}

				var operCostResult = GetEstimatedUnitCostByOperation(Base, inventoryItem, amProdItem, operationTotal.ProdOper, unitCostQty,
					ammTran.UOM,
					moveOperationQtyTotals.GetAdditionalOperationWipCost(operationTotal.ProdOper), ammTran.BaseQtyScrapped.GetValueOrDefault(),
					allMaterials.Where(r => r.OperationID == operationTotal.ProdOper.OperationID).ToList(),
					allTools.Where(r => r.OperationID == operationTotal.ProdOper.OperationID).ToList(),
					allWCMachines.Where(r => r.WcID == operationTotal.ProdOper.WcID).ToList(),
					allOverheads.Where(r => r.OperationID == operationTotal.ProdOper.OperationID).ToList());
				operResults.AddOperationCost(operCostResult, true);
#if DEBUG
				AMDebug.TraceWriteMethodName(
					$"Total Expected {totExpectedCost}; Minus ScrapAmpount {operCostResult.ProdOper.ScrapAmount.GetValueOrDefault()}");
#endif
				totExpectedCost += operCostResult.TotalExpectedCost.GetValueOrDefault() - operCostResult.ProdOper.ScrapAmount.GetValueOrDefault();
			} 

			var totalWipComplete = amProdItem.WIPComp.GetValueOrDefault();
			var unitCost = totExpectedCost - totalWipComplete;
			if (unitCostQty != 0)
			{
				unitCost /= unitCostQty;
			}
			unitCost = ConvertUnitCost(ammTran, inventoryItem.BaseUnit, unitCost);
			operResults.UnitAmount = unitCost;
#if DEBUG
			AMDebug.TraceWriteMethodName(
				$"Total Expected {totExpectedCost}; Total WIP Complete {totalWipComplete}; Unit Cost Qty {unitCostQty}; Unit Cost {unitCost}");
#endif
			return operResults;
		}

		protected virtual ProductionOperationCostResults.OperationCostResult GetEstimatedUnitCostByOperation(PXGraph graph,
			InventoryItem inventoryItem, AMProdItem amProdItem, AMProdOper amProdOper, decimal unitCostQty, string tranUom,
			decimal additionalWip, decimal scrapQty, List<AMProdMatl> prodMatls, List<AMProdTool> prodTools, List<AMWorkCenterMachine> wcMachines, List<AMProdOverhead> prodOverheads)
		{
			var operExpectedCost = 0m;
			if (amProdOper == null || !amProdOper.ProdOrdID.EqualsWithTrim(amProdItem.ProdOrdID))
			{
				throw new PXArgumentException(nameof(amProdOper));
			}


			var estTotalQty = Math.Max(amProdOper.BaseTotalQty.GetValueOrDefault(), amProdOper.BaseQtyComplete.GetValueOrDefault() + amProdOper.BaseQtyScrapped.GetValueOrDefault());

			var laborHours = GetPlannedLaborHoursTotal(amProdOper, estTotalQty);
			var laborCosts = GetPlannedLaborCost(amProdOper, estTotalQty, amProdOper.BaseQtyRemaining.GetValueOrDefault(), laborHours);
			var machineHours = GetPlannedMachineHoursTotal(amProdOper, estTotalQty);
			var machineCosts = GetPlannedMachineCost(amProdOper, estTotalQty, machineHours, wcMachines);
			var materialCosts = GetPlannedMaterialCost(amProdOper, estTotalQty, prodMatls);
			var toolCosts = GetPlannedToolCost(amProdOper, estTotalQty, prodTools);
			var fixedOverheadCosts = GetPlannedFixedOverheadCost(amProdOper, estTotalQty, prodOverheads.Where(r => r.OvhdType == OverheadType.FixedType).ToList());
			var variableOverheadCosts = GetPlannedVariableOverheadCost(amProdOper, amProdOper.BaseQtyRemaining,
				estTotalQty, estTotalQty + scrapQty,
				laborCosts.UnitCost.GetValueOrDefault(), ((materialCosts?.RegularMaterial?.UnitCost).GetValueOrDefault() + (materialCosts?.Subcontract?.UnitCost).GetValueOrDefault()),
				laborHours.GetValueOrDefault(), machineHours.GetValueOrDefault(), prodOverheads.Where(r => r.OvhdType != OverheadType.FixedType).ToList());

			operExpectedCost =
				laborCosts.TotalCost.GetValueOrDefault() +
				machineCosts.TotalCost.GetValueOrDefault() +
				(materialCosts?.RegularMaterial?.TotalCost).GetValueOrDefault() +
				(materialCosts?.Subcontract?.TotalCost).GetValueOrDefault() +
				fixedOverheadCosts.TotalCost.GetValueOrDefault() +
				variableOverheadCosts.TotalCost.GetValueOrDefault() +
				amProdOper.WIPAdjustment.GetValueOrDefault() +
				toolCosts.TotalCost.GetValueOrDefault() ;

			var remainingOperCost = operExpectedCost - amProdOper.WIPComp.GetValueOrDefault() + additionalWip -	amProdOper.ScrapAmount.GetValueOrDefault();
			var operUnitcost = 0m;
			if (unitCostQty != 0 && UomHelper.TryConvertFromToCost<AMProdItem.inventoryID>(graph.Caches[typeof(AMProdItem)], amProdItem, tranUom, inventoryItem.BaseUnit, remainingOperCost / unitCostQty, out var tranUnitCost))
			{
				operUnitcost = tranUnitCost.GetValueOrDefault();
			}

#if DEBUG
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}]({amProdOper.OperationID}) Oper Qty Complete:  {amProdOper.BaseQtyComplete.GetValueOrDefault()} ; Oper BaseTotalQty: {estTotalQty}; UnitCostQty: {unitCostQty}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Oper WIP Complete:  {amProdOper.WIPComp.GetValueOrDefault()} ; Oper Unit Cost: {operUnitcost} ; Oper Remaining Cost: {remainingOperCost}");
			if (additionalWip != 0)
			{
				AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Oper Additional WIP:  {additionalWip}");
			}
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Expected Labor Cost: {laborCosts.TotalCost.GetValueOrDefault(-1)}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Expected Machine Cost: {machineCosts.TotalCost.GetValueOrDefault(-1)}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Expected Material Cost: {(materialCosts?.RegularMaterial?.TotalCost).GetValueOrDefault(-1)}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Expected Subcontract Cost: {(materialCosts?.Subcontract?.TotalCost).GetValueOrDefault(-1)}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Expected Fix Ovhd Cost: {fixedOverheadCosts.TotalCost.GetValueOrDefault(-1)}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Expected Var Ovhd Cost: {variableOverheadCosts.TotalCost.GetValueOrDefault(-1)}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] Expected Tool Cost: {toolCosts.TotalCost.GetValueOrDefault(-1)}");
			AMDebug.TraceWriteMethodName($"[{amProdOper.OperationCD}] TOTAL Expected Oper Cost: {operExpectedCost}");
#endif
			return new ProductionOperationCostResults.OperationCostResult(amProdOper, operUnitcost, remainingOperCost, operExpectedCost);
		}

		#region Individual Costs (Tool, Overhead, etc.)

		protected virtual decimal? GetPlannedLaborHoursTotal(AMProdOper amProdOper, decimal? productionQty)
			=> ProductionCostCalculator.GetPlannedLaborTimeTotal(amProdOper, productionQty).ToHours(9);

		protected virtual PlannedCosts GetPlannedLaborCost(AMProdOper amProdOper, decimal? productionQty, decimal? remainingProductionQty, decimal? totalHours)
			=> ProductionCostCalculator.GetPlannedLaborCost(Base, amProdOper, productionQty, remainingProductionQty, totalHours, amProdOper?.ActualLaborTime, amProdOper?.ActualLabor);

		protected virtual decimal? GetPlannedMachineHoursTotal(AMProdOper amProdOper, decimal? productionQty)
			=> (ProductionCostCalculator.GetPlannedMachineRate(amProdOper) * productionQty.GetValueOrDefault()).ToHours(9);

		protected virtual PlannedCosts GetPlannedMachineCost(AMProdOper amProdOper, decimal? productionQty, decimal? machineHours, List<AMWorkCenterMachine> wcMachines)
			=> ProductionCostCalculator.GetPlannedMachineCost(wcMachines, productionQty, machineHours);

		protected virtual MaterialPlannedCosts GetPlannedMaterialCost(AMProdOper amProdOper, decimal? productionQty, List<AMProdMatl> prodMatls)
			=> ProductionCostCalculator.GetPlannedMaterialCost(Base, amProdOper, productionQty, prodMatls);

		protected virtual PlannedCosts GetPlannedToolCost(AMProdOper amProdOper, decimal? productionQty, List<AMProdTool> prodTools)
			=> ProductionCostCalculator.GetPlannedToolCost(Base, amProdOper, productionQty, prodTools);

		protected virtual PlannedCosts GetPlannedFixedOverheadCost(AMProdOper amProdOper, decimal? productionQty, List<AMProdOverhead> prodOverheads)
			=> ProductionCostCalculator.GetPlannedFixedOverheadCost(productionQty, prodOverheads);

		protected virtual PlannedCosts GetPlannedVariableOverheadCost(AMProdOper amProdOper, decimal? remainingProductionQty, decimal? totalProductionQty, decimal? totalProductionQtyWithScrap,
			decimal? operLaborUnitCost, decimal? operMaterialUnitCost, decimal? operLaborHours, decimal? operMachHours,	List<AMProdOverhead> prodOverheads)
			=> ProductionCostCalculator.GetPlannedVariableOverheadCost(amProdOper,remainingProductionQty, totalProductionQty, totalProductionQtyWithScrap,
				operLaborUnitCost, operMaterialUnitCost, operLaborHours, operMachHours,	prodOverheads);

		#endregion
	}
}
