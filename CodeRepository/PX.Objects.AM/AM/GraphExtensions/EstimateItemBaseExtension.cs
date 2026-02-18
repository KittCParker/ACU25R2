#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.Common;
using PX.Objects.CS;
using System;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// <see cref="AMEstimateItem"/> shared logic related to Manufacturing Estimates.
	/// </summary>
	public abstract class EstimateItemBaseExtension<TGraph, TPrimary> :
		PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TPrimary : class, IBqlTable, new()
	{
		#region CacheAttached

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.markupPctOverride, Equal<True>>, AMEstimateItem.markupPct,
			Case<Where<AMEstimateItem.extCost, Equal<decimal0>>, decimal0,
			Case<Where<AMEstimateItem.extCost, NotEqual<decimal0>, And<AMEstimateItem.extPrice, NotEqual<decimal0>>>, Mult<Div<Sub<AMEstimateItem.extPrice,
			AMEstimateItem.extCost>, AMEstimateItem.extCost>, decimal100>>>>, AMEstimateItem.markupPct>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.markupPct> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.fixedLaborOverride, Equal<True>>, AMEstimateItem.fixedLaborCost>,
			AMEstimateItem.fixedLaborCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.fixedLaborCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.variableLaborOverride, Equal<True>>, AMEstimateItem.variableLaborCost,
			Case<Where<AMEstimateItem.variableLaborOverride, Equal<False>>, AMEstimateItem.variableLaborCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.variableLaborCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.machineOverride, Equal<True>>, AMEstimateItem.machineCost,
	Case<Where<AMEstimateItem.machineOverride, Equal<False>>, AMEstimateItem.machineCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.machineCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.materialOverride, Equal<True>>, AMEstimateItem.materialCost,
			Case<Where<AMEstimateItem.materialOverride, Equal<False>>, AMEstimateItem.materialCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.materialCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.toolOverride, Equal<True>>, AMEstimateItem.toolCost,
			Case<Where<AMEstimateItem.toolOverride, Equal<False>>, AMEstimateItem.toolCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.toolCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.fixedOverheadOverride, Equal<True>>, AMEstimateItem.fixedOverheadCost,
			Case<Where<AMEstimateItem.fixedOverheadOverride, Equal<False>>, AMEstimateItem.fixedOverheadCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.fixedOverheadCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.variableOverheadOverride, Equal<True>>, AMEstimateItem.variableOverheadCost,
			Case<Where<AMEstimateItem.variableOverheadOverride, Equal<False>>, AMEstimateItem.variableOverheadCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.variableOverheadCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.subcontractOverride, Equal<True>>, AMEstimateItem.subcontractCost,
			Case<Where<AMEstimateItem.subcontractOverride, Equal<False>>, AMEstimateItem.subcontractCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.subcontractCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Add<AMEstimateItem.fixedLaborCost, Add<AMEstimateItem.variableLaborCost, Add<AMEstimateItem.machineCost,
			Add<AMEstimateItem.materialCost, Add<AMEstimateItem.subcontractCost, Add<AMEstimateItem.toolCost, Add<AMEstimateItem.fixedOverheadCost,
			AMEstimateItem.variableOverheadCost>>>>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.extCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.orderQty, Equal<decimal0>>, decimal0,
			Case<Where<AMEstimateItem.orderQty, NotEqual<decimal0>>, Div<AMEstimateItem.extCost, AMEstimateItem.orderQty>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.unitCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.priceOverride, Equal<True>>, AMEstimateItem.extPrice>,
			Case<Where<AMEstimateItem.priceOverride, Equal<False>>, Add<Mult<Add<AMEstimateItem.fixedLaborCost, AMEstimateItem.variableLaborCost>,
			Add<decimal1, Div<AMEstimateItem.laborMarkupPct, decimal100>>>, Add<Mult<AMEstimateItem.machineCost, Add<decimal1,
			Div<AMEstimateItem.machineMarkupPct, decimal100>>>,
			Add<Mult<AMEstimateItem.materialCost, Add<decimal1, Div<AMEstimateItem.materialMarkupPct, decimal100>>>,
			Add<Mult<AMEstimateItem.toolCost, Add<decimal1, Div<AMEstimateItem.toolMarkupPct, decimal100>>>,
			Add<Mult<AMEstimateItem.subcontractCost, Add<decimal1, Div<AMEstimateItem.subcontractMarkupPct, decimal100>>>,
			Mult<Add<AMEstimateItem.fixedOverheadCost, AMEstimateItem.variableOverheadCost>,
			Add<decimal1, Div<AMEstimateItem.overheadMarkupPct, decimal100>>>>>>>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.extPrice> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateItem.orderQty, Equal<decimal0>>, decimal0,
			Case<Where<AMEstimateItem.priceOverride, Equal<True>>, AMEstimateItem.unitPrice>>,
			Div<AMEstimateItem.extPrice, AMEstimateItem.orderQty>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.unitPrice> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.fixedLaborOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.variableLaborOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.machineOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.materialOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.toolOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.fixedOverheadOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.variableOverheadOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.subcontractOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.markupPctOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.leadTimeOverride> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Override")]
		protected virtual void _(Events.CacheAttached<AMEstimateItem.priceOverride> e) { }


		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.runUnitTime, NotEqual<int0>>, Mult<Common.BQLConstants.decimal60,
	Div<AMEstimateOper.runUnits, AMEstimateOper.runUnitTime>>>, decimal0>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.runUnitsPerHour> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.runUnitsPerHour, NotEqual<decimal0>>,
			Div<AMEstimateOper.baseOrderQty, AMEstimateOper.runUnitsPerHour>>, decimal0>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.runTimeHours> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.machineUnitTime, NotEqual<int0>>, Mult<Common.BQLConstants.decimal60,
			Div<AMEstimateOper.machineUnits, AMEstimateOper.machineUnitTime>>>, decimal0>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.machineUnitsPerHour> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[TriggerEstimateOvhdFormula]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.machineUnitsPerHour, NotEqual<decimal0>>,
			Div<AMEstimateOper.baseOrderQty, AMEstimateOper.machineUnitsPerHour>>, decimal0>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.machineTimeHours> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Selector<AMEstimateOper.workCenterID, AMWC.defaultQueueTime>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.queueTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Selector<AMEstimateOper.workCenterID, AMWC.defaultFinishTime>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.finishTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Mult<AMEstimateOper.workCenterStdCost,
			Div<Mult<decimal1 /*Make sure Div is in minutes*/, AMEstimateOper.setupTime>, Common.BQLConstants.decimal60>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.fixedLaborCalcCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[TriggerEstimateOvhdFormula]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.fixedLaborOverride, Equal<True>>, AMEstimateOper.fixedLaborCost>,
			AMEstimateOper.fixedLaborCalcCost>), typeof(SumCalc<AMEstimateItem.fixedLaborCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.fixedLaborCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Mult<AMEstimateOper.runTimeHours, AMEstimateOper.workCenterStdCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.variableLaborCalcCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[TriggerEstimateOvhdFormula]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.variableLaborOverride, Equal<True>>, AMEstimateOper.variableLaborCost>,
			AMEstimateOper.variableLaborCalcCost>), typeof(SumCalc<AMEstimateItem.variableLaborCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.variableLaborCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Mult<AMEstimateOper.machineStdCost, AMEstimateOper.machineTimeHours>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.machineCalcCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.machineOverride, Equal<True>>, AMEstimateOper.machineCost>,
			AMEstimateOper.machineCalcCost>), typeof(SumCalc<AMEstimateItem.machineCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.machineCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[TriggerEstimateOvhdFormula]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.materialOverride, Equal<True>>, AMEstimateOper.materialCost>,
			AMEstimateOper.materialCalcCost>), typeof(SumCalc<AMEstimateItem.materialCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.materialCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Mult<AMEstimateOper.baseOrderQty, AMEstimateOper.toolUnitCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.toolCalcCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.toolOverride, Equal<True>>, AMEstimateOper.toolCost>,
			AMEstimateOper.toolCalcCost>), typeof(SumCalc<AMEstimateItem.toolCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.toolCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.fixedOverheadOverride, Equal<True>>, AMEstimateOper.fixedOverheadCost>,
			AMEstimateOper.fixedOverheadCalcCost>), typeof(SumCalc<AMEstimateItem.fixedOverheadCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.fixedOverheadCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.variableOverheadOverride, Equal<True>>,
				AMEstimateOper.variableOverheadCost>, AMEstimateOper.variableOverheadCalcCost>),
			typeof(SumCalc<AMEstimateItem.variableOverheadCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.variableOverheadCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[TriggerEstimateOvhdFormula]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateOper.subcontractOverride, Equal<True>>, AMEstimateOper.subcontractCost>,
			AMEstimateOper.subcontractCalcCost>), typeof(SumCalc<AMEstimateItem.subcontractCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.subcontractCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(null, typeof(SumCalc<AMEstimateItem.referenceMaterialCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.referenceMaterialCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Add<AMEstimateOper.fixedLaborCost, Add<AMEstimateOper.variableLaborCost, Add<AMEstimateOper.machineCost,
			Add<AMEstimateOper.materialCost, Add<AMEstimateOper.toolCost, Add<AMEstimateOper.fixedOverheadCost,
			Add<AMEstimateOper.variableOverheadCost, AMEstimateOper.subcontractCost>>>>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.extCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Parent<AMEstimateOper.baseOrderQty>))]
		protected virtual void _(Events.CacheAttached<AMEstimateMatl.baseOrderQty> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimateMatl.qtyRoundUp, Equal<True>>,
				MathCeiling<Switch<Case<Where<AMEstimateMatl.batchSize, Equal<decimal0>>, AMEstimateMatl.qtyReqWithScrap>,
					Mult<AMEstimateMatl.qtyReqWithScrap, Div<AMEstimateMatl.baseOrderQty, AMEstimateMatl.batchSize>>>>>,
			Case<Where<AMEstimateMatl.qtyRoundUp, NotEqual<True>>,
				Switch<Case<Where<AMEstimateMatl.batchSize, Equal<decimal0>>, AMEstimateMatl.qtyReqWithScrap>,
					Mult<AMEstimateMatl.qtyReqWithScrap, Div<AMEstimateMatl.baseOrderQty, AMEstimateMatl.batchSize>>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateMatl.totalQtyRequired> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Mult<AMEstimateMatl.unitCost, AMEstimateMatl.totalQtyRequired>))]
		[PXUnboundFormula(typeof(Switch<Case<Where<AMEstimateMatl.materialType, Equal<AMMaterialType.subcontract>, And<AMEstimateMatl.subcontractSource, NotEqual<AMSubcontractSource.vendorSupplied>>>,
			Mult<AMEstimateMatl.unitCost, AMEstimateMatl.totalQtyRequired>>, decimal0>), typeof(SumCalc<AMEstimateOper.subcontractCalcCost>))]
		[PXUnboundFormula(typeof(Switch<Case<Where<AMEstimateMatl.materialType, Equal<AMMaterialType.subcontract>, And<AMEstimateMatl.subcontractSource, Equal<AMSubcontractSource.vendorSupplied>>>,
			Mult<AMEstimateMatl.unitCost, AMEstimateMatl.totalQtyRequired>>, decimal0>), typeof(SumCalc<AMEstimateOper.referenceMaterialCost>))]
		[PXUnboundFormula(typeof(Switch<Case<Where<AMEstimateMatl.materialType, NotEqual<AMMaterialType.subcontract>>,
			Mult<AMEstimateMatl.unitCost, AMEstimateMatl.totalQtyRequired>>, decimal0>), typeof(SumCalc<AMEstimateOper.materialCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateMatl.materialOperCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Mult<AMEstimateMatl.qtyReq, Add<decimal1, AMEstimateMatl.scrapFactor>>))]
		protected virtual void _(Events.CacheAttached<AMEstimateMatl.qtyReqWithScrap> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(IsNull<Switch<Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.fixedType>>, Mult<AMEstimateOvhd.overheadCostRate,
			AMEstimateOvhd.oFactor>>, Case<Where<AMEstimateOvhd.ovhdType, NotEqual<OverheadType.fixedType>>, decimal0>>, decimal0>),
			typeof(SumCalc<AMEstimateOper.fixedOverheadCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOvhd.fixedOvhdOperCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(IsNull<Switch<Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.fixedType>>, decimal0,
			Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.varLaborHrs>>, Mult<AMEstimateOvhd.overheadCostRate,
				Mult<AMEstimateOvhd.oFactor, Add<Div<Mult<decimal1, Parent<AMEstimateOper.setupTime>>,
					Common.BQLConstants.decimal60>, Parent<AMEstimateOper.runTimeHours>>>>>>,
			Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.varLaborCost>>, Mult<AMEstimateOvhd.overheadCostRate,
				Mult<AMEstimateOvhd.oFactor, Add<Parent<AMEstimateOper.variableLaborCost>, Parent<AMEstimateOper.fixedLaborCost>>>>,
			Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.varMatlCost>>, Mult<AMEstimateOvhd.overheadCostRate,
				Mult<AMEstimateOvhd.oFactor, Parent<AMEstimateOper.materialCost>>>,
			Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.varMachHrs>>, Mult<AMEstimateOvhd.overheadCostRate,
				Mult<AMEstimateOvhd.oFactor, Parent<AMEstimateOper.machineTimeHours>>>,
			Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.varQtyComp>>, Mult<AMEstimateOvhd.overheadCostRate,
				Mult<AMEstimateOvhd.oFactor, Parent<AMEstimateOper.baseOrderQty>>>,
			Case<Where<AMEstimateOvhd.ovhdType, Equal<OverheadType.varQtyTot>>, Mult<AMEstimateOvhd.overheadCostRate,
				Mult<AMEstimateOvhd.oFactor, Parent<AMEstimateOper.baseOrderQty>>>>>>>>>, decimal0>),
			typeof(SumCalc<AMEstimateOper.variableOverheadCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimateOvhd.variableOvhdOperCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Mult<AMEstimateTool.unitCost, AMEstimateTool.qtyReq>),
			(typeof(SumCalc<AMEstimateOper.toolUnitCost>)))]
		protected virtual void _(Events.CacheAttached<AMEstimateTool.toolOperCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[UpdateChildOnFieldUpdated(typeof(AMEstimateMatl), typeof(AMEstimateMatl.baseOrderQty))]
		protected virtual void _(Events.CacheAttached<AMEstimateOper.baseOrderQty> e) { }
		#endregion

		public virtual void _(Events.RowSelected<AMEstimateItem> e, PXRowSelected baseMethod)
		{
			if (e.Row == null || e.Row.IsPrimary == false || !EstimateStatus.IsEditable(e.Row.EstimateStatus))
			{
				baseMethod?.Invoke(e.Cache, e.Args);
				return;
			}

			PXUIFieldAttribute.SetEnabled<AMEstimateItem.curyID>(e.Cache, e.Row, e.Row.QuoteSource == EstimateSource.Estimate);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.itemClassID>(e.Cache, e.Row, e.Row.IsNonInventory.GetValueOrDefault());

			var hasPriceBreak = e.Row.HasPriceBreak.GetValueOrDefault();
			var markupPctOverride = e.Row.MarkupPctOverride.GetValueOrDefault();
			var priceOverride = e.Row.PriceOverride.GetValueOrDefault();

			PXUIFieldAttribute.SetEnabled<AMEstimateItem.orderQty>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.uOM>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.laborMarkupPct>(e.Cache, e.Row, !hasPriceBreak && !markupPctOverride && !priceOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.machineMarkupPct>(e.Cache, e.Row, !hasPriceBreak && !markupPctOverride && !priceOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.materialMarkupPct>(e.Cache, e.Row, !hasPriceBreak && !markupPctOverride && !priceOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.toolMarkupPct>(e.Cache, e.Row, !hasPriceBreak && !markupPctOverride && !priceOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.overheadMarkupPct>(e.Cache, e.Row, !hasPriceBreak && !markupPctOverride && !priceOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.subcontractMarkupPct>(e.Cache, e.Row, !hasPriceBreak && !markupPctOverride && !priceOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.markupPct>(e.Cache, e.Row, !hasPriceBreak && markupPctOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.curyUnitPrice>(e.Cache, e.Row, !hasPriceBreak && priceOverride);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.priceOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.leadTime>(e.Cache, e.Row, !hasPriceBreak && e.Row.LeadTimeOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.leadTimeOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.fixedLaborCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.FixedLaborOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.fixedLaborOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.variableLaborCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.VariableLaborOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.variableLaborOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.machineCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.MachineOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.machineOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.materialCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.MaterialOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.materialOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.toolCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.ToolOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.toolOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.fixedOverheadCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.FixedOverheadOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.fixedOverheadOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.variableOverheadCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.VariableOverheadOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.variableOverheadOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.subcontractCost>(e.Cache, e.Row, !hasPriceBreak && e.Row.SubcontractOverride.GetValueOrDefault());
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.subcontractOverride>(e.Cache, e.Row, !hasPriceBreak);
			PXUIFieldAttribute.SetEnabled<AMEstimateItem.markupPctOverride>(e.Cache, e.Row, !hasPriceBreak);

			baseMethod?.Invoke(e.Cache, e.Args);
		}

		protected virtual void _(Events.FieldUpdating<AMEstimateItem, AMEstimateItem.curyUnitPrice> e)
		{
			if (e.Row.RoundUpUnitPrice == true && !e.Row.PriceOverride.GetValueOrDefault())
			{
				var oldPrice = (decimal?)e.OldValue;
				if (oldPrice != null)
				{
					if (e.NewValue != null)
					{
						var roundedOldPrice = Math.Round((decimal)e.NewValue, MidpointRounding.AwayFromZero);
						if (oldPrice.Value != roundedOldPrice)
						{
							var newPrice = (decimal?)e.NewValue;
							if (newPrice != null)
							{
								e.NewValue = Math.Round(newPrice.Value, MidpointRounding.AwayFromZero);
							}
						}
						else
						{
							e.NewValue = oldPrice.Value;
							e.Cancel = true;
						}
					}
				}
			}
		}

		protected virtual void _(Events.FieldUpdating<AMEstimateItem, AMEstimateItem.curyExtPrice> e)
		{
			if (e.Row.RoundUpUnitPrice == true && !e.Row.PriceOverride.GetValueOrDefault())
			{
				e.NewValue = Math.Round((decimal)e.NewValue, MidpointRounding.AwayFromZero);
			}
		}

		protected virtual void _(Events.FieldVerifying<AMEstimateItem, AMEstimateItem.markupPct> e)
		{
			if (e.NewValue == null) return;
			e.NewValue = ((decimal)e.NewValue).NotLessZero();
		}

		protected virtual void _(Events.RowUpdated<AMEstimateItem> e)
		{
			if (e.Row == null)
			{
				return;
			}

			var markupPctOverride = e.Row.MarkupPctOverride == true;
			var isMarkupManuallyChanged = markupPctOverride && !e.Cache.ObjectsEqual<AMEstimateItem.markupPct>(e.OldRow, e.Row);
			if (isMarkupManuallyChanged || markupPctOverride && e.OldRow?.MarkupPctOverride != true)
			{
				SyncItemOverallMarkupPctToSubCategories(e.Cache, e.Row);
			}

			var isPriceManuallyChanged = e.Row.PriceOverride == true && !e.Cache.ObjectsEqual<AMEstimateItem.unitPrice>(e.OldRow, e.Row);
			var qtyChanged = !e.Cache.ObjectsEqual<AMEstimateItem.orderQty>(e.OldRow, e.Row);
			if (!isMarkupManuallyChanged && !isPriceManuallyChanged && !qtyChanged)
			{
				return;
			}

			SetExtPrice(e.Row);
		}

		public static void SetExtPrice(PXGraph graph, AMEstimateItem? row)
		{
			if (row == null)
			{
				return;
			}

			var cache = graph.Caches[typeof(AMEstimateItem)];
			var isOverride = row.PriceOverride == true || row.MarkupPctOverride == true;
			var extPrice = row.UnitPrice.GetValueOrDefault() * row.OrderQty.GetValueOrDefault();
			if (extPrice == row.ExtPrice.GetValueOrDefault())
			{
				return;
			}

			if (!isOverride)
			{
				cache.SetValueExt<AMEstimateItem.extPrice>(row, extPrice);
				return;
			}

			// To avoid formula on price fields from recalculating numbers and causing minor rounding issue
			using (new DisableFormulaCalculationScope(cache, typeof(AMEstimateItem.extPrice), typeof(AMEstimateItem.unitPrice)))
			{
				cache.SetValueExt<AMEstimateItem.extPrice>(row, extPrice);
			}
		}

		protected virtual void SetExtPrice(AMEstimateItem row)
		{
			SetExtPrice(Base, row);
		}

		protected virtual void SyncItemOverallMarkupPctToSubCategories(PXCache cache, AMEstimateItem item)
		{
			cache.SetValue<AMEstimateItem.laborMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimateItem.machineMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimateItem.materialMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimateItem.toolMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimateItem.overheadMarkupPct>(item, item.MarkupPct);
			// last to trigger formula calculations
			cache.SetValueExt<AMEstimateItem.subcontractMarkupPct>(item, item.MarkupPct);
		}
	}
}
