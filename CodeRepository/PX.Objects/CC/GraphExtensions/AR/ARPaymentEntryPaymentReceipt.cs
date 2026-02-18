using PX.Common;
using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.AR;
using PX.Objects.AR.CCPaymentProcessing.Helpers;
using PX.Objects.AR.Repositories;
using PX.Objects.CR;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.CC.GraphExtensions
{
	public class ARPaymentEntryPaymentReceipt : PXGraphExtension<ARPaymentEntry>
	{
		public static bool IsActive() => !PXSiteMap.IsPortal;

		public PXAction<ARPayment> emailDocPaymentReceipt;

		[PXButton(CommitChanges = true)]
		[PXUIField(DisplayName = "Email Payment Receipt", Visible = true, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		public virtual IEnumerable EmailDocPaymentReceipt(PXAdapter adapter)
		{
			var docs = adapter.Get().RowCast<ARPayment>();
			foreach (ARPayment doc in docs)
			{
				SendEmail(doc);
			}
			return adapter.Get();
		}

		public PXAction<ARPayment> printDocPaymentReceipt;

		[PXButton(CommitChanges = true)]
		[PXUIField(DisplayName = "Print Payment Receipt", Visible = true, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		public virtual IEnumerable PrintDocPaymentReceipt(PXAdapter adapter)
		{
			var docs = adapter.Get().RowCast<ARPayment>();
			foreach (ARPayment doc in docs)
			{
				PrintPaymentReceipt(doc);
			}
			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<ARPayment> e)
		{
			ARPayment doc = e.Row;
			if (doc == null) return;

			var isPaymentPrepayment = doc.DocType.IsIn(ARDocType.Payment, ARDocType.Prepayment);
			var isVoidedPayment = doc.DocType == ARDocType.VoidPayment;
			var isRefund = doc.DocType == ARDocType.Refund;
			var isVoidedRefund = doc.DocType == ARDocType.VoidRefund;
			var isReleased = doc.Released == true;
			var creditCardDoc = doc.IsCCPayment == true;
			var validNotCCDoc = !creditCardDoc && isReleased && (isPaymentPrepayment || isVoidedPayment || isRefund || isVoidedRefund);
			var validCCPayment = creditCardDoc && isReleased && isPaymentPrepayment && doc.IsCCCaptured == true && doc.Voided == false;
			var validCCVoidedPayment = creditCardDoc && isReleased && isVoidedPayment && (doc.IsCCCaptured == false || doc.IsCCRefunded == true);
			var validCCRefund = creditCardDoc && isReleased && isRefund && doc.IsCCRefunded == true && doc.Voided == false;

			var enableReceiptBtns = false;
			if (validNotCCDoc || validCCPayment || validCCVoidedPayment || validCCRefund)
			{
				enableReceiptBtns = true;
			}

			emailDocPaymentReceipt.SetEnabled(enableReceiptBtns);
			printDocPaymentReceipt.SetEnabled(enableReceiptBtns);
		}

		[PXSelector(typeof(Search<Customer.bAccountID>), SubstituteKey = typeof(Customer.acctCD), DirtyRead = true)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected void _(Events.CacheAttached<CRSMEmail.bAccountID> e) { }

		protected virtual CCProcTran GetCCProcTran()
		{
			ExternalTransaction externalTransaction = (ExternalTransaction)ExternalTranHelper.GetActiveTransaction(Base.ExternalTran);
			CCProcTranRepository repo = new CCProcTranRepository(Base);
			return repo.GetCCProcTranByTranID(externalTransaction.TransactionID).FirstOrDefault();
		}

		protected virtual void SendEmail(ARPayment doc)
		{
			Dictionary<string, string> parameters = new Dictionary<string, string>
			{
				["DocType"] = doc.DocType,
				["RefNbr"] = doc.RefNbr
			};

			var activityExt = Base.GetExtension<ARPaymentEntryActivityDetailsExt>();
			activityExt.SendNotification(ARNotificationSource.Customer, "PAY RECEIPT", doc.BranchID, parameters);
		}

		protected virtual void PrintPaymentReceipt(ARPayment doc)
		{
			Dictionary<string, string> parameters = new Dictionary<string, string>();
			parameters["RefNbr"] = doc.RefNbr;
			parameters["DocType"] = doc.DocType;
			throw new PXReportRequiredException(parameters, "AR643000", "Report");
		}

		public sealed override void Configure(PXScreenConfiguration config)
		{
			var addCategory = false;

			var context = config.GetScreenConfigurationContext<ARPaymentEntry, ARPayment>();
			var printingAndEmailingCategory = context.Categories.Get(ARCashSaleEntry_Workflow.CategoryID.PrintingAndEmailing);
			if (printingAndEmailingCategory == null)
			{
				addCategory = true;
				printingAndEmailingCategory = context.Categories.CreateNew(ARCashSaleEntry_Workflow.CategoryID.PrintingAndEmailing,
					category => category.DisplayName(ARCashSaleEntry_Workflow.CategoryNames.PrintingAndEmailing)
						.PlaceAfter(ARPaymentEntry_Workflow.CategoryID.Corrections));
			};

			context.UpdateScreenConfigurationFor(screen => screen
				.UpdateDefaultFlow(flow => flow
					.WithFlowStates(fss =>
					{
						fss.Update<ARDocStatus.open>(flowstate =>
						{
							return flowstate
								.WithActions(actions =>
								{
									actions.Add<ARPaymentEntryPaymentReceipt>(g => g.printDocPaymentReceipt);
									actions.Add<ARPaymentEntryPaymentReceipt>(g => g.emailDocPaymentReceipt);
								});
						});
						fss.Update<ARDocStatus.closed>(flowstate =>
						{
							return flowstate
								.WithActions(actions =>
								{
									actions.Add<ARPaymentEntryPaymentReceipt>(g => g.printDocPaymentReceipt);
									actions.Add<ARPaymentEntryPaymentReceipt>(g => g.emailDocPaymentReceipt);
								});
						});
					})
				)
				.WithCategories(categories =>
				{
					if (addCategory)
					{
						categories.Add(printingAndEmailingCategory);
					}
				})
				.WithActions(actions =>
				{
					actions.Add<ARPaymentEntryPaymentReceipt>(
						g => g.printDocPaymentReceipt,
						a => a.WithCategory(printingAndEmailingCategory)
							.WithFieldAssignments(fa => fa.Add<ARRegister.printed>(e => e.SetFromValue(true)))
					);
					actions.Add<ARPaymentEntryPaymentReceipt>(
						g => g.emailDocPaymentReceipt,
						a => a.WithCategory(printingAndEmailingCategory)
							.WithFieldAssignments(fa => fa.Add<ARRegister.emailed>(e => e.SetFromValue(true)))
					);
				})
			);
		}
	}
}
