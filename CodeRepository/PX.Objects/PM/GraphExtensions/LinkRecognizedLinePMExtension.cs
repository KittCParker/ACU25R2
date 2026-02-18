using PX.Data;
using PX.Objects.AP;
using PX.Objects.AP.InvoiceRecognition;
using PX.Objects.AP.InvoiceRecognition.DAC;
using PX.Objects.CS;
using PX.Objects.PO;
using PX.Objects.GL;

namespace PX.Objects.PM
{
	public class LinkRecognizedLinePMExtension : PXGraphExtension<LinkRecognizedLineExtension, APInvoiceRecognitionEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		protected virtual void _(Events.RowSelected<APRecognizedInvoice> e)
		{
			if (e.Row == null) return;

			var isVisible = IsIntegratedWithAP();
			var isCostCodesInstalled = PXAccess.FeatureInstalled<FeaturesSet.costCodes>();

			PXUIFieldAttribute.SetVisible<APTran.projectID>(Base.Transactions.Cache, null, isVisible);
			PXUIFieldAttribute.SetVisibility<APTran.projectID>(Base.Transactions.Cache, null,
				isVisible ? PXUIVisibility.Visible : PXUIVisibility.Invisible);
			PXUIFieldAttribute.SetVisible<APTran.taskID>(Base.Transactions.Cache, null, isVisible);
			PXUIFieldAttribute.SetVisibility<APTran.taskID>(Base.Transactions.Cache, null,
				isVisible ? PXUIVisibility.Visible : PXUIVisibility.Invisible);
			PXUIFieldAttribute.SetVisible<APTran.pOLineNbr>(Base.Transactions.Cache, null, isVisible);
			PXUIFieldAttribute.SetVisibility<APTran.pOLineNbr>(Base.Transactions.Cache, null,
				isVisible ? PXUIVisibility.Visible : PXUIVisibility.Invisible);
			PXUIFieldAttribute.SetVisible<APTran.costCodeID>(Base.Transactions.Cache, null,
				isVisible && isCostCodesInstalled);
			PXUIFieldAttribute.SetVisibility<APTran.costCodeID>(Base.Transactions.Cache, null,
				isVisible && isCostCodesInstalled ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<POReceiptLineS.projectID>(Base1.linkLineReceiptTran.Cache, null, isVisible);
			PXUIFieldAttribute.SetVisible<POReceiptLineS.taskID>(Base1.linkLineReceiptTran.Cache, null, isVisible);
			PXUIFieldAttribute.SetVisible<POReceiptLineS.costCodeID>(Base1.linkLineReceiptTran.Cache, null,
				isVisible && isCostCodesInstalled);

			PXUIFieldAttribute.SetVisible<POLineS.projectID>(Base1.linkLineOrderTran.Cache, null, isVisible);
			PXUIFieldAttribute.SetVisible<POLineS.taskID>(Base1.linkLineOrderTran.Cache, null, isVisible);
			PXUIFieldAttribute.SetVisible<POLineS.costCodeID>(Base1.linkLineOrderTran.Cache, null,
				isVisible && isCostCodesInstalled);
		}

		public delegate APRecognizedTran ClearAPTranReferencesDelegate(APRecognizedTran apTran);
		/// Overrides <seealso cref="LinkRecognizedLineExtension.ClearAPTranReferences(APRecognizedTran)"/>
		[PXOverride]
		public APRecognizedTran ClearAPTranReferences(APRecognizedTran apTran,
			ClearAPTranReferencesDelegate base_ClearAPTranReferences) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			apTran = base_ClearAPTranReferences(apTran);
			if (IsIntegratedWithAP())
				apTran.ProjectID = ProjectDefaultAttribute.NonProject();
			return apTran;
		}

		protected virtual bool IsIntegratedWithAP() => ProjectAttribute.IsPMVisible(BatchModule.AP)
			&& PXAccess.FeatureInstalled<FeaturesSet.projectRelatedDocumentsRecognition>();
	}
}
