#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using System;

namespace PX.Objects.AM.Accumulator
{
	/// <summary>
	/// Accumulator DAC for <see cref="AMProdOvhd"/>.
	/// Keys: <see cref="OrderType"/>, <see cref="ProdOrdID"/>, <see cref="OperationID"/>, <see cref="LineID"/>.
	/// </summary>
	[PXHidden]
	[Serializable]
	[Accumulator(BqlTable = typeof(AMProdOvhd))]
	public class ProdOvhdUpdate : PXBqlTable, IBqlTable
	{
		// Keys
		#region OrderType
		/// <inheritdoc cref="AMProdOvhd.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMProdOvhd.OrderType"/>
		[AMOrderTypeField(IsKey = true, Visible = false, Enabled = false)]
		public virtual string? OrderType { get; set; }

		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdOvhd.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMProdOvhd.ProdOrdID"/>
		[ProductionNbr(IsKey = true, Visible = false, Enabled = false)]
		public virtual string? ProdOrdID { get; set; }

		#endregion
		#region OperationID
		/// <inheritdoc cref="AMProdOvhd.OperationID"/>
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

		/// <inheritdoc cref="AMProdOvhd.OperationID"/>
		[OperationIDField(IsKey = true, Visible = false, Enabled = false)]
		public virtual int? OperationID { get; set; }
		#endregion
		#region LineID
		/// <inheritdoc cref="AMProdOvhd.LineID"/>
		public abstract class lineID : PX.Data.BQL.BqlInt.Field<lineID> { }

		/// <inheritdoc cref="AMProdOvhd.LineID"/>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "LineID", Visible = false, Enabled = false)]
		public virtual Int32? LineID { get; set; }

		#endregion

		// Accumulate
		#region TotActCost
		/// <inheritdoc cref="AMProdOvhd.TotActCost"/>
		public abstract class totActCost : PX.Data.BQL.BqlDecimal.Field<totActCost> { }

		/// <inheritdoc cref="AMProdOvhd.TotActCost"/>
		[PXDBBaseCury]
		[PXUIField(DisplayName = "Total Actual Cost", Enabled = false)]
		public virtual Decimal? TotActCost { get; set; }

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

				columns.UpdateOnly = true;
				columns.Update<lastModifiedByID>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedDateTime>(PXDataFieldAssign.AssignBehavior.Replace);
				columns.Update<lastModifiedByScreenID>(PXDataFieldAssign.AssignBehavior.Replace);

				return true;
			}
		}
	}
}
