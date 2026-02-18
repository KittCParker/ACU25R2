using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AR
{
	/// <inheritdoc cref="ARInvoice"/>
	public sealed class ARInvoiceVATRecognitionOnPrepayments : PXCacheExtension<ARInvoice>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAR>();
		}

		#region CuryPrepaymentAmt
		public abstract class curyPrepaymentAmt : PX.Data.BQL.BqlBool.Field<curyPrepaymentAmt> { }

		/// <summary>
		/// Part of the Sales Order amount on which a PPI document is creating.
		/// </summary>
		[PXDecimal]
		public decimal? CuryPrepaymentAmt { get; set; }
			#endregion
	}
}
