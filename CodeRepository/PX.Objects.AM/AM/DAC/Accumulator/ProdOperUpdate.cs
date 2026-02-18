#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Accumulator
{
	/// <summary>
	/// Accumulator DAC for <see cref="AMProdOper"/>.
	/// </summary>
	[PXHidden]
	[Serializable]
	[Accumulator(BqlTable = typeof(AMProdOper))]
	public class ProdOperUpdate : PXBqlTable, IBqlTable, IProdOper
	{
		// Keys
		#region OrderType
		/// <inheritdoc cref="AMProdOper.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMProdOper.OrderType"/>
		[AMOrderTypeField(IsKey = true, Visible = false, Enabled = false)]
		public virtual string? OrderType { get; set; }

		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdOper.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMProdOper.ProdOrdID"/>
		[ProductionNbr(IsKey = true, Visible = false, Enabled = false)]
		public virtual string? ProdOrdID { get; set; }

		#endregion
		#region OperationID
		/// <inheritdoc cref="AMProdOper.OperationID"/>
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

		/// <inheritdoc cref="AMProdOper.OperationID"/>
		[OperationIDField(IsKey = true, Visible = false, Enabled = false)]
		public virtual int? OperationID { get; set; }
		#endregion

		// Accumulate
		#region QtyComplete
		/// <inheritdoc cref="AMProdOper.QtyComplete"/>
		public abstract class qtyComplete : PX.Data.BQL.BqlDecimal.Field<qtyComplete> { }

		/// <inheritdoc cref="AMProdOper.QtyComplete"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Qty Complete", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual Decimal? QtyComplete { get; set; }
		#endregion
		#region BaseQtyComplete
		/// <inheritdoc cref="AMProdOper.BaseQtyComplete"/>
		public abstract class baseQtyComplete : PX.Data.BQL.BqlDecimal.Field<baseQtyComplete> { }

		/// <inheritdoc cref="AMProdOper.BaseQtyComplete"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Base Qty Complete", Visible = false)]
		public virtual Decimal? BaseQtyComplete { get; set; }
		#endregion
		#region QtyScrapped
		/// <inheritdoc cref="AMProdOper.QtyScrapped"/>
		public abstract class qtyScrapped : PX.Data.BQL.BqlDecimal.Field<qtyScrapped> { }
		/// <inheritdoc cref="AMProdOper.QtyScrapped"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Qty Scrapped")]
		public virtual Decimal? QtyScrapped { get; set; }
		#endregion
		#region BaseQtyScrapped
		/// <inheritdoc cref="AMProdOper.BaseQtyScrapped"/>
		public abstract class baseQtyScrapped : PX.Data.BQL.BqlDecimal.Field<baseQtyScrapped> { }

		/// <inheritdoc cref="AMProdOper.BaseQtyScrapped"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Base Qty Scrapped", Visible = false)]
		public virtual Decimal? BaseQtyScrapped { get; set; }
		#endregion
		#region TotalQty
		/// <inheritdoc cref="AMProdOper.TotalQty"/>
		public abstract class totalQty : PX.Data.BQL.BqlDecimal.Field<totalQty> { }
		/// <inheritdoc cref="AMProdOper.TotalQty"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Total Qty")]
		public virtual Decimal? TotalQty { get; set; }
		#endregion
		#region BaseTotalQty
		/// <inheritdoc cref="AMProdOper.BaseTotalQty"/>
		public abstract class baseTotalQty : PX.Data.BQL.BqlDecimal.Field<totalQty> { }
		/// <inheritdoc cref="AMProdOper.TotalQty"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Base Total Qty")]
		public virtual Decimal? BaseTotalQty { get; set; }
		#endregion
		#region QtytoProd
		/// <inheritdoc cref="AMProdOper.QtytoProd"/>
		public abstract class qtytoProd : PX.Data.BQL.BqlDecimal.Field<qtytoProd> { }

		/// <inheritdoc cref="AMProdOper.QtytoProd"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Qty to Produce")]
		public virtual Decimal? QtytoProd { get; set; }
		#endregion
		#region BaseQtytoProd
		/// <inheritdoc cref="AMProdOper.BaseQtytoProd"/>
		public abstract class baseQtytoProd : PX.Data.BQL.BqlDecimal.Field<baseQtytoProd> { }

		/// <inheritdoc cref="AMProdOper.BaseQtytoProd"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Base Qty to Produce")]
		public virtual Decimal? BaseQtytoProd { get; set; }
		#endregion

		// TODO: set these fields
		//#region ActStartDate
		//public abstract class actStartDate : PX.Data.BQL.BqlDateTime.Field<actStartDate> { }

		//[PXDBDateAndTime(DisplayNameDate = "Actual Start Date", DisplayNameTime = "Actual Start Time")]
		////[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		//[PXUIField(DisplayName = "Actual Start Date", Visible = false)]
		//public virtual DateTime? ActStartDate { get; set; }
		//#endregion
		//#region ActEndDate
		//public abstract class actEndDate : PX.Data.BQL.BqlDateTime.Field<actEndDate> { }

		//[PXDBDateAndTime(DisplayNameDate = "Actual End Date", DisplayNameTime = "Actual End Time")]
		//[PXUIField(DisplayName = "Actual End Date", Visible = false)]
		//public virtual DateTime? ActEndDate { get; set; }
		//#endregion

		#region LineCntrMatl
		public abstract class lineCntrMatl : PX.Data.BQL.BqlInt.Field<lineCntrMatl> { }

		[PXDBInt]
		public virtual Int32? LineCntrMatl { get; set; }
		#endregion


		// Accumulate
		#region ActualLabor
		/// <inheritdoc cref="AMProdOper.ActualLabor"/>
		public abstract class actualLabor : PX.Data.BQL.BqlDecimal.Field<actualLabor> { }

		/// <inheritdoc cref="AMProdOper.ActualLabor"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Labor", Enabled = false)]
		public virtual Decimal? ActualLabor { get; set; }
		#endregion
		#region ActualLaborTime
		/// <inheritdoc cref="AMProdOper.ActualLaborTime"/>
		public abstract class actualLaborTime : PX.Data.BQL.BqlInt.Field<actualLaborTime> { }

		/// <inheritdoc cref="AMProdOper.ActualLaborTime"/>
		[PXDBInt]
		[PXUIField(DisplayName = "Labor Time", Enabled = false)]
		public virtual Int32? ActualLaborTime { get; set; }
		#endregion
		#region ActualMachine
		/// <inheritdoc cref="AMProdOper.ActualMachine"/>
		public abstract class actualMachine : PX.Data.BQL.BqlDecimal.Field<actualMachine> { }

		/// <inheritdoc cref="AMProdOper.ActualMachine"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Machine", Enabled = false)]
		public virtual Decimal? ActualMachine { get; set; }
		#endregion
		#region ActualMachineTime
		/// <inheritdoc cref="AMProdOper.ActualMachineTime"/>
		public abstract class actualMachineTime : PX.Data.BQL.BqlInt.Field<actualMachineTime> { }

		/// <inheritdoc cref="AMProdOper.ActualMachineTime"/>
		[PXDBInt]
		[PXUIField(DisplayName = "Actual Machine Time")]
		public virtual Int32? ActualMachineTime { get; set; }
		#endregion
		#region ActualMaterial
		/// <inheritdoc cref="AMProdOper.ActualMaterial"/>
		public abstract class actualMaterial : PX.Data.BQL.BqlDecimal.Field<actualMaterial> { }

		/// <inheritdoc cref="AMProdOper.ActualMaterial"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Material", Enabled = false)]
		public virtual Decimal? ActualMaterial { get; set; }
		#endregion
		#region ActualTool
		/// <inheritdoc cref="AMProdOper.ActualTool"/>
		public abstract class actualTool : PX.Data.BQL.BqlDecimal.Field<actualTool> { }

		/// <inheritdoc cref="AMProdOper.ActualTool"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Tool", Enabled = false)]
		public virtual Decimal? ActualTool { get; set; }
		#endregion
		#region ActualFixedOverhead
		/// <inheritdoc cref="AMProdOper.ActualFixedOverhead"/>
		public abstract class actualFixedOverhead : PX.Data.BQL.BqlDecimal.Field<actualFixedOverhead> { }

		/// <inheritdoc cref="AMProdOper.ActualFixedOverhead"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Fixed Overhead", Enabled = false)]
		public virtual Decimal? ActualFixedOverhead { get; set; }
		#endregion
		#region ActualVariableOverhead
		/// <inheritdoc cref="AMProdOper.ActualVariableOverhead"/>
		public abstract class actualVariableOverhead : PX.Data.BQL.BqlDecimal.Field<actualVariableOverhead> { }

		/// <inheritdoc cref="AMProdOper.ActualVariableOverhead"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Variable Overhead", Enabled = false)]
		public virtual Decimal? ActualVariableOverhead { get; set; }
		#endregion
		#region ActualSubcontract
		/// <inheritdoc cref="AMProdOper.ActualSubcontract"/>
		public abstract class actualSubcontract : PX.Data.BQL.BqlDecimal.Field<actualSubcontract> { }

		/// <inheritdoc cref="AMProdOper.ActualSubcontract"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Subcontract", Enabled = false)]
		public virtual Decimal? ActualSubcontract { get; set; }
		#endregion
		#region WIPAdjustment
		/// <inheritdoc cref="AMProdOper.WIPAdjustment"/>
		public abstract class wIPAdjustment : PX.Data.BQL.BqlDecimal.Field<wIPAdjustment> { }

		/// <inheritdoc cref="AMProdOper.WIPAdjustment"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Adjustments", Enabled = false)]
		public virtual Decimal? WIPAdjustment { get; set; }
		#endregion
		#region ScrapAmount
		/// <inheritdoc cref="AMProdOper.ScrapAmount"/>
		public abstract class scrapAmount : PX.Data.BQL.BqlDecimal.Field<scrapAmount> { }

		/// <inheritdoc cref="AMProdOper.ScrapAmount"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Scrap", Enabled = false)]
		public virtual Decimal? ScrapAmount { get; set; }
		#endregion
		#region WIPTotal
		/// <inheritdoc cref="AMProdOper.WIPTotal"/>
		public abstract class wIPTotal : PX.Data.BQL.BqlDecimal.Field<wIPTotal> { }

		/// <inheritdoc cref="AMProdOper.WIPTotal"/>
		[PXUIField(DisplayName = "WIP Total")]
		//[PXBaseCury] avoid rounding until roll up
		[PXDecimal]
		public virtual decimal? WIPTotal { get; set; }

		#endregion
		#region WIPComp
		/// <inheritdoc cref="AMProdOper.WIPComp"/>
		public abstract class wIPComp : PX.Data.BQL.BqlDecimal.Field<wIPComp> { }

		/// <inheritdoc cref="AMProdOper.WIPComp"/>
		[PXUIField(DisplayName = "MFG to Inventory")]
		[PXDBBaseCury]
		public virtual Decimal? WIPComp { get; set; }
		#endregion
		#region BaseMaterialQty
		/// <inheritdoc cref="AMProdOper.BaseMaterialQty"/>
		public abstract class baseMaterialQty : PX.Data.BQL.BqlDecimal.Field<baseMaterialQty> { }

		/// <inheritdoc cref="AMProdOper.BaseMaterialQty"/>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Base Total Qty")]
		public virtual decimal? BaseMaterialQty { get; set; }

		#endregion


		// Update
		#region StatusID
		/// <inheritdoc cref="AMProdOper.StatusID"/>
		public abstract class statusID : PX.Data.BQL.BqlString.Field<statusID> { }

		/// <inheritdoc cref="AMProdOper.StatusID"/>
		[PXDBString(1, IsFixed = true)]
		[PXUIField(DisplayName = "Status")]
		public virtual string? StatusID { get; set; }
		#endregion
		#region LastModifiedByID

		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID { get; set; }

		#endregion
		#region LastModifiedByScreenID

		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		[PXDBLastModifiedByScreenID()]
		public virtual string? LastModifiedByScreenID { get; set; }

		#endregion
		#region LastModifiedDateTime

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime { get; set; }

		#endregion

		public class AccumulatorAttribute : PXAccumulatorAttribute
		{
			public AccumulatorAttribute()
			{
				SingleRecord = true;
			}

			protected override bool PrepareInsert(PXCache cache, object row, PXAccumulatorCollection columns)
			{
				if (!base.PrepareInsert(cache, row, columns))
					return false;

				var prodOper = (ProdOperUpdate)row;
				if (prodOper.ActualLaborTime.HasValue)
				{
					columns.Update<actualLaborTime>(prodOper.ActualLaborTime, PXDataFieldAssign.AssignBehavior.Summarize);
				}
				if (prodOper.ActualMachineTime.HasValue)
				{
					columns.Update<actualMachineTime>(prodOper.ActualMachineTime, PXDataFieldAssign.AssignBehavior.Summarize);
				}
				if(prodOper.LineCntrMatl.HasValue)
				{
					columns.Update<lineCntrMatl>(prodOper.LineCntrMatl, PXDataFieldAssign.AssignBehavior.Maximize);
				}

				columns.UpdateOnly = true;

				if (!string.IsNullOrWhiteSpace(prodOper.StatusID))
				{
					columns.Update<statusID>(PXDataFieldAssign.AssignBehavior.Replace); 
				}

				columns.Update<lastModifiedByID>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedDateTime>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedByScreenID>(PXDataFieldAssign.AssignBehavior.Replace);

				return true;
			}
		}
	}
}
