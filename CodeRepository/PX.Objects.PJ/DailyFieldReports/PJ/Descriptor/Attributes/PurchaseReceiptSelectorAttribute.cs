using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Objects.PJ.DailyFieldReports.PJ.GraphExtensions;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.PO;

namespace PX.Objects.PJ.DailyFieldReports.PJ.Descriptor.Attributes
{
    public sealed class PurchaseReceiptSelectorAttribute : PXCustomSelectorAttribute
    {
        public PurchaseReceiptSelectorAttribute()
            : base(typeof(POReceipt.receiptNbr),
				typeof(POReceipt.receiptType),
				typeof(POReceipt.receiptNbr),
                typeof(POReceipt.status),
                typeof(POReceipt.receiptType),
                typeof(POReceipt.vendorID),
                typeof(POReceipt.vendorLocationID),
                typeof(POReceipt.receiptDate),
                typeof(POReceipt.orderQty))
        {
        }

        public IEnumerable GetRecords()
        {
            var linkedPurchaseReceiptNumbers = _Graph.GetExtension<DailyFieldReportEntryPurchaseReceiptExtension>()
                .PurchaseReceipts.SelectMain().Select(pr => pr.PurchaseReceiptId);
            return GetPurchaseReceipts().Where(pr => pr.ReceiptNbr.IsNotIn(linkedPurchaseReceiptNumbers));
        }

        private IEnumerable<POReceipt> GetPurchaseReceipts()
        {
            return SelectFrom<POReceipt>
                .LeftJoin<POReceiptLine>
                    .On<POReceiptLine.FK.Receipt>
                .Where<POReceiptLine.projectID.IsEqual<DailyFieldReport.projectId.FromCurrent>>
                .AggregateTo<
					GroupBy<POReceipt.receiptType,
					GroupBy<POReceipt.receiptNbr>>>
                .View.Select(_Graph).FirstTableItems;
        }
    }
}
