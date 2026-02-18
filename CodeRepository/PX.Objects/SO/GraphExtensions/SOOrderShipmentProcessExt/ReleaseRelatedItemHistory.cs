using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN.RelatedItems;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.SO.GraphExtensions.SOOrderShipmentProcessExt
{
    public class ReleaseRelatedItemHistory: ReleaseRelatedItemHistory<SOOrderShipmentProcess>
    {
        public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.relatedItems>();

        /// Overrides <seealso cref="SOOrderShipmentProcess.OnInvoiceReleased(ARRegister, List{PXResult{SOOrderShipment, SOOrder}})"/>
        [PXOverride]
        public void OnInvoiceReleased(ARRegister ardoc, List<PXResult<SOOrderShipment, SOOrder>> orderShipments,
            Action<ARRegister, List<PXResult<SOOrderShipment, SOOrder>>> base_OnInvoiceReleased)
        {
            base_OnInvoiceReleased(ardoc, orderShipments);

            if (PXAccess.FeatureInstalled<FeaturesSet.advancedSOInvoices>())
                ReleaseRelatedItemHistoryFromInvoice(ardoc);

            if (orderShipments.Any())
                ReleaseRelatedItemHistoryFromOrder(ardoc);

            if (Base.IsDirty)
                Base.Save.Press();
        }
    }
}
