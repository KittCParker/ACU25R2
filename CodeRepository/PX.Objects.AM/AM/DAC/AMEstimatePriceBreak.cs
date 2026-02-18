#nullable enable
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM
{
	/// <summary>
	/// Estimate price break data entered on the Estimate Maintenance (AM303000) form (corresponding to the <see cref="EstimateMaint"/> graph)
	/// </summary>
	[PXCacheName(PX.Objects.AM.Messages.EstimatePriceBreak)]
	[Serializable]
	public class AMEstimatePriceBreak : PXBqlTable, IBqlTable
	{
		#region PK
		public class PK : PrimaryKeyOf<AMEstimatePriceBreak>.By<estimateID, revisionID, lineNbr>
		{
			public static AMEstimatePriceBreak Find(PXGraph graph, string estimateID, string revisionID, int? lineNbr)
				=> FindBy(graph, estimateID, revisionID, lineNbr);
		}
		#endregion
		#region FK
		public static class FK
		{
			public class Estimate : AMEstimateItem.PK.ForeignKeyOf<AMEstimatePriceBreak>.By<estimateID, revisionID> { }
		}
		#endregion

		#region Estimate ID
		/// <inheritdoc cref="AMEstimateItem.EstimateID"/>
		public abstract class estimateID : PX.Data.BQL.BqlString.Field<estimateID> { }
		/// <inheritdoc cref="AMEstimateItem.EstimateID"/>
		[PXDBDefault(typeof(AMEstimateItem.estimateID))]
		[EstimateID(IsKey = true)]
		public virtual string? EstimateID { get; set; }

		#endregion
		#region Revision ID
		/// <inheritdoc cref="AMEstimateItem.RevisionID"/>
		public abstract class revisionID : PX.Data.BQL.BqlString.Field<revisionID> { }
		/// <inheritdoc cref="AMEstimateItem.RevisionID"/>
		[PXDBDefault(typeof(AMEstimateItem.revisionID))]
		[PXDBString(10, IsKey = true, IsUnicode = true, InputMask = ">CCCCCCCCCC")]
		[PXUIField(DisplayName = "Revision", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string? RevisionID { get; set; }

		#endregion
		#region LineNbr
		/// <inheritdoc cref="LineNbr"/>
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }
		/// <summary>
		/// The line number of the document.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXDefault]
		[PXLineNbr(typeof(AMEstimateItem.lineCntrPriceBreak))]
		[PXParent(typeof(Select<AMEstimateItem, Where<AMEstimateItem.estimateID, Equal<Current<AMEstimatePriceBreak.estimateID>>,
			And<AMEstimateItem.revisionID, Equal<Current<AMEstimatePriceBreak.revisionID>>>>>))]
		public virtual int? LineNbr { get; set; }

		#endregion
		#region Inventory ID
		/// <inheritdoc cref="AMEstimateItem.InventoryID"/>
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		/// <inheritdoc cref="AMEstimateItem.InventoryID"/>
		[PXDBInt]
		[PXDefault(typeof(AMEstimateItem.inventoryID), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Invisible, Enabled = false, Visible = false)]
		public virtual Int32? InventoryID { get; set; }

		#endregion
		#region Cury Info ID
		/// <inheritdoc cref="AMEstimateItem.CuryInfoID"/>
		public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }
		/// <inheritdoc cref="AMEstimateItem.CuryInfoID"/>
		[PXDBLong]
		[CurrencyInfo(typeof(AMEstimateItem.curyInfoID))]
		public virtual Int64? CuryInfoID { get; set; }

		#endregion
		#region Is Primary
		/// <inheritdoc cref="IsPrimary"/>
		public abstract class isPrimary : PX.Data.BQL.BqlBool.Field<isPrimary> { }
		/// <summary>
		/// Is the <see cref="AMEstimatePriceBreak"/> the primary record which maintains its values with <see cref="AMEstimateItem"/>.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(typeof(True.When<lineNbr.IsEqual<AMEstimateItem.priceBreakPrimaryLineNbr.FromParent>>.Else<False>))]
		[PXUIField(DisplayName = "Primary")]
		public virtual Boolean? IsPrimary { get; set; }

		#endregion
		#region Order Qty
		/// <inheritdoc cref="AMEstimateItem.OrderQty"/>
		public abstract class orderQty : PX.Data.BQL.BqlDecimal.Field<orderQty> { }
		/// <inheritdoc cref="AMEstimateItem.OrderQty"/>
		[EstimateDBQuantity(typeof(uOM), typeof(baseOrderQty), typeof(inventoryID), HandleEmptyKey = true)]
		[PXUIField(DisplayName = "Order Qty.")]
		[PXCheckUnique(typeof(estimateID), typeof(revisionID), typeof(uOM))]
		public virtual Decimal? OrderQty { get; set; }

		#endregion
		#region Base Order Qty
		/// <inheritdoc cref="AMEstimateItem.BaseOrderQty"/>
		public abstract class baseOrderQty : PX.Data.BQL.BqlDecimal.Field<baseOrderQty> { }
		/// <inheritdoc cref="AMEstimateItem.BaseOrderQty"/>
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? BaseOrderQty { get; set; }

		#endregion
		#region UOM
		/// <inheritdoc cref="AMEstimateItem.UOM"/>
		public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }
		/// <inheritdoc cref="AMEstimateItem.UOM"/>
		[PXDefault(typeof(AMEstimateItem.uOM))]
		[INUnit(typeof(inventoryID))]
		public virtual string? UOM { get; set; }

		#endregion
		#region Lead Time
		/// <inheritdoc cref="AMEstimateItem.LeadTime"/>
		public abstract class leadTime : PX.Data.BQL.BqlInt.Field<leadTime> { }
		/// <inheritdoc cref="AMEstimateItem.LeadTime"/>
		[PXDBInt]
		[PXDefault(typeof(AMEstimateItem.leadTime))]
		[PXUIField(DisplayName = "Lead Time (Days)")]
		public virtual int? LeadTime { get; set; }

		#endregion
		#region Lead Time Override
		/// <inheritdoc cref="AMEstimateItem.LeadTimeOverride"/>
		public abstract class leadTimeOverride : PX.Data.BQL.BqlBool.Field<leadTimeOverride> { }
		/// <inheritdoc cref="AMEstimateItem.LeadTimeOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.leadTimeOverride))]
		[PXUIField(DisplayName = "Override Lead Time")]
		public virtual Boolean? LeadTimeOverride { get; set; }

		#endregion
		#region Fixed Labor Cost
		/// <inheritdoc cref="AMEstimateItem.FixedLaborCost"/>
		public abstract class fixedLaborCost : PX.Data.BQL.BqlDecimal.Field<fixedLaborCost> { }
		/// <inheritdoc cref="AMEstimateItem.FixedLaborCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Fixed Labor Cost")]
		public virtual Decimal? FixedLaborCost { get; set; }

		#endregion
		#region Fixed Labor Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.FixedLaborCalcCost"/>
		public abstract class fixedLaborCalcCost : PX.Data.BQL.BqlDecimal.Field<fixedLaborCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.FixedLaborCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? FixedLaborCalcCost { get; set; }

		#endregion
		#region Fixed Labor Override
		/// <inheritdoc cref="AMEstimateItem.FixedLaborOverride"/>
		public abstract class fixedLaborOverride : PX.Data.BQL.BqlBool.Field<fixedLaborOverride> { }
		/// <inheritdoc cref="AMEstimateItem.FixedLaborOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.fixedLaborOverride))]
		[PXUIField(DisplayName = "Override Fixed Labor Cost")]
		public virtual Boolean? FixedLaborOverride { get; set; }

		#endregion
		#region Variable Labor Override
		/// <inheritdoc cref="AMEstimateItem.VariableLaborOverride"/>
		public abstract class variableLaborOverride : PX.Data.BQL.BqlBool.Field<variableLaborOverride> { }
		/// <inheritdoc cref="AMEstimateItem.VariableLaborOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.variableLaborOverride))]
		[PXUIField(DisplayName = "Override Var. Labor Cost")]
		public virtual Boolean? VariableLaborOverride { get; set; }

		#endregion
		#region Variable Labor Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.VariableLaborCalcCost"/>
		public abstract class variableLaborCalcCost : PX.Data.BQL.BqlDecimal.Field<variableLaborCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.VariableLaborCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? VariableLaborCalcCost { get; set; }

		#endregion
		#region Variable Labor Cost
		/// <inheritdoc cref="AMEstimateItem.VariableLaborCalcCost"/>
		public abstract class variableLaborCost : PX.Data.BQL.BqlDecimal.Field<variableLaborCost> { }
		/// <inheritdoc cref="AMEstimateItem.VariableLaborCalcCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Var. Labor Cost")]
		public virtual Decimal? VariableLaborCost { get; set; }

		#endregion
		#region Machine Override
		/// <inheritdoc cref="AMEstimateItem.MachineOverride"/>
		public abstract class machineOverride : PX.Data.BQL.BqlBool.Field<machineOverride> { }
		/// <inheritdoc cref="AMEstimateItem.MachineOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.machineOverride))]
		[PXUIField(DisplayName = "Override Machine Cost")]
		public virtual Boolean? MachineOverride { get; set; }

		#endregion
		#region Machine Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.MachineCalcCost"/>
		public abstract class machineCalcCost : PX.Data.BQL.BqlDecimal.Field<machineCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.MachineCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? MachineCalcCost { get; set; }

		#endregion
		#region Machine Cost
		/// <inheritdoc cref="AMEstimateItem.MachineCost"/>
		public abstract class machineCost : PX.Data.BQL.BqlDecimal.Field<machineCost> { }
		/// <inheritdoc cref="AMEstimateItem.MachineCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Machine Cost")]
		public virtual Decimal? MachineCost { get; set; }

		#endregion
		#region Material Override
		/// <inheritdoc cref="AMEstimateItem.MaterialOverride"/>
		public abstract class materialOverride : PX.Data.BQL.BqlBool.Field<materialOverride> { }
		/// <inheritdoc cref="AMEstimateItem.MaterialOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.materialOverride))]
		[PXUIField(DisplayName = "Override Material Cost")]
		public virtual Boolean? MaterialOverride { get; set; }

		#endregion
		#region Material Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.MaterialCalcCost"/>
		public abstract class materialCalcCost : PX.Data.BQL.BqlDecimal.Field<materialCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.MaterialCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? MaterialCalcCost { get; set; }

		#endregion
		#region Material Cost
		/// <inheritdoc cref="AMEstimateItem.MaterialCost"/>
		public abstract class materialCost : PX.Data.BQL.BqlDecimal.Field<materialCost> { }
		/// <inheritdoc cref="AMEstimateItem.MaterialCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Material Cost")]
		public virtual Decimal? MaterialCost { get; set; }

		#endregion
		#region Subcontract Override
		/// <inheritdoc cref="AMEstimateItem.SubcontractOverride"/>
		public abstract class subcontractOverride : PX.Data.BQL.BqlBool.Field<subcontractOverride> { }
		/// <inheritdoc cref="AMEstimateItem.SubcontractOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.subcontractOverride))]
		[PXUIField(DisplayName = "Override Subcontract Cost")]
		public virtual Boolean? SubcontractOverride { get; set; }

		#endregion
		#region Subcontract Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.SubcontractCalcCost"/>
		public abstract class subcontractCalcCost : PX.Data.BQL.BqlDecimal.Field<subcontractCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.SubcontractCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? SubcontractCalcCost { get; set; }

		#endregion
		#region Subcontract Cost
		/// <inheritdoc cref="AMEstimateItem.SubcontractCost"/>
		public abstract class subcontractCost : PX.Data.BQL.BqlDecimal.Field<subcontractCost> { }
		/// <inheritdoc cref="AMEstimateItem.SubcontractCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Subcontract Cost")]
		public virtual Decimal? SubcontractCost { get; set; }

		#endregion
		#region ReferenceMaterialCost
		/// <inheritdoc cref="AMEstimateItem.ReferenceMaterialCost"/>
		public abstract class referenceMaterialCost : PX.Data.BQL.BqlDecimal.Field<referenceMaterialCost> { }
		/// <inheritdoc cref="AMEstimateItem.ReferenceMaterialCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Ref. Material Cost", Enabled = false)]
		public virtual Decimal? ReferenceMaterialCost { get; set; }

		#endregion
		#region Tool Override
		/// <inheritdoc cref="AMEstimateItem.ToolOverride"/>
		public abstract class toolOverride : PX.Data.BQL.BqlBool.Field<toolOverride> { }
		/// <inheritdoc cref="AMEstimateItem.ToolOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.toolOverride))]
		[PXUIField(DisplayName = "Override Tool Cost")]
		public virtual Boolean? ToolOverride { get; set; }

		#endregion
		#region Tool Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.ToolCalcCost"/>
		public abstract class toolCalcCost : PX.Data.BQL.BqlDecimal.Field<toolCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.ToolCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? ToolCalcCost { get; set; }

		#endregion
		#region Tool Cost
		/// <inheritdoc cref="AMEstimateItem.ToolCost"/>
		public abstract class toolCost : PX.Data.BQL.BqlDecimal.Field<toolCost> { }
		/// <inheritdoc cref="AMEstimateItem.ToolCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Tool Cost")]
		public virtual Decimal? ToolCost { get; set; }

		#endregion
		#region Fixed Overhead Override
		/// <inheritdoc cref="AMEstimateItem.FixedOverheadOverride"/>
		public abstract class fixedOverheadOverride : PX.Data.BQL.BqlBool.Field<fixedOverheadOverride> { }
		/// <inheritdoc cref="AMEstimateItem.FixedOverheadOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.fixedOverheadOverride))]
		[PXUIField(DisplayName = "Override Fixed Overhead Cost")]
		public virtual Boolean? FixedOverheadOverride { get; set; }

		#endregion
		#region Fixed Overhead Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.FixedOverheadCalcCost"/>
		public abstract class fixedOverheadCalcCost : PX.Data.BQL.BqlDecimal.Field<fixedOverheadCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.FixedOverheadCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Fix Overhead Calc Cost", Enabled = false, Visible = false)]
		public virtual Decimal? FixedOverheadCalcCost { get; set; }

		#endregion
		#region Fixed Overhead Cost
		/// <inheritdoc cref="AMEstimateItem.FixedOverheadCost"/>
		public abstract class fixedOverheadCost : PX.Data.BQL.BqlDecimal.Field<fixedOverheadCost> { }
		/// <inheritdoc cref="AMEstimateItem.FixedOverheadCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Fixed Overhead Cost")]
		public virtual Decimal? FixedOverheadCost { get; set; }

		#endregion
		#region Variable Overhead Override
		/// <inheritdoc cref="AMEstimateItem.VariableOverheadOverride"/>
		public abstract class variableOverheadOverride : PX.Data.BQL.BqlBool.Field<variableOverheadOverride> { }
		/// <inheritdoc cref="AMEstimateItem.VariableOverheadOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.variableOverheadOverride))]
		[PXUIField(DisplayName = "Override Var. Overhead Cost")]
		public virtual Boolean? VariableOverheadOverride { get; set; }

		#endregion
		#region Variable Overhead Calculated Cost
		/// <inheritdoc cref="AMEstimateItem.VariableOverheadCalcCost"/>
		public abstract class variableOverheadCalcCost : PX.Data.BQL.BqlDecimal.Field<variableOverheadCalcCost> { }
		/// <inheritdoc cref="AMEstimateItem.VariableOverheadCalcCost"/>
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? VariableOverheadCalcCost { get; set; }

		#endregion
		#region Variable Overhead Cost
		/// <inheritdoc cref="AMEstimateItem.VariableOverheadCost"/>
		public abstract class variableOverheadCost : PX.Data.BQL.BqlDecimal.Field<variableOverheadCost> { }
		/// <inheritdoc cref="AMEstimateItem.VariableOverheadCost"/>
		[PXDBPriceCost]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Var. Overhead Cost")]
		public virtual Decimal? VariableOverheadCost { get; set; }

		#endregion
		#region Ext Cost
		/// <inheritdoc cref="AMEstimateItem.ExtCost"/>
		public abstract class extCost : PX.Data.BQL.BqlDecimal.Field<extCost> { }
		/// <inheritdoc cref="AMEstimateItem.ExtCost"/>
		[AMDBCurrencyBase(typeof(curyInfoID), typeof(curyExtCost))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Total Cost", Enabled = false)]
		public virtual Decimal? ExtCost { get; set; }

		#endregion
		#region Cury Ext Cost
		/// <inheritdoc cref="AMEstimateItem.CuryExtCost"/>
		public abstract class curyExtCost : PX.Data.BQL.BqlDecimal.Field<curyExtCost> { }
		/// <inheritdoc cref="AMEstimateItem.CuryExtCost"/>
		[PXDBCurrency(typeof(curyInfoID), typeof(extCost), BaseCalc = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Total Cost", Enabled = false)]
		public virtual Decimal? CuryExtCost { get; set; }

		#endregion
		#region Cury Unit Cost
		/// <inheritdoc cref="AMEstimateItem.CuryUnitCost"/>
		public abstract class curyUnitCost : PX.Data.BQL.BqlDecimal.Field<curyUnitCost> { }
		/// <inheritdoc cref="AMEstimateItem.CuryUnitCost"/>
		[PXDBCurrency(typeof(Search<CommonSetup.decPlPrcCst>), typeof(curyInfoID), typeof(unitCost), BaseCalc = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Unit Cost", Enabled = false)]
		public virtual Decimal? CuryUnitCost { get; set; }

		#endregion
		#region Unit Cost
		/// <inheritdoc cref="AMEstimateItem.UnitCost"/>
		public abstract class unitCost : PX.Data.BQL.BqlDecimal.Field<unitCost> { }
		/// <inheritdoc cref="AMEstimateItem.UnitCost"/>
		[AMDBCurrencyBase(typeof(Search<CommonSetup.decPlPrcCst>), typeof(curyInfoID), typeof(curyUnitCost))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Unit Cost", Enabled = false)]
		public virtual Decimal? UnitCost { get; set; }

		#endregion
		#region Labor Markup Percent
		/// <inheritdoc cref="AMEstimateItem.LaborMarkupPct"/>
		public abstract class laborMarkupPct : PX.Data.BQL.BqlDecimal.Field<laborMarkupPct> { }
		/// <inheritdoc cref="AMEstimateItem.LaborMarkupPct"/>
		[PXDBDecimal(2, MinValue = 0.0)]
		[PXDefault(typeof(AMEstimateItem.laborMarkupPct))]
		[PXUIField(DisplayName = "Labor Markup (%)")]
		public virtual Decimal? LaborMarkupPct { get; set; }

		#endregion
		#region Machine Markup Percent
		/// <inheritdoc cref="AMEstimateItem.MachineMarkupPct"/>
		public abstract class machineMarkupPct : PX.Data.BQL.BqlDecimal.Field<machineMarkupPct> { }
		/// <inheritdoc cref="AMEstimateItem.MachineMarkupPct"/>
		[PXDBDecimal(2, MinValue = 0.0)]
		[PXDefault(typeof(AMEstimateItem.machineMarkupPct))]
		[PXUIField(DisplayName = "Machine Markup (%)")]
		public virtual Decimal? MachineMarkupPct { get; set; }

		#endregion
		#region Material Markup Percent
		/// <inheritdoc cref="AMEstimateItem.MaterialMarkupPct"/>
		public abstract class materialMarkupPct : PX.Data.BQL.BqlDecimal.Field<materialMarkupPct> { }
		/// <inheritdoc cref="AMEstimateItem.MaterialMarkupPct"/>
		[PXDBDecimal(2, MinValue = 0.0)]
		[PXDefault(typeof(AMEstimateItem.materialMarkupPct))]
		[PXUIField(DisplayName = "Material Markup (%)")]
		public virtual Decimal? MaterialMarkupPct { get; set; }

		#endregion
		#region Tool Markup Percent
		/// <inheritdoc cref="AMEstimateItem.ToolMarkupPct"/>
		public abstract class toolMarkupPct : PX.Data.BQL.BqlDecimal.Field<toolMarkupPct> { }
		/// <inheritdoc cref="AMEstimateItem.ToolMarkupPct"/>
		[PXDBDecimal(2, MinValue = 0.0)]
		[PXDefault(typeof(AMEstimateItem.toolMarkupPct))]
		[PXUIField(DisplayName = "Tool Markup (%)")]
		public virtual Decimal? ToolMarkupPct { get; set; }

		#endregion
		#region Overhead Markup Percent
		/// <inheritdoc cref="AMEstimateItem.OverheadMarkupPct"/>
		public abstract class overheadMarkupPct : PX.Data.BQL.BqlDecimal.Field<overheadMarkupPct> { }
		/// <inheritdoc cref="AMEstimateItem.OverheadMarkupPct"/>
		[PXDBDecimal(2, MinValue = 0.0)]
		[PXDefault(typeof(AMEstimateItem.overheadMarkupPct))]
		[PXUIField(DisplayName = "Overhead Markup (%)")]
		public virtual Decimal? OverheadMarkupPct { get; set; }

		#endregion
		#region Subcontract Markup Percent
		/// <inheritdoc cref="AMEstimateItem.SubcontractMarkupPct"/>
		public abstract class subcontractMarkupPct : PX.Data.BQL.BqlDecimal.Field<subcontractMarkupPct> { }
		/// <inheritdoc cref="AMEstimateItem.SubcontractMarkupPct"/>
		[PXDBDecimal(2, MinValue = 0.0)]
		[PXDefault(typeof(AMEstimateItem.subcontractMarkupPct))]
		[PXUIField(DisplayName = "Subcontract Markup (%)")]
		public virtual Decimal? SubcontractMarkupPct { get; set; }

		#endregion
		#region Markup Percent
		/// <inheritdoc cref="AMEstimateItem.MarkupPct"/>
		public abstract class markupPct : PX.Data.BQL.BqlDecimal.Field<markupPct> { }
		/// <inheritdoc cref="AMEstimateItem.MarkupPct"/>
		[PXDBDecimal(2, MinValue = 0.0)]
		[PXDefault(typeof(AMEstimateItem.markupPct))]
		[PXUIField(DisplayName = "Overall Markup (%)")]
		public virtual Decimal? MarkupPct { get; set; }

		#endregion
		#region Markup Pct Override
		/// <inheritdoc cref="AMEstimateItem.MarkupPctOverride"/>
		public abstract class markupPctOverride : PX.Data.BQL.BqlBool.Field<markupPctOverride> { }
		/// <inheritdoc cref="AMEstimateItem.MarkupPctOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.markupPctOverride))]
		[PXUIField(DisplayName = "Override Overall Markup (%)")]
		public virtual Boolean? MarkupPctOverride { get; set; }

		#endregion
		#region Cury Ext Price
		/// <inheritdoc cref="AMEstimateItem.CuryExtPrice"/>
		public abstract class curyExtPrice : PX.Data.BQL.BqlDecimal.Field<curyExtPrice> { }
		/// <inheritdoc cref="AMEstimateItem.CuryExtPrice"/>
		[PXDBCurrency(typeof(curyInfoID), typeof(extPrice), BaseCalc = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Total Price", Enabled = false)]
		public virtual Decimal? CuryExtPrice { get; set; }

		#endregion
		#region Ext Price
		/// <inheritdoc cref="AMEstimateItem.ExtPrice"/>
		public abstract class extPrice : PX.Data.BQL.BqlDecimal.Field<extPrice> { }
		/// <inheritdoc cref="AMEstimateItem.ExtPrice"/>
		[AMDBCurrencyBase(typeof(curyInfoID), typeof(curyExtPrice), RecalculateCondition = typeof(Where<priceOverride, Equal<True>>))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Total Price", Enabled = false)]
		public virtual Decimal? ExtPrice { get; set; }

		#endregion
		#region Cury Unit Price
		/// <inheritdoc cref="AMEstimateItem.CuryUnitPrice"/>
		public abstract class curyUnitPrice : PX.Data.BQL.BqlDecimal.Field<curyUnitPrice> { }
		/// <inheritdoc cref="AMEstimateItem.CuryUnitPrice"/>
		[PXDBCurrency(typeof(Search<CommonSetup.decPlPrcCst>), typeof(curyInfoID), typeof(unitPrice), BaseCalc = false)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Unit Price")]
		public virtual Decimal? CuryUnitPrice { get; set; }

		#endregion
		#region Unit Price
		/// <inheritdoc cref="AMEstimateItem.UnitPrice"/>
		public abstract class unitPrice : PX.Data.BQL.BqlDecimal.Field<unitPrice> { }
		/// <inheritdoc cref="AMEstimateItem.UnitPrice"/>
		[AMDBCurrencyBase(typeof(Search<CommonSetup.decPlPrcCst>), typeof(curyInfoID), typeof(curyUnitPrice), RecalculateCondition = typeof(Where<priceOverride, Equal<True>>))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Unit Price", Enabled = false)]
		public virtual Decimal? UnitPrice { get; set; }

		#endregion
		#region Price Override
		/// <inheritdoc cref="AMEstimateItem.PriceOverride"/>
		public abstract class priceOverride : PX.Data.BQL.BqlBool.Field<priceOverride> { }
		/// <inheritdoc cref="AMEstimateItem.PriceOverride"/>
		[PXDBBool]
		[PXDefault(typeof(AMEstimateItem.priceOverride))]
		[PXUIField(DisplayName = "Override Unit Price")]
		public virtual Boolean? PriceOverride { get; set; }

		#endregion
		#region Print
		/// <inheritdoc cref="Print"/>
		public abstract class print : PX.Data.BQL.BqlBool.Field<print> { }
		/// <summary>
		/// Option to control including <see cref="AMEstimatePriceBreak"/> data in reporting.
		/// </summary>
		[PXDBBool]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Print")]
		public virtual Boolean? Print { get; set; }

		#endregion
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXNote]
		public virtual Guid? NoteID { get; set; }

		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }

		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		[PXDBCreatedByScreenID]
		public virtual string? CreatedByScreenID { get; set; }

		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }

		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }

		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		[PXDBLastModifiedByScreenID]
		public virtual string? LastModifiedByScreenID { get; set; }

		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }

		#endregion
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp]
		public virtual Byte[]? tstamp { get; set; }

		#endregion
	}
}
