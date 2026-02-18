using PX.Data;
using PX.Objects.AR;
using PX.Objects.AR.CCPaymentProcessing.Common;
using PX.Objects.AR.GraphExtensions;
using System.Collections;
using System.Linq;

namespace PX.Commerce.Shopify.ShopifyPayments.Extensions
{
	public class ARPaymentEntry_PaymentTransaction_Extension : PXGraphExtension<ARPaymentEntryImportTransaction, ARPaymentEntryPaymentTransaction, ARPaymentEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<PX.Objects.CS.FeaturesSet.integratedCardProcessing>();

		#region Overrides
		public delegate ICCPayment GetPaymentDocDelegate(ARPayment doc);

		/// Overrides <seealso cref="PX.Objects.Extensions.PaymentTransaction.PaymentTransactionGraph{TGraph, TPrimary}.GetPaymentDoc(TPrimary)"/>
		[PXOverride]
		public ICCPayment GetPaymentDoc(ARPayment doc,
			GetPaymentDocDelegate base_GetPaymentDoc) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			ICCPayment pDoc = base_GetPaymentDoc(doc);

			if (pDoc == null)
			{
				return pDoc;
			}

			SavePaymentKeysForPluginMethod(pDoc.DocType, pDoc.RefNbr);

			return pDoc;
		}

		public delegate IEnumerable VoidCardPaymentDelegate(PXAdapter adapter);

		/// Overrides <seealso cref="ARPaymentEntryImportTransaction.VoidCardPayment(PXAdapter)"/>
		[PXOverride]
		public IEnumerable VoidCardPayment(PXAdapter adapter,
			VoidCardPaymentDelegate base_VoidCardPayment) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			ARPayment payment = adapter.Get<ARPayment>().FirstOrDefault();

			if (payment == null || Base.IsContractBasedAPI == false)
            {
				return base_VoidCardPayment(adapter);
			}

			SavePaymentKeysForPluginMethod(payment.DocType, payment.RefNbr);

			return base_VoidCardPayment(adapter);
		}

		public delegate bool RunPendingOperationsDelegate(ARPayment doc);

		/// Overrides <seealso cref="PX.Objects.Extensions.PaymentTransaction.PaymentTransactionGraph{TGraph, TPrimary}.RunPendingOperations(TPrimary)"/>
		[PXOverride]
		public bool RunPendingOperations(ARPayment doc,
			RunPendingOperationsDelegate base_RunPendingOperations) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (doc == null)
			{
				return base_RunPendingOperations(doc);
			}

			SavePaymentKeysForPluginMethod(doc.DocType, doc.RefNbr);

			return base_RunPendingOperations(doc);
		}
		#endregion

		#region Methods
		public virtual void SavePaymentKeysForPluginMethod(string docType, string refNbr)
        {
			var selProcCenter = Base1.SelectedProcessingCenter;

			if (selProcCenter != null
				&& ExtensionHelper.IsShopifyPaymentsPlugin(Base, selProcCenter) == true)
			{
				// This is to save the payment document reference in a slot.
				// The reference will be used in the plugin method.
				SlotARPaymentKeys.SaveKeys(docType, refNbr);
			}
		}
		#endregion
	}
}
