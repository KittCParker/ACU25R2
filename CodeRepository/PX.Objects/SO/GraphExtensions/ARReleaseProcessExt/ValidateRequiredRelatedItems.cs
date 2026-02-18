using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.DR;
using PX.Objects.GL;
using PX.Objects.IN.RelatedItems;
using PX.Objects.TX;

namespace PX.Objects.SO.GraphExtensions.ARReleaseProcessExt
{
    public class ValidateRequiredRelatedItems : ValidateRequiredRelatedItems<ARReleaseProcess, SOInvoice, ARTran>
    {
        public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.relatedItems>() && PXAccess.FeatureInstalled<FeaturesSet.advancedSOInvoices>();

        public delegate void ReleaseInvoiceTransactionPostProcessingHandler(JournalEntry je, ARInvoice ardoc, PXResult<ARTran, ARTax, Tax, DRDeferredCode, SOOrderType, ARTaxTran> r, GLTran tran);

        /// Overrides <seealso cref="ARReleaseProcess.ReleaseInvoiceTransactionPostProcessing(JournalEntry, ARInvoice, PXResult{ARTran, ARTax, Tax, DRDeferredCode, SOOrderType, ARTaxTran}, GLTran)"/>
        [PXOverride]
        public void ReleaseInvoiceTransactionPostProcessing(
            JournalEntry je,
            ARInvoice ardoc, 
            PXResult<ARTran, ARTax, TX.Tax, DRDeferredCode, SOOrderType, ARTaxTran> r, 
            GLTran tran,
            ReleaseInvoiceTransactionPostProcessingHandler base_ReleaseInvoiceTransactionPostProcessing) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
            if (ardoc.OrigModule == BatchModule.SO)
            {
                if (!Validate(r))
                    return;
            }

            base_ReleaseInvoiceTransactionPostProcessing(je, ardoc, r, tran);
        }

        public override void ThrowError()
        {
            if (IsMassProcessing)
                throw new PXException(IN.RelatedItems.Messages.InvoiceCannotBeReleasedOnProcessingScreen);
            throw new PXException(IN.RelatedItems.Messages.InvoiceCannotBeReleased);
        }
    }
}
