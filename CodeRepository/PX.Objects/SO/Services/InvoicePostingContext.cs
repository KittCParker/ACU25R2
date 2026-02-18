using PX.Data;
using PX.Objects.GL.FinPeriods;
using PX.Objects.IN;
using PX.Objects.PO;
using System;
using System.Linq;

namespace PX.Objects.SO.Services
{
	public class InvoicePostingContext
	{
		private IFinPeriodUtils _finPeriodUtils;

		protected Lazy<INIssueEntry> _issueEntry;
		protected Lazy<SOShipmentEntry> _shipmentEntry;
		protected Lazy<POReceiptEntry> _receiptEntry;
		protected Lazy<SOOrderEntry> _orderEntry;

		protected virtual INIssueEntry InitIssueEntry()
		{
			var issueEntry = PXGraph.CreateInstance<INIssueEntry>();
			issueEntry.FieldVerifying.AddHandler<INTran.inventoryID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTran.siteID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTran.locationID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTran.sOOrderNbr>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTran.sOShipmentNbr>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTran.pOReceiptNbr>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTran.projectID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTran.taskID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });

			issueEntry.FieldVerifying.AddHandler<INTranSplit.inventoryID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTranSplit.siteID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });
			issueEntry.FieldVerifying.AddHandler<INTranSplit.locationID>((PXCache sender, PXFieldVerifyingEventArgs e) => { e.Cancel = true; });

			issueEntry.RowPersisting.AddHandler<INRegister>((PXCache sender, PXRowPersistingEventArgs e) =>
			{
				if (e.Operation.Command() == PXDBOperation.Delete)
					return;

				INRegister document = (INRegister)e.Row;

				var trans =
					PXSelectJoin<INTran,
					InnerJoin<INSite, On<INTran.FK.Site>>,
					Where<INTran.docType, Equal<Required<INRegister.docType>>,
						And<INTran.refNbr, Equal<Required<INRegister.refNbr>>>>>
					.Select(sender.Graph, document.DocType, document.RefNbr).AsEnumerable();

				_finPeriodUtils.ValidateMasterFinPeriod(
					trans.Cast<PXResult<INTran, INSite>>(),
					row => ((INTran)row).TranPeriodID,
					row => new[]
					{
						((INTran)row).BranchID,
						((INSite)row).BranchID,
					},
					typeof(OrganizationFinPeriod.iNClosed));
			});
			return issueEntry;
		}

		protected virtual SOShipmentEntry InitShipmentEntry()
		{
			var shipmentEntry = PXGraph.CreateInstance<SOShipmentEntry>();
			shipmentEntry.MergeCachesWithINRegisterEntry(_issueEntry.Value);
			return shipmentEntry;
		}

		protected virtual POReceiptEntry InitPOReceiptEntry()
		{
			return PXGraph.CreateInstance<POReceiptEntry>();
		}

		protected virtual SOOrderEntry InitOrderEntry()
		{
			return PXGraph.CreateInstance<SOOrderEntry>();;
		}


		public InvoicePostingContext(IFinPeriodUtils finPeriodUtils)
		{
			_finPeriodUtils = finPeriodUtils;
			_issueEntry = new Lazy<INIssueEntry>(InitIssueEntry);
			_shipmentEntry = new Lazy<SOShipmentEntry>(InitShipmentEntry);
			_receiptEntry = new Lazy<POReceiptEntry>(InitPOReceiptEntry);
			_orderEntry = new Lazy<SOOrderEntry>(InitOrderEntry);
		}

		public virtual INIssueEntry IssueEntry => _issueEntry.Value;

		public virtual SOShipmentEntry GetClearShipmentEntry()
		{
			if (_shipmentEntry.IsValueCreated)
			{
				_shipmentEntry.Value.Clear();
			}

			return _shipmentEntry.Value;
		}

		public virtual POReceiptEntry GetClearPOReceiptEntry()
		{
			if (_receiptEntry.IsValueCreated)
			{
				_receiptEntry.Value.Clear();
			}

			return _receiptEntry.Value;
		}

		public virtual SOOrderEntry GetClearOrderEntry()
		{
			if (_orderEntry.IsValueCreated)
			{
				_orderEntry.Value.Clear();
			}

			return _orderEntry.Value;
		}
	}
}
