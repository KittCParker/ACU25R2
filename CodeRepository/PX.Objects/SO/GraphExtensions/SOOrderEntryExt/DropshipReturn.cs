using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.PO;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	public class DropshipReturn : PXGraphExtension<SOOrderEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.dropShipments>();

		public PXAction<SOOrder> createVendorReturn;
		[PXUIField(DisplayName = "Create Vendor Return", MapEnableRights = PXCacheRights.Select)]
		[PXButton(CommitChanges = true)]
		protected virtual IEnumerable CreateVendorReturn(PXAdapter adapter)
		{
			List<SOOrder> list = adapter.Get<SOOrder>().ToList();
			Base.Save.Press();
			var currentDoc = Base.Document.Current;

			PXLongOperation.StartOperation(Base, () =>
			{
				var receiptGraph = PXGraph.CreateInstance<POReceiptEntry>();
				var dropshipReturnExt = receiptGraph.FindImplementation<PO.GraphExtensions.POReceiptEntryExt.DropshipReturn>();
				var receiptList = new DocumentList<POReceipt>(receiptGraph);

				dropshipReturnExt.CreatePOReturn(currentDoc, receiptList);

				if (receiptList.Count == 0)
				{
					throw new PXException(PO.Messages.NoLinesForVendorReturn);
				}
			});

			return list;
		}
	}
}
