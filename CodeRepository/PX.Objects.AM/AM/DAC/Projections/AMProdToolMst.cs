#nullable enable
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Projections
{
	/// <summary>
	/// PXProjection using <see cref="AMProdTool"/> and <see cref="AMToolMst"/>.
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(SelectFrom<AMProdTool>
				.InnerJoin<AMToolMst>.On<AMProdTool.toolID.IsEqual<AMToolMst.toolID>>))]
	public class AMProdToolMst : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="AMProdTool.OrderType"/>
		public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMProdTool.OrderType"/>
		[AMOrderTypeField(IsKey = true, BqlField = typeof(AMProdTool.orderType))]
		public virtual string? OrderType {get; set;}

		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdTool.ProdOrdID"/>
		public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

		/// <inheritdoc cref="AMProdTool.ProdOrdID"/>
		[ProductionNbr(IsKey = true, BqlField = typeof(AMProdTool.prodOrdID))]
		public virtual string? ProdOrdID { get; set; }

		#endregion
		#region OperationID
		/// <inheritdoc cref="AMProdTool.OperationID"/>
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }

		/// <inheritdoc cref="AMProdTool.OperationID"/>
		[OperationIDField(IsKey = true, BqlField = typeof(AMProdTool.operationID))]
		public virtual int? OperationID { get; set; }
		#endregion
		#region LineID
		/// <inheritdoc cref="AMProdTool.LineID"/>
		public abstract class lineID : PX.Data.BQL.BqlInt.Field<lineID> { }

		/// <inheritdoc cref="AMProdTool.LineID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(AMProdTool.lineID))]
		[PXUIField(DisplayName = "LineID")]
		public virtual Int32? LineID { get; set; }

		#endregion
		#region ToolID
		/// <inheritdoc cref="AMProdTool.ToolID"/>
		public abstract class toolID : PX.Data.BQL.BqlString.Field<toolID> { }

		/// <inheritdoc cref="AMProdTool.ToolID"/>
		[ToolIDField(BqlField = typeof(AMProdTool.toolID))]
		public virtual string? ToolID { get; set; }

		#endregion
		#region QtyReq
		/// <inheritdoc cref="AMProdTool.QtyReq"/>
		public abstract class qtyReq : PX.Data.BQL.BqlDecimal.Field<qtyReq> { }

		/// <inheritdoc cref="AMProdTool.QtyReq"/>
		[PXDBQuantity(BqlField = typeof(AMProdTool.qtyReq))]
		[PXUIField(DisplayName = "Qty Required")]
		public virtual decimal? QtyReq { get; set; }

		#endregion
		#region UnitCost
		/// <inheritdoc cref="AMProdTool.UnitCost"/>
		public abstract class unitCost : PX.Data.BQL.BqlDecimal.Field<unitCost> { }

		/// <inheritdoc cref="AMProdTool.UnitCost"/>
		[PXDBPriceCost(BqlField = typeof(AMProdTool.unitCost))]
		[PXUIField(DisplayName = "Unit Cost")]
		public virtual decimal? UnitCost { get; set; }

		#endregion
		#region NoteID

		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXDBGuid(BqlField = typeof(AMProdTool.noteID))]
		public virtual Guid? NoteID { get; set; }

		#endregion
		#region AcctID
		/// <inheritdoc cref="AMToolMst.AcctID"/>
		public abstract class acctID : PX.Data.BQL.BqlInt.Field<acctID> { }

		/// <inheritdoc cref="AMToolMst.AMToolMst"/>
		[PXDBInt(BqlField = typeof(AMToolMst.acctID))]
		[PXUIField(DisplayName = "Account")]
		public virtual Int32? AcctID { get; set; }
		#endregion
		#region SubID
		/// <inheritdoc cref="AMToolMst.SubID"/>
		public abstract class subID : PX.Data.BQL.BqlInt.Field<subID> { }

		/// <inheritdoc cref="AMToolMst.SubID"/>
		[PXDBInt(BqlField = typeof(AMToolMst.subID))]
		[PXUIField(DisplayName = "Subaccount")]
		public virtual Int32? SubID { get; set; }
		#endregion
	}
}
