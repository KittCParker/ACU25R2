#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using System;

namespace PX.Objects.AM.Accumulator
{
	/// <summary>
	/// Accumulator DAC for <see cref="AMProdTotal"/>.
	/// </summary>
	[PXHidden]
	[Serializable]
	[Accumulator(BqlTable = typeof(AMProdTotal))]
	public class ProdTotalUpdate : PXBqlTable, IBqlTable
	{
		// Keys
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[AMOrderTypeField(IsKey = true)]
		public virtual string? OrderType { get; set; }

		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[ProductionNbr(IsKey = true)]
		public virtual string? ProdOrdID { get; set; }

		#endregion

		// Accumulate
		#region ActualLabor
		/// <inheritdoc cref="AMProdTotal.ActualLabor"/>
		public abstract class actualLabor : PX.Data.BQL.BqlDecimal.Field<actualLabor> { }

		/// <inheritdoc cref="AMProdTotal.ActualLabor"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Labor", Enabled = false)]
		public virtual Decimal? ActualLabor { get; set; }
		#endregion
		#region ActualLaborTime
		/// <inheritdoc cref="AMProdTotal.ActualLaborTime"/>
		public abstract class actualLaborTime : PX.Data.BQL.BqlInt.Field<actualLaborTime> { }

		/// <inheritdoc cref="AMProdTotal.ActualLaborTime"/>
		[ProductionTotalTimeDB]
		[PXDefault(0)]
		[PXUIField(DisplayName = "Labor Time", Enabled = false)]
		public virtual Int32? ActualLaborTime { get; set; }
		#endregion
		#region ActualMachine
		/// <inheritdoc cref="AMProdTotal.ActualMachine"/>
		public abstract class actualMachine : PX.Data.BQL.BqlDecimal.Field<actualMachine> { }

		/// <inheritdoc cref="AMProdTotal.ActualMachine"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Machine", Enabled = false)]
		public virtual Decimal? ActualMachine { get; set; }
		#endregion
		#region ActualMaterial
		/// <inheritdoc cref="AMProdTotal.ActualMaterial"/>
		public abstract class actualMaterial : PX.Data.BQL.BqlDecimal.Field<actualMaterial> { }

		/// <inheritdoc cref="AMProdTotal.ActualMaterial"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Material", Enabled = false)]
		public virtual Decimal? ActualMaterial { get; set; }
		#endregion
		#region ActualTool
		/// <inheritdoc cref="AMProdTotal.ActualTool"/>
		public abstract class actualTool : PX.Data.BQL.BqlDecimal.Field<actualTool> { }

		/// <inheritdoc cref="AMProdTotal.ActualTool"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Tool", Enabled = false)]
		public virtual Decimal? ActualTool { get; set; }
		#endregion
		#region ActualFixedOverhead
		/// <inheritdoc cref="AMProdTotal.ActualFixedOverhead"/>
		public abstract class actualFixedOverhead : PX.Data.BQL.BqlDecimal.Field<actualFixedOverhead> { }

		/// <inheritdoc cref="AMProdTotal.ActualFixedOverhead"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Fixed Overhead", Enabled = false)]
		public virtual Decimal? ActualFixedOverhead { get; set; }
		#endregion
		#region ActualVariableOverhead
		/// <inheritdoc cref="AMProdTotal.ActualVariableOverhead"/>
		public abstract class actualVariableOverhead : PX.Data.BQL.BqlDecimal.Field<actualVariableOverhead> { }

		/// <inheritdoc cref="AMProdTotal.ActualVariableOverhead"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Variable Overhead", Enabled = false)]
		public virtual Decimal? ActualVariableOverhead { get; set; }
		#endregion
		#region ActualSubcontract
		/// <inheritdoc cref="AMProdTotal.ActualSubcontract"/>
		public abstract class actualSubcontract : PX.Data.BQL.BqlDecimal.Field<actualSubcontract> { }

		/// <inheritdoc cref="AMProdTotal.ActualSubcontract"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Subcontract", Enabled = false)]
		public virtual Decimal? ActualSubcontract { get; set; }
		#endregion
		#region WIPAdjustment
		/// <inheritdoc cref="AMProdTotal.WIPAdjustment"/>
		public abstract class wIPAdjustment : PX.Data.BQL.BqlDecimal.Field<wIPAdjustment> { }

		/// <inheritdoc cref="AMProdTotal.WIPAdjustment"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Adjustments", Enabled = false)]
		public virtual Decimal? WIPAdjustment { get; set; }
		#endregion
		#region ScrapAmount
		/// <inheritdoc cref="AMProdTotal.ScrapAmount"/>
		public abstract class scrapAmount : PX.Data.BQL.BqlDecimal.Field<scrapAmount> { }

		/// <inheritdoc cref="AMProdTotal.ScrapAmount"/>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0000")]
		[PXUIField(DisplayName = "Scrap", Enabled = false)]
		public virtual Decimal? ScrapAmount { get; set; }
		#endregion

		// Update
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

				var prodTotal = (ProdTotalUpdate)row;
				if (prodTotal.ActualLaborTime.HasValue)
				{
					columns.Update<actualLaborTime>(prodTotal.ActualLaborTime, PXDataFieldAssign.AssignBehavior.Summarize);
				}

				columns.UpdateOnly = true;
				columns.Update<lastModifiedByID>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedDateTime>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedByScreenID>(PXDataFieldAssign.AssignBehavior.Replace);

				return true;
			}
		}
	}
}
