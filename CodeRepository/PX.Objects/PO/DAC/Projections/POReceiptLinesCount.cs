using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.Common.Attributes;

namespace PX.Objects.PO
{
	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<POReceiptLine>
		.Where<
			POReceiptLine.lineType.IsNotIn<POLineType.service, POLineType.freight>>
		.AggregateTo<
			GroupBy<POReceiptLine.receiptType,
			GroupBy<POReceiptLine.receiptNbr>>>))]
	public class POReceiptLinesCount: PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<POReceiptLinesCount>.By<receiptType, receiptNbr>
		{
			public static POReceiptLinesCount Find(PXGraph graph, string receiptType, string receiptNbr, PKFindOptions options = PKFindOptions.None) => FindBy(graph, receiptType, receiptNbr, options);
		}
		public static class FK
		{
			public class Receipt : POReceipt.PK.ForeignKeyOf<POReceiptLinesCount>.By<receiptType, receiptNbr> { }
		}
		#endregion

		#region ReceiptType
		[PXDBString(POReceiptLine.receiptType.Length, IsFixed = true, IsKey = true, BqlField = typeof(POReceiptLine.receiptType))]
		public virtual string ReceiptType { get; set; }
		public abstract class receiptType : BqlString.Field<receiptType> { }
		#endregion

		#region ReceiptNbr
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = "", BqlField = typeof(POReceiptLine.receiptNbr))]
		public virtual string ReceiptNbr { get; set; }
		public abstract class receiptNbr : BqlString.Field<receiptNbr> { }
		#endregion

		#region LinesCount
		[PXDBCount]
		public virtual int? LinesCount { get; set; }
		public abstract class linesCount : BqlInt.Field<linesCount> { }
		#endregion
	}
}
