using System;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class ReleaseContext : PXGraphExtension<POReceiptEntry>
	{
		public static bool IsActive() => true;

		protected Lazy<INReceiptEntry> _receiptEntry;
		protected Lazy<INIssueEntry> _issueEntry;
		protected Lazy<APInvoiceEntry> _invoiceEntry;

		public override void Initialize()
		{
			base.Initialize();

			_receiptEntry = new Lazy<INReceiptEntry>(InitReceiptEntry);
			_issueEntry = new Lazy<INIssueEntry>(InitIssueEntry);
			_invoiceEntry = new Lazy<APInvoiceEntry>(InitAPInvoiceEntry);
		}

		protected virtual INReceiptEntry InitReceiptEntry()
		{
			INReceiptEntry re = PXGraph.CreateInstance<INReceiptEntry>();

			re.Caches[typeof(SiteStatusByCostCenter)] = Base.Caches[typeof(SiteStatusByCostCenter)];
			re.Caches[typeof(LocationStatusByCostCenter)] = Base.Caches[typeof(LocationStatusByCostCenter)];
			re.Caches[typeof(LotSerialStatusByCostCenter)] = Base.Caches[typeof(LotSerialStatusByCostCenter)];
			re.Caches[typeof(SiteLotSerial)] = Base.Caches[typeof(SiteLotSerial)];
			re.Caches[typeof(ItemLotSerial)] = Base.Caches[typeof(ItemLotSerial)];

			re.Views.Caches.Remove(typeof(SiteStatusByCostCenter));
			re.Views.Caches.Remove(typeof(LocationStatusByCostCenter));
			re.Views.Caches.Remove(typeof(LotSerialStatusByCostCenter));
			re.Views.Caches.Remove(typeof(SiteLotSerial));
			re.Views.Caches.Remove(typeof(ItemLotSerial));

			// allow non-stock inventory for IN Transactions
			re.FieldVerifying.AddHandler<INTran.inventoryID>((sender, e) => e.Cancel = true);

			return re;
		}

		protected virtual INIssueEntry InitIssueEntry()
		{
			INIssueEntry ie = PXGraph.CreateInstance<INIssueEntry>();

			ie.Caches[typeof(SiteStatusByCostCenter)] = Base.Caches[typeof(SiteStatusByCostCenter)];
			ie.Caches[typeof(LocationStatusByCostCenter)] = Base.Caches[typeof(LocationStatusByCostCenter)];
			ie.Caches[typeof(LotSerialStatusByCostCenter)] = Base.Caches[typeof(LotSerialStatusByCostCenter)];
			ie.Caches[typeof(SiteLotSerial)] = Base.Caches[typeof(SiteLotSerial)];
			ie.Caches[typeof(ItemLotSerial)] = Base.Caches[typeof(ItemLotSerial)];

			ie.Views.Caches.Remove(typeof(SiteStatusByCostCenter));
			ie.Views.Caches.Remove(typeof(LocationStatusByCostCenter));
			ie.Views.Caches.Remove(typeof(LotSerialStatusByCostCenter));
			ie.Views.Caches.Remove(typeof(SiteLotSerial));
			ie.Views.Caches.Remove(typeof(ItemLotSerial));

			ie.FieldDefaulting.AddHandler<SiteStatusByCostCenter.negAvailQty>((sender, e) =>
			{
				INItemClass itemclass = INItemClass.PK.Find(sender.Graph, ((SiteStatusByCostCenter)e.Row)?.ItemClassID);
				e.NewValue = itemclass?.NegQty == true;
				e.Cancel = true;
			});

			// allow non-stock inventory for IN Transactions
			ie.FieldVerifying.AddHandler<INTran.inventoryID>((sender, e) => e.Cancel = true);

			return ie;
		}

		public virtual INRegisterEntryBase GetCleanINRegisterEntryWithInsertedHeader(POReceipt doc, bool isCancellation = false)
		{
			bool isCorrection = doc.ReceiptType == POReceiptType.POReceipt && doc.OrigReceiptNbr != null;
			bool useIssueGraph = doc.ReceiptType == POReceiptType.POReturn || isCorrection || isCancellation;
			INRegisterEntryBase ret;
			if (useIssueGraph)
			{
				if (_issueEntry.IsValueCreated)
				{
					_issueEntry.Value.Clear();
				}
				ret = _issueEntry.Value;
			}
			else
			{
				if (_receiptEntry.IsValueCreated)
				{
					_receiptEntry.Value.Clear();
				}
				ret = _receiptEntry.Value;
			}
			ret.insetup.Current.RequireControlTotal = false;
			ret.insetup.Current.HoldEntry = false;

			INRegister newDoc = new INRegister
			{
				BranchID = doc.BranchID,
				SiteID = null,
				TranDate = doc.ReceiptDate,
				FinPeriodID = doc.FinPeriodID,
				OrigModule = BatchModule.PO,
				IsCorrection = isCorrection || isCancellation,
				OrigReceiptNbr = isCorrection || isCancellation ? GetOrigReceiptNbr(doc) : null,
			};
			newDoc = ret.INRegisterDataMember.Insert(newDoc);

			return ret;
		}

		protected virtual APInvoiceEntry InitAPInvoiceEntry()
		{
			return PXGraph.CreateInstance<APInvoiceEntry>();
		}

		public virtual APInvoiceEntry GetCleanAPInvoiceEntry()
		{
			if (_invoiceEntry.IsValueCreated)
			{
				_invoiceEntry.Value.Clear();
			}

			_invoiceEntry.Value.APSetup.Current.RequireControlTotal = false;
			_invoiceEntry.Value.APSetup.Current.RequireControlTaxTotal = false;
			if (Base.posetup.Current.AutoReleaseAP == true)
			{
				_invoiceEntry.Value.APSetup.Current.HoldEntry = false;
			}

			return _invoiceEntry.Value;
		}

		private string GetOrigReceiptNbr(POReceipt doc)
		{
			while (doc?.OrigReceiptNbr != null && doc.POType != POOrderType.DropShip && doc.InvtRefNbr == null)
			{
				doc = POReceipt.PK.Find(Base, POReceiptType.POReceipt, doc.OrigReceiptNbr);
			}
			if (doc.InvtRefNbr != null)
			{
				var inReceipt = INRegister.PK.Find(Base, doc.InvtDocType, doc.InvtRefNbr);
				return inReceipt?.OrigReceiptNbr ?? inReceipt?.RefNbr;
			}
			return null;
		}
	}
}
