using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.AP
{
	/// <exclude/>
	public sealed class APDocumentResultVATRecognitionOnPrepayments : PXCacheExtension<APDocumentEnq.APDocumentResult>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.vATRecognitionOnPrepaymentsAP>();
		}

		#region APAccountID
		/// <inheritdoc cref="APRegister.APAccountID"/>
		public abstract class aPAccountID : PX.Data.BQL.BqlInt.Field<aPAccountID> { }

		// Acuminator disable once PX1095 NoUnboundTypeAttributeWithPXDBCalced [Type field define with Account attribue]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[Account(typeof(APRegister.branchID), IsDBField = false, DisplayName = "AP Account",
			BqlTable = typeof(APRegister))]
		[PXDBCalced(typeof(
			Switch<Case<Where<APRegister.docType.IsEqual<APDocType.prepaymentInvoice>>,
					APRegister.prepaymentAccountID>,
				APRegister.aPAccountID>), typeof(int?))]
		public int? APAccountID { get; set; }
		#endregion
		#region APSubID
		/// <inheritdoc cref="APRegister.APSubID"/>
		public abstract class aRSubID : PX.Data.BQL.BqlInt.Field<aRSubID> { }

		// Acuminator disable once PX1095 NoUnboundTypeAttributeWithPXDBCalced [Type field define with SubAccount attribue]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[SubAccount(typeof(aPAccountID), IsDBField = false, DescriptionField = typeof(Sub.description), DisplayName = "AP Subaccount",
			BqlTable = typeof(APRegister))]
		[PXDBCalced(typeof(
			Switch<Case<Where<APRegister.docType.IsEqual<APDocType.prepaymentInvoice>>,
					APRegister.prepaymentSubID>,
				APRegister.aPSubID>), typeof(int?))]
		public int? APSubID { get; set; }
		#endregion
	}
}
