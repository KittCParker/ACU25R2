#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Projections
{
	/// <summary>
	/// PXProjection using <see cref="AMProdOvhd"/>, <see cref="AMOverhead"/>, and <see cref="AMOverheadCurySettings"/>.
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(Select2<AMProdOvhd,
				InnerJoin<AMOverhead, On<AMProdOvhd.ovhdID, Equal<AMOverhead.ovhdID>>,
				LeftJoin<AMOverheadCurySettings, On<AMOverheadCurySettings.ovhdID, Equal<AMOverhead.ovhdID>>>>>))]
	public class AMProdOverhead : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="AMProdOvhd.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMProdOvhd.OrderType"/>
		[AMOrderTypeField(IsKey = true, BqlField = typeof(AMProdOvhd.orderType))]
		public virtual string? OrderType { get; set; }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdOvhd.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMProdOvhd.ProdOrdID"/>
		[ProductionNbr(IsKey = true, BqlField = typeof(AMProdOvhd.prodOrdID))]
		public virtual string? ProdOrdID { get; set; }
		#endregion
		#region OperationID
		/// <inheritdoc cref="AMProdOvhd.OperationID"/>
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

		/// <inheritdoc cref="AMProdOvhd.OperationID"/>
		[OperationIDField(IsKey = true, BqlField = typeof(AMProdOvhd.operationID))]
		public virtual int? OperationID { get; set; }
		#endregion
		#region LineID
		/// <inheritdoc cref="AMProdOvhd.LineID"/>
		public abstract class lineID : PX.Data.BQL.BqlInt.Field<lineID> { }

		/// <inheritdoc cref="AMProdOvhd.LineID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(AMProdOvhd.lineID))]
		[PXUIField(DisplayName = "Line ID")]
		public virtual int? LineID { get; set; }
		#endregion
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXDBGuid(BqlField = typeof(AMProdOvhd.noteID))]
		public virtual Guid? NoteID { get; set; }
		#endregion
		#region OvhdID
		/// <inheritdoc cref="AMProdOvhd.OvhdID"/>
		public abstract class ovhdID : PX.Data.BQL.BqlString.Field<ovhdID> { }

		/// <inheritdoc cref="AMProdOvhd.OvhdID"/>
		[OverheadIDField(BqlField = typeof(AMProdOvhd.ovhdID))]
		public virtual string? OvhdID { get; set; }
		#endregion
		#region OFactor
		/// <inheritdoc cref="AMProdOvhd.OFactor"/>
		public abstract class oFactor : PX.Data.BQL.BqlDecimal.Field<oFactor> { }

		/// <inheritdoc cref="AMProdOvhd.OFactor"/>
		[PXDBDecimal(3, BqlField = typeof(AMProdOvhd.oFactor))]
		[PXUIField(DisplayName = "Factor")]
		public virtual decimal? OFactor { get; set; }
		#endregion
		#region TotActCost
		/// <inheritdoc cref="AMProdOvhd.TotActCost"/>
		public abstract class totActCost : PX.Data.BQL.BqlDecimal.Field<totActCost> { }

		/// <inheritdoc cref="AMProdOvhd.TotActCost"/>
		[PXDBBaseCury(BqlField = typeof(AMProdOvhd.totActCost))]
		[PXUIField(DisplayName = "Total Actual Cost")]
		public virtual decimal? TotActCost { get; set; }
		#endregion
		#region OvhdType
		/// <inheritdoc cref="AMOverhead.OvhdType"/>
		public abstract class ovhdType : PX.Data.BQL.BqlString.Field<ovhdType> { }

		/// <inheritdoc cref="AMOverhead.OvhdType"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMOverhead.ovhdType))]
		[PXUIField(DisplayName = "Type")]
		public virtual string? OvhdType { get; set; }
		#endregion
		#region AcctID
		/// <inheritdoc cref="AMOverhead.AcctID"/>
		public abstract class acctID : PX.Data.BQL.BqlInt.Field<acctID> { }

		/// <inheritdoc cref="AMOverhead.AcctID"/>
		[PXDBInt(BqlField = typeof(AMOverhead.acctID))]
		[PXUIField(DisplayName = "Account")]
		public virtual Int32? AcctID { get; set; }
		#endregion
		#region SubID
		/// <inheritdoc cref="AMOverhead.SubID"/>
		public abstract class subID : PX.Data.BQL.BqlInt.Field<subID> { }

		/// <inheritdoc cref="AMOverhead.SubID"/>
		[PXDBInt(BqlField = typeof(AMOverhead.subID))]
		[PXUIField(DisplayName = "Subaccount")]
		public virtual Int32? SubID { get; set; }
		#endregion
		#region CostRate
		/// <inheritdoc cref="AMOverheadCurySettings.CostRate"/>
		public abstract class costRate : PX.Data.BQL.BqlDecimal.Field<costRate> { }

		/// <inheritdoc cref="AMOverheadCurySettings.CostRate"/>
		[PXDBPriceCost(BqlField = typeof(AMOverheadCurySettings.costRate))]
		[PXUIField(DisplayName = "Cost Rate")]
		public virtual Decimal? CostRate { get; set; }
		#endregion
		#region CuryID
		/// <inheritdoc cref="AMOverheadCurySettings.CuryID"/>
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		/// <inheritdoc cref="AMOverheadCurySettings.CuryID"/>
		[PXDBString(IsUnicode = true, BqlField = typeof(AMOverheadCurySettings.curyID))]
		[PXUIField(DisplayName = "Currency")]
		public virtual string? CuryID { get; set; }
		#endregion
	}
}
