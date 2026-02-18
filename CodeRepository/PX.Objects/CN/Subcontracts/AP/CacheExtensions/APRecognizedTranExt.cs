using PX.Data;
using PX.Data.BQL;
using PX.Objects.AP.InvoiceRecognition.DAC;
using PX.Objects.CS;
using PX.Objects.PO;
using Messages = PX.Objects.CN.Subcontracts.AP.Descriptor.Messages;

namespace PX.Objects.CN.Subcontracts.AP.CacheExtensions
{
	///<inheritdoc cref="APRecognizedTran"/>
	public sealed class APRecognizedTranExt : PXCacheExtension<APRecognizedTran>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.construction>()
			   && PXAccess.FeatureInstalled<FeaturesSet.projectRelatedDocumentsRecognition>();

		/// <summary>
		/// The recognized subcontract number.
		/// </summary>
		[PXString(15, IsUnicode = true)]
		[PXUIField(DisplayName = Messages.Subcontract.SubcontractNumber, Enabled = false)]
		public string RecognizedSubcontractNumber =>
			Base.POOrderType == POOrderType.RegularSubcontract
				? Base.RecognizedPONumber
				: null;
		public abstract class recognizedSubcontractNumber : BqlString.Field<recognizedSubcontractNumber> { }

		/// <summary>
		/// The position of the subcontract number in the recognized document. The position is in JSON format.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Subcontract Number (JSON)", Enabled = false, Visible = false)]
		public string SubcontractNumberJson =>
			Base.POOrderType == POOrderType.RegularSubcontract
				? Base.PONumberJson
				: null;
		public abstract class subcontractNumberJson : BqlString.Field<subcontractNumberJson> { }

		/// <summary>
		/// The number of the recognized subcontract line.
		/// </summary>
		[PXInt]
		[PXUIField(DisplayName = Messages.Subcontract.SubcontractLine, Visible = false)]
		public int? RecognizedSubcontractLineNbr =>
			Base.POOrderType == POOrderType.RegularSubcontract
				? Base.POLineNbr
				: null;
		public abstract class recognizedSubcontractLineNbr : BqlInt.Field<recognizedSubcontractLineNbr> { }
	}
}
