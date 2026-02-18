using PX.Data;
using PX.Data.BQL;
using PX.Objects.AP.InvoiceRecognition.DAC;
using PX.Objects.CS;

namespace PX.Objects.PM.CacheExtensions
{
	///<inheritdoc cref="APRecognizedTran"/>
	public sealed class APRecognizedTranExt : PXCacheExtension<APRecognizedTran>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectRelatedDocumentsRecognition>();

		/// <summary>
		/// The number of the line of a recognized purchase order.
		/// </summary>
		[PXInt]
		[PXUIField(DisplayName = "PO Line", Enabled = false, IsReadOnly = true, Visible = false)]
		public int? RecognizedPOLineNbr => Base.POLineNbr;
		public abstract class recognizedPOLineNbr : BqlInt.Field<recognizedPOLineNbr> { }
	}
}
