using System;
using System.Linq;
using PX.Data;
using PX.Data.EP;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AP;
using PX.Objects.AP.MigrationMode;
using PX.Objects.Common.Attributes;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.CM.Extensions;

namespace PX.Objects.PO.DAC.Projections
{
	/// <exclude/>
	[PXProjection(typeof(Select5<POLine,
		InnerJoin<APTranSigned,
			On<APTranSigned.pOOrderType, Equal<POLine.orderType>,
				And<APTranSigned.pONbr, Equal<POLine.orderNbr>,
				And<APTranSigned.pOLineNbr, Equal<POLine.lineNbr>>>>,
		InnerJoin<APRegister, On<APRegister.docType, Equal<APTranSigned.tranType>, And<APRegister.refNbr, Equal<APTranSigned.refNbr>>>>>,
		Where<APTranSigned.tranType, NotEqual<APDocType.prepayment>>,
		Aggregate<
			GroupBy<POLine.pOType,
			GroupBy<POLine.pONbr,
			GroupBy<APRegister.docType,
			GroupBy<APRegister.refNbr,
			Sum<APTranSigned.signedBaseQty,
			Sum<APTranSigned.signedCuryTranAmt,
			Sum<APTranSigned.signedCuryRetainageAmt,
			Sum<APTranSigned.pOPPVAmt>>>>>>>>>>), Persistent = false)]
	[Serializable]
	[PXCacheName(Messages.POOrderAPDoc)]
	public partial class POBlanketOrderAPDoc : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<POOrderAPDoc>.By<docType, refNbr, pOType, pONbr>
		{
			public static POOrderAPDoc Find(PXGraph graph, string docType, string refNbr, string pOType, string pONbr, PKFindOptions options = PKFindOptions.None) => FindBy(graph, docType, refNbr, pOType, pONbr, options);
		}
		public static class FK
		{
			public class APInvoice : AP.APInvoice.PK.ForeignKeyOf<POOrderAPDoc>.By<docType, refNbr> { }
			public class Order : POOrder.PK.ForeignKeyOf<POOrderAPDoc>.By<pOType, pONbr> { }
			public class Currency : CM.Currency.PK.ForeignKeyOf<POOrderAPDoc>.By<curyID> { }
		}
		#endregion

		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

		/// <summary>
		/// Type of the document.
		/// </summary>
		/// <value>
		/// Possible values are: "INV" - Invoice, "ACR" - Credit Adjustment, "ADR" - Debit Adjustment, 
		/// "CHK" - Payment, "VCK" - Voided Payment, "PPM" - Prepayment, "REF" - Refund,
		/// "QCK" - Cash Purchase, "VQC" - Voided Cash Purchase.
		/// </value>
		[PXDBString(3, IsKey = true, IsFixed = true, BqlField = typeof(APRegister.docType))]
		[APDocType.List()]
		[PXUIField(DisplayName = "Type", Visibility = PXUIVisibility.SelectorVisible, Enabled = true)]
		public virtual String DocType
		{
			get;
			set;
		}
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		/// <summary>
		/// Reference number of the document.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = "", BqlField = typeof(APRegister.refNbr))]
		[PXUIField(DisplayName = "Reference Nbr.", Visibility = PXUIVisibility.SelectorVisible, TabOrder = 1)]
		[PXSelector(typeof(Search<APRegister.refNbr, Where<APRegister.docType, Equal<Optional<docType>>>>), Filterable = true)]
		public virtual String RefNbr
		{
			get;
			set;
		}
		#endregion

		#region POType
		public abstract class pOType : PX.Data.BQL.BqlString.Field<pOType> { }

		[PXDBString(2, IsFixed = true, IsKey = true, BqlField = typeof(POLine.pOType))]
		[POOrderType.List()]
		[PXUIField(DisplayName = "PO Type", Enabled = false, IsReadOnly = true)]
		public virtual String POType
		{
			get;
			set;
		}
		#endregion

		#region PONbr
		public abstract class pONbr : PX.Data.BQL.BqlString.Field<pONbr> { }

		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(POLine.pONbr))]
		[PXUIField(DisplayName = "PO Number", Enabled = false, IsReadOnly = true)]
		[PXSelector(typeof(Search<POOrder.orderNbr, Where<POOrder.orderType, Equal<Optional<pOType>>>>))]
		public virtual String PONbr
		{
			get;
			set;
		}
		#endregion

		#region DocDate
		public abstract class docDate : PX.Data.BQL.BqlDateTime.Field<docDate> { }

		/// <summary>
		/// Date of the document.
		/// </summary>
		[PXDBDate(BqlField = typeof(APRegister.docDate))]
		[PXUIField(DisplayName = "Date", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual DateTime? DocDate
		{
			get;
			set;
		}
		#endregion

		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <summary>
		/// Status of the document. The field is calculated based on the values of status flag. It can't be changed directly.
		/// The fields tht determine status of a document are: <see cref="Hold"/>, <see cref="Released"/>, <see cref="Voided"/>, 
		/// <see cref="Scheduled"/>, <see cref="Prebooked"/>, <see cref="Printed"/>, <see cref="Approved"/>, <see cref="Rejected"/>.
		/// </summary>
		/// <value>
		/// Possible values are: 
		/// <c>"H"</c> - Hold, <c>"B"</c> - Balanced, <c>"V"</c> - Voided, <c>"S"</c> - Scheduled, 
		/// <c>"N"</c> - Open, <c>"C"</c> - Closed, <c>"P"</c> - Printed, <c>"K"</c> - Prebooked,
		/// <c>"E"</c> - Pending Approval, <c>"R"</c> - Rejected, <c>"Z"</c> - Reserved.
		/// Defaults to Hold.
		/// </value>
		[PXDBString(1, IsFixed = true, BqlField = typeof(APRegister.status))]
		[PXUIField(DisplayName = "Status", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		[APDocStatus.List]
		public virtual string Status
		{
			get;
			set;
		}
		#endregion

		#region TotalQty
		public abstract class totalQty : PX.Data.BQL.BqlDecimal.Field<totalQty> { }

		[PXDBQuantity(BqlField = typeof(APTranSigned.signedBaseQty))]
		[PXUIField(DisplayName = "Billed Qty.", Enabled = false)]
		public virtual Decimal? TotalQty
		{
			get;
			set;
		}
		#endregion

		#region TotalTranAmt
		public abstract class totalTranAmt : PX.Data.BQL.BqlDecimal.Field<totalTranAmt> { }

		[PXDBBaseCury(BqlField = typeof(APTranSigned.signedCuryTranAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? TotalTranAmt
		{
			get;
			set;
		}
		#endregion

		#region TotalRetainageAmt
		public abstract class totalRetainageAmt : PX.Data.BQL.BqlDecimal.Field<totalRetainageAmt> { }

		[PXDBBaseCury(BqlField = typeof(APTranSigned.signedCuryRetainageAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual Decimal? TotalRetainageAmt
		{
			get;
			set;
		}
		#endregion

		#region TotalAmt
		public abstract class totalAmt : PX.Data.BQL.BqlDecimal.Field<totalAmt> { }

		/// <summary>
		/// Billed Amount of the item or service associated with the line.
		/// (Presented in the base currency of the company, see <see cref="Company.BaseCuryID"/>)
		/// </summary>
		[PXBaseCury]
		[PXFormula(typeof(Add<totalTranAmt, totalRetainageAmt>))]
		[PXUIField(DisplayName = "Billed Amt.")]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual Decimal? TotalAmt
		{
			get;
			set;
		}
		#endregion

		#region TotalPPVAmt
		public abstract class totalPPVAmt : PX.Data.BQL.BqlDecimal.Field<totalPPVAmt> { }

		/// <summary>
		/// Purchase price variance amount associated with the line.
		/// (Presented in the base currency of the company, see <see cref="Company.BaseCuryID"/>)
		/// </summary>
		/// <seealso cref="PX.Objects.PO.POReceiptLine.BillPPVAmt"/>
		[PXDBBaseCury(BqlField = typeof(APTranSigned.pOPPVAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "PPV Amt")]
		public virtual Decimal? TotalPPVAmt
		{
			get;
			set;
		}
		#endregion

		#region CuryID
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		/// <summary>
		/// Code of the <see cref="PX.Objects.CM.Currency">Currency</see> of the document.
		/// </summary>
		/// <value>
		/// Defaults to the <see cref="Company.BaseCuryID">company's base currency</see>.
		/// </value>
		[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL", BqlField = typeof(APRegister.curyID))]
		[PXUIField(DisplayName = "Currency", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String CuryID
		{
			get;
			set;
		}
		#endregion

		#region StatusText
		public abstract class statusText : PX.Data.BQL.BqlString.Field<statusText> { }

		[PXString]
		public virtual String StatusText
		{
			get;
			set;
		}
		#endregion
	}
}
