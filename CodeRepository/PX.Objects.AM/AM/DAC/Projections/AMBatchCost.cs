#nullable enable
using System;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;

namespace PX.Objects.AM
{
	/// <summary>
	/// Manufacturing AM Batch cost projection of <see cref="AMBatch"/> for cost transaction data.
	/// </summary>
	[PXCacheName("AM Batch Cost")]
	[PXProjection(typeof(Select<AMBatch, Where<AMBatch.docType, Equal<AMDocType.prodCost>>>), Persistent = true)]
	public class AMBatchCost : PXBqlTable, IBqlTable
	{
		#region BranchID
		/// <inheritdoc cref="AMBatch.BranchID"/>
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		/// <inheritdoc cref="AMBatch.BranchID"/>
		[Branch(BqlField = typeof(AMBatch.branchID))]
		public virtual Int32? BranchID { get; set; }
		#endregion
		#region DocType
		/// <inheritdoc cref="AMBatch.DocType"/>
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

		/// <inheritdoc cref="AMBatch.DocType"/>
		[PXDBString(1, IsKey = true, IsFixed = true, BqlField = typeof(AMBatch.docType))]
		[PXDefault(AMDocType.ProdCost)]
		[AMDocType.List]
		[PXUIField(DisplayName = "Document Type", Enabled = false)]
		public virtual String? DocType { get; set; }
		#endregion
		#region BatNbr
		/// <inheritdoc cref="AMBatch.BatNbr"/>
		public abstract class batNbr : PX.Data.BQL.BqlString.Field<batNbr> { }

		/// <inheritdoc cref="AMBatch.BatNbr"/>
		[PXDBString(15, IsKey = true, IsUnicode = true, BqlField = typeof(AMBatch.batNbr))]
		[PXUIField(DisplayName = "Batch Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		[AutoNumber(typeof(AMPSetup.prodCostNumberingID), typeof(AMBatchCost.tranDate))]
		public virtual String? BatNbr { get; set; }
		#endregion
		#region FinPeriodID
		/// <inheritdoc cref="AMBatch.FinPeriodID"/>
		public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

		/// <inheritdoc cref="AMBatch.FinPeriodID"/>
		[PXDBString(6, IsFixed = true, BqlField = typeof(AMBatch.finPeriodID))]
		[PXUIField(DisplayName = "Post Period", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
		public virtual String? FinPeriodID { get; set; }
		#endregion
		#region Status
		/// <inheritdoc cref="AMBatch.Status"/>
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <inheritdoc cref="AMBatch.Status"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMBatch.status))]
		[PXDefault(DocStatus.Hold)]
		[PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		[DocStatus.List]
		public virtual String? Status { get; set; }
		#endregion
		#region Hold
		/// <inheritdoc cref="AMBatch.Hold"/>
		public abstract class hold : PX.Data.BQL.BqlBool.Field<hold> { }

		/// <inheritdoc cref="AMBatch.Hold"/>
		[PXDBBool(BqlField = typeof(AMBatch.hold))]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Hold")]
		public virtual Boolean? Hold { get; set; }
		#endregion
		#region ControlAmount
		/// <inheritdoc cref="AMBatch.ControlAmount"/>
		public abstract class controlAmount : PX.Data.BQL.BqlDecimal.Field<controlAmount> { }

		/// <inheritdoc cref="AMBatch.ControlAmount"/>
		[PXDBBaseCury(BqlField = typeof(AMBatch.controlAmount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Control Amount")]
		public virtual Decimal? ControlAmount { get; set; }
		#endregion
		#region ControlQty
		/// <inheritdoc cref="AMBatch.ControlQty"/>
		public abstract class controlQty : PX.Data.BQL.BqlDecimal.Field<controlQty> { }

		/// <inheritdoc cref="AMBatch.ControlQty"/>
		[PXDBQuantity(BqlField = typeof(AMBatch.controlQty))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Control Qty.")]
		public virtual Decimal? ControlQty { get; set; }
		#endregion
		#region ControlCost
		/// <inheritdoc cref="AMBatch.ControlCost"/>
		public abstract class controlCost : PX.Data.BQL.BqlDecimal.Field<controlCost> { }

		/// <inheritdoc cref="AMBatch.ControlCost"/>
		[PXDBBaseCury(BqlField = typeof(AMBatch.controlCost))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Control Cost")]
		public virtual Decimal? ControlCost { get; set; }
		#endregion
		#region TranDate
		/// <inheritdoc cref="AMBatch.TranDate"/>
		public abstract class tranDate : PX.Data.BQL.BqlDateTime.Field<tranDate> { }

		/// <inheritdoc cref="AMBatch.TranDate"/>
		[PXDBDate(BqlField = typeof(AMBatch.tranDate))]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Date", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual DateTime? TranDate { get; set; }
		#endregion
		#region NoteID
		/// <inheritdoc cref="AMBatch.NoteID"/>
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		/// <inheritdoc cref="AMBatch.NoteID"/>
		[PXNote(DescriptionField = typeof(AMBatchCost.batNbr), BqlField = typeof(AMBatch.noteID))]
		public virtual Guid? NoteID { get; set; }
		#endregion
		#region OrigBatNbr
		/// <inheritdoc cref="AMBatch.OrigBatNbr"/>
		public abstract class origBatNbr : PX.Data.BQL.BqlString.Field<origBatNbr> { }

		/// <inheritdoc cref="AMBatch.OrigBatNbr"/>
		[PXDBString(15, IsUnicode = true, BqlField = typeof(AMBatch.origBatNbr))]
		[PXUIField(DisplayName = "Orig Batch Nbr", Visibility = PXUIVisibility.Visible, Enabled = false)]
		public virtual String? OrigBatNbr { get; set; }
		#endregion
		#region OrigDocType
		/// <inheritdoc cref="AMBatch.OrigDocType"/>
		public abstract class origDocType : PX.Data.BQL.BqlString.Field<origDocType> { }

		/// <inheritdoc cref="AMBatch.OrigDocType"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(AMBatch.origDocType))]
		[PXUIField(DisplayName = "Orig Doc Type", Visible = true, Enabled = false)]
		public virtual String? OrigDocType { get; set; }
		#endregion
		#region TranPeriodID
		/// <inheritdoc cref="AMBatch.TranPeriodID"/>
		public abstract class tranPeriodID : PX.Data.BQL.BqlString.Field<tranPeriodID> { }

		/// <inheritdoc cref="AMBatch.TranPeriodID"/>
		[PXDBString(6, IsFixed = true, BqlField = typeof(AMBatch.tranPeriodID))]
		[PXDefault(MapErrorTo = typeof(AMBatch.tranDate))]
		public virtual String? TranPeriodID { get; set; }
		#endregion
		#region Released
		/// <inheritdoc cref="AMBatch.Released"/>
		public abstract class released : PX.Data.BQL.BqlBool.Field<released> { }

		/// <inheritdoc cref="AMBatch.Released"/>
		[PXDBBool(BqlField = typeof(AMBatch.released))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Released")]
		public virtual Boolean? Released { get; set; }
		#endregion
		#region TotalAmount
		/// <inheritdoc cref="AMBatch.TotalAmount"/>
		public abstract class totalAmount : PX.Data.BQL.BqlDecimal.Field<totalAmount> { }

		/// <inheritdoc cref="AMBatch.TotalAmount"/>
		[PXDBBaseCury(BqlField = typeof(AMBatch.totalAmount))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Total Amount", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		public virtual Decimal? TotalAmount { get; set; }
		#endregion
		#region TotalQty
		/// <inheritdoc cref="AMBatch.TotalQty"/>
		public abstract class totalQty : PX.Data.BQL.BqlDecimal.Field<totalQty> { }

		/// <inheritdoc cref="AMBatch.TotalQty"/>
		[PXDBQuantity(BqlField = typeof(AMBatch.totalQty))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Total Qty.", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		public virtual Decimal? TotalQty { get; set; }
		#endregion
		#region TotalCost
		/// <inheritdoc cref="AMBatch.TotalCost"/>
		public abstract class totalCost : PX.Data.BQL.BqlDecimal.Field<totalCost> { }

		/// <inheritdoc cref="AMBatch.TotalCost"/>
		[PXDBBaseCury(BqlField = typeof(AMBatch.totalCost))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Total Cost", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		public virtual Decimal? TotalCost { get; set; }
		#endregion
		#region tstamp
		/// <inheritdoc cref="AMBatch.tstamp"/>
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		/// <inheritdoc cref="AMBatch.tstamp"/>
		[PXDBTimestamp(BqlField = typeof(AMBatch.Tstamp))]
		public virtual Byte[]? tstamp { get; set; }
		#endregion
		#region LineCntr
		/// <inheritdoc cref="AMBatch.LineCntr"/>
		public abstract class lineCntr : PX.Data.BQL.BqlInt.Field<lineCntr> { }

		/// <inheritdoc cref="AMBatch.LineCntr"/>
		[PXDBInt(BqlField = typeof(AMBatch.lineCntr))]
		[PXDefault(0)]
		public virtual int? LineCntr { get; set; }
		#endregion
		#region TranDesc
		/// <inheritdoc cref="AMBatch.TranDesc"/>
		public abstract class tranDesc : PX.Data.BQL.BqlString.Field<tranDesc> { }

		/// <inheritdoc cref="AMBatch.TranDesc"/>
		[PXDBString(256, IsUnicode = true, BqlField = typeof(AMBatch.tranDesc))]
		[PXUIField(DisplayName = "Description")]
		public virtual String? TranDesc { get; set; }
		#endregion
		#region CreatedByID

		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		[PXDBCreatedByID(BqlField = typeof(AMBatch.createdByID))]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID

		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		[PXDBCreatedByScreenID(BqlField = typeof(AMBatch.createdByScreenID))]
		public virtual string? CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime

		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		[PXDBCreatedDateTime(BqlField = typeof(AMBatch.createdDateTime))]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID

		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID(BqlField = typeof(AMBatch.lastModifiedByID))]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID

		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		[PXDBLastModifiedByScreenID(BqlField = typeof(AMBatch.lastModifiedByScreenID))]
		public virtual string? LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime(BqlField = typeof(AMBatch.lastModifiedDateTime))]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
	}
}
