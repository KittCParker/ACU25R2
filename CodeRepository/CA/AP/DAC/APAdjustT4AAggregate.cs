using PX.Data;
using PX.Objects.AP;
using System;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.Localizations.CA
{
	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<APAdjust>
			.InnerJoin<APInvoice>
				.On<APAdjust.adjdDocType.IsEqual<APInvoice.docType>
					.And<APAdjust.adjdRefNbr.IsEqual<APInvoice.refNbr>>
					.And<APInvoice.curyOrigDocAmt.IsGreater<decimal0>>>
			.Where<APAdjust.released.IsEqual<False>.And<APInvoice.docType.IsNotEqual<APDocType.debitAdj>>>
		))]
	public class APAdjustT4AAmtToReport: PXBqlTable, IBqlTable
	{
		#region AdjdDocType
		public abstract class adjdDocType : PX.Data.BQL.BqlString.Field<adjdDocType> { }
		[PXDBString(BqlField = typeof(APAdjust.adjdDocType))]
		public string AdjdDocType { get; set; }
		#endregion

		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		[PXDBString(BqlField = typeof(APAdjust.adjgDocType))]
		public string DocType { get; set; }
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		[PXDBString(BqlField = typeof(APAdjust.adjgRefNbr))]
		public String RefNbr { get; set; }
		#endregion

		#region IncludedTaxAmt
		public abstract class includedTaxAmt : PX.Data.BQL.BqlDecimal.Field<includedTaxAmt> { }
		[PXDecimal()]
		[PXDBCalced(typeof(
					curyTaxTotal.Subtract<curyOrigWhTaxAmt>
					.Multiply<
						curyAdjgAmt.Add<curyAdjgWhTaxAmt>
						.Divide<curyOrigDocAmt>>
			),
			typeof(Decimal))]
		public virtual Decimal? IncludedTaxAmt { get; set; }
		#endregion

		#region CuryAdjgAmt
		public abstract class curyAdjgAmt : PX.Data.BQL.BqlDecimal.Field<curyAdjgAmt> { }
		protected Decimal? _CuryAdjgAmt;
		[PXDBDecimal(BqlField = typeof(APAdjust.curyAdjgAmt))]
		public virtual Decimal? CuryAdjgAmt { get; set; }
		#endregion

		#region CuryTaxTotal
		public abstract class curyTaxTotal : PX.Data.BQL.BqlDecimal.Field<curyTaxTotal> { }
		protected Decimal? _CuryTaxTotal;
		[PXDBDecimal(BqlField = typeof(APInvoice.curyTaxTotal))]
		public virtual Decimal? CuryTaxTotal { get; set; }
		#endregion

		#region CuryOrigWhTaxAmt
		public abstract class curyOrigWhTaxAmt : PX.Data.BQL.BqlDecimal.Field<curyOrigWhTaxAmt> { }
		protected Decimal? _CuryOrigWhTaxAmt;
		[PXDBDecimal(BqlField = typeof(APInvoice.curyOrigWhTaxAmt))]
		public virtual Decimal? CuryOrigWhTaxAmt { get; set; }
		#endregion

		#region CuryAdjgWhTaxAmt
		public abstract class curyAdjgWhTaxAmt : PX.Data.BQL.BqlDecimal.Field<curyAdjgWhTaxAmt> { }
		protected Decimal? _CuryAdjgWhTaxAmt;
		[PXDBDecimal(BqlField = typeof(APAdjust.curyAdjgWhTaxAmt))]
		public virtual Decimal? CuryAdjgWhTaxAmt { get; set; }
		#endregion

		#region CuryOrigDocAmt
		public abstract class curyOrigDocAmt : PX.Data.BQL.BqlDecimal.Field<curyOrigDocAmt> { }
		protected Decimal? _CuryOrigDocAmt;
		[PXDBDecimal(BqlField = typeof(APInvoice.curyOrigDocAmt))]
		public virtual Decimal? CuryOrigDocAmt { get; set; }
		#endregion
	}

	[PXHidden]
	[PXProjection(typeof(
	SelectFrom<APAdjust>
		.InnerJoin<APInvoice>
			.On<APAdjust.adjdDocType.IsEqual<APInvoice.docType>
				.And<APAdjust.adjdRefNbr.IsEqual<APInvoice.refNbr>>
				.And<APInvoice.curyOrigDocAmt.IsGreater<decimal0>>>
		.Where<APAdjust.released.IsEqual<True>.And<APInvoice.docType.IsNotEqual<APDocType.debitAdj>>>
	))]
	public class APAdjustT4AAmtToReportBalance : PXBqlTable, IBqlTable
	{
		#region AdjdDocType
		public abstract class adjdDocType : PX.Data.BQL.BqlString.Field<adjdDocType> { }
		[PXDBString(BqlField = typeof(APAdjust.adjdDocType))]
		public string AdjdDocType { get; set; }
		#endregion

		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		[PXDBString(BqlField = typeof(APAdjust.adjgDocType))]
		public string DocType { get; set; }
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		[PXDBString(BqlField = typeof(APAdjust.adjgRefNbr))]
		public String RefNbr { get; set; }
		#endregion

		#region IncludedTaxAmt
		public abstract class includedTaxAmt : PX.Data.BQL.BqlDecimal.Field<includedTaxAmt> { }
		[PXDecimal()]
		[PXDBCalced(typeof(
					curyTaxTotal.Subtract<curyOrigWhTaxAmt>
					.Multiply<
						curyAdjgAmt.Add<curyAdjgWhTaxAmt>
						.Divide<curyOrigDocAmt>>
			),
			typeof(Decimal))]
		public virtual Decimal? IncludedTaxAmt { get; set; }
		#endregion

		#region CuryAdjgAmt
		public abstract class curyAdjgAmt : PX.Data.BQL.BqlDecimal.Field<curyAdjgAmt> { }
		protected Decimal? _CuryAdjgAmt;
		[PXDBDecimal(BqlField = typeof(APAdjust.curyAdjgAmt))]
		public virtual Decimal? CuryAdjgAmt { get; set; }
		#endregion

		#region CuryTaxTotal
		public abstract class curyTaxTotal : PX.Data.BQL.BqlDecimal.Field<curyTaxTotal> { }
		protected Decimal? _CuryTaxTotal;
		[PXDBDecimal(BqlField = typeof(APInvoice.curyTaxTotal))]
		public virtual Decimal? CuryTaxTotal { get; set; }
		#endregion

		#region CuryOrigWhTaxAmt
		public abstract class curyOrigWhTaxAmt : PX.Data.BQL.BqlDecimal.Field<curyOrigWhTaxAmt> { }
		protected Decimal? _CuryOrigWhTaxAmt;
		[PXDBDecimal(BqlField = typeof(APInvoice.curyOrigWhTaxAmt))]
		public virtual Decimal? CuryOrigWhTaxAmt { get; set; }
		#endregion

		#region CuryAdjgWhTaxAmt
		public abstract class curyAdjgWhTaxAmt : PX.Data.BQL.BqlDecimal.Field<curyAdjgWhTaxAmt> { }
		protected Decimal? _CuryAdjgWhTaxAmt;
		[PXDBDecimal(BqlField = typeof(APAdjust.curyAdjgWhTaxAmt))]
		public virtual Decimal? CuryAdjgWhTaxAmt { get; set; }
		#endregion

		#region CuryOrigDocAmt
		public abstract class curyOrigDocAmt : PX.Data.BQL.BqlDecimal.Field<curyOrigDocAmt> { }
		protected Decimal? _CuryOrigDocAmt;
		[PXDBDecimal(BqlField = typeof(APInvoice.curyOrigDocAmt))]
		public virtual Decimal? CuryOrigDocAmt { get; set; }
		#endregion
	}
}
