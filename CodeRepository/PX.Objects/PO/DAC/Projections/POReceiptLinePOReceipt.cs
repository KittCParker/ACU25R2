using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.GL;
using PX.Objects.IN;
using System;

namespace PX.Objects.PO
{
	/// <summary>
	/// Read-only class for selector
	/// </summary>
	[PXProjection(typeof(SelectFrom<POReceiptLine>.
		InnerJoin<POReceipt>.On<POReceiptLine.FK.Receipt>),
		Persistent = false)]
	[Serializable]
	[PXCacheName(Messages.POReceiptLine)]
	public partial class POReceiptLinePOReceipt : PXBqlTable, IBqlTable
	{
		#region ReceiptType
		/// <inheritdoc cref="ReceiptType"/>
		public abstract class receiptType : PX.Data.BQL.BqlString.Field<receiptType> { }

		/// <inheritdoc cref="POReceipt.ReceiptType"/>
		[PXDBString(2, IsFixed = true, IsKey = true, BqlField = typeof(POReceipt.receiptType))]
		[POReceiptType.List]
		[PXUIField(DisplayName = "Type", Enabled = false)]
		public virtual string ReceiptType
		{
			get;
			set;
		}
		#endregion
		#region ReceiptNbr
		/// <inheritdoc cref="ReceiptNbr"/>
		public abstract class receiptNbr : PX.Data.BQL.BqlString.Field<receiptNbr> { }

		/// <inheritdoc cref="POReceipt.ReceiptNbr"/>
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = ">CCCCCCCCCCCCCCC", BqlField = typeof(POReceipt.receiptNbr))]
		[POReceiptType.RefNbr(typeof(Search<POReceipt.receiptNbr, Where<POReceipt.receiptType.IsEqual<receiptType.FromCurrent>>>), Filterable = true)]
		[PXUIField(DisplayName = "Receipt Nbr.", Enabled = false)]
		public virtual string ReceiptNbr
		{
			get;
			set;
		}
		#endregion
		#region LineNbr
		/// <inheritdoc cref="LineNbr"/>
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

		/// <inheritdoc cref="POReceiptLine.LineNbr"/>
		[PXDBInt(IsKey = true, BqlField = typeof(POReceiptLine.lineNbr))]
		[PXUIField(DisplayName = "Line Nbr.", Enabled = false)]
		public virtual int? LineNbr
		{
			get;
			set;
		}
		#endregion
		#region BranchID
		/// <inheritdoc cref="BranchID"/>
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		/// <inheritdoc cref="POReceiptLine.BranchID"/>
		[Branch(BqlField = typeof(POReceiptLine.branchID))]
		public virtual int? BranchID
		{
			get;
			set;
		}
		#endregion
		#region POType
		/// <inheritdoc cref="POType"/>
		public abstract class pOType : PX.Data.BQL.BqlString.Field<pOType> { }

		/// <inheritdoc cref="POReceiptLine.POType"/>
		[PXDBString(2, IsFixed = true, BqlField = typeof(POReceiptLine.pOType))]
		[POOrderType.List]
		[PXUIField(DisplayName = "Order Type", Enabled = false)]
		public virtual string POType
		{
			get;
			set;
		}
		#endregion
		#region PONbr
		/// <inheritdoc cref="PONbr"/>
		public abstract class pONbr : PX.Data.BQL.BqlString.Field<pONbr> { }

		/// <inheritdoc cref="POReceiptLine.PONbr"/>
		[PXDBString(POReceiptLine.pONbr.Length, IsUnicode = true, BqlField = typeof(POReceiptLine.pONbr))]
		[PXUIField(DisplayName = "Order Nbr.", Enabled = false)]
		[PO.RefNbr(typeof(Search<POOrder.orderNbr>), Filterable = true)]
		public virtual string PONbr
		{
			get;
			set;
		}
		#endregion
		#region POLineNbr
		/// <inheritdoc cref="POLineNbr"/>
		public abstract class pOLineNbr : PX.Data.BQL.BqlInt.Field<pOLineNbr> { }

		/// <inheritdoc cref="POReceiptLine.POLineNbr"/>
		[PXDBInt(BqlField = typeof(POReceiptLine.pOLineNbr))]
		[PXUIField(DisplayName = "PO Line Nbr.", Enabled = false)]
		public virtual int? POLineNbr
		{
			get;
			set;
		}
		#endregion
		#region ReceiptDate
		/// <inheritdoc cref="ReceiptDate"/>
		public abstract class receiptDate : PX.Data.BQL.BqlDateTime.Field<receiptDate> { }

		/// <inheritdoc cref="POReceipt.ReceiptDate"/>
		[PXDBDate(BqlField = typeof(POReceipt.receiptDate))]
		[PXUIField(DisplayName = "Date", Enabled = false)]
		public virtual DateTime? ReceiptDate
		{
			get;
			set;
		}
		#endregion
		#region Status
		/// <inheritdoc cref="Status"/>
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <inheritdoc cref="POReceipt.Status"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(POReceipt.status))]
		[PXDefault(POReceiptStatus.Hold)]
		[PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		[POReceiptStatus.List()]
		public virtual String Status
		{
			get;
			set;
		}
		#endregion
		#region InventoryID
		/// <inheritdoc cref="InventoryID"/>
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="POReceiptLine.InventoryID"/>
		[Inventory(Enabled = false, BqlField = typeof(POReceiptLine.inventoryID))]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion
		#region LotSerialNbr
		/// <inheritdoc cref="LotSerialNbr"/>
		public abstract class lotSerialNbr : PX.Data.BQL.BqlString.Field<lotSerialNbr> { }

		/// <inheritdoc cref="POReceiptLine.LotSerialNbr"/>
		[PXDBString(INLotSerialStatusByCostCenter.lotSerialNbr.Length, IsUnicode = true, BqlField = typeof(POReceiptLine.lotSerialNbr))]
		public virtual String LotSerialNbr 
		{
			get;
			set;
		}
		#endregion
		#region UOM
		/// <inheritdoc cref="UOM"/>
		public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

		/// <inheritdoc cref="POReceiptLine.UOM"/>
		[INUnit(typeof(POReceiptLine.inventoryID), Enabled = false, BqlField = typeof(POReceiptLine.uOM))]
		public virtual string UOM
		{
			get;
			set;
		}
		#endregion
		#region ReceiptQty
		/// <inheritdoc cref="ReceiptQty"/>
		public abstract class receiptQty : PX.Data.BQL.BqlDecimal.Field<receiptQty> { }

		/// <inheritdoc cref="POReceiptLine.ReceiptQty"/>
		[PXDBQuantity(BqlField = typeof(POReceiptLine.receiptQty))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Receipt Qty.", Enabled = false)]
		public virtual decimal? ReceiptQty
		{
			get;
			set;
		}
		#endregion
		#region InvtMult
		/// <inheritdoc cref="InvtMult"/>
		public abstract class invtMult : PX.Data.BQL.BqlShort.Field<invtMult> { }

		/// <inheritdoc cref="POReceiptLine.InvtMult"/>
		[PXDBShort(BqlField = typeof(POReceiptLine.invtMult))]
		[PXDefault()]
		[PXUIField(DisplayName = "Inventory Multiplier", Enabled = false)]
		public virtual Int16? InvtMult
		{
			get;
			set;
		}
		#endregion
		#region IsUnderCorrection
		/// <inheritdoc cref="IsUnderCorrection"/>
		public abstract class isUnderCorrection : PX.Data.BQL.BqlBool.Field<isUnderCorrection> { }

		/// <inheritdoc cref="POReceipt.IsUnderCorrection"/>
		[PXDBBool(BqlField = typeof(POReceipt.isUnderCorrection))]
		[PXDefault(false)]
		[PXUIField(Enabled = false)]
		public virtual bool? IsUnderCorrection
		{
			get;
			set;
		}
		#endregion
		#region Canceled
		/// <inheritdoc cref="Canceled"/>
		public abstract class canceled : PX.Data.BQL.BqlBool.Field<canceled> { }

		/// <inheritdoc cref="POReceipt.Canceled"/>
		[PXDBBool(BqlField = typeof(POReceipt.canceled))]
		[PXDefault(false)]
		[PXUIField(Enabled = false)]
		public virtual bool? Canceled
		{
			get;
			set;
		}
		#endregion
	}
}
