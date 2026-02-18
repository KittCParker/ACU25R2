using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Api.Services;
using PX.CCProcessingBase.Interfaces.V2;
using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.AR.CCPaymentProcessing;
using PX.Objects.AR.CCPaymentProcessing.Helpers;
using PX.Objects.AR.CCPaymentProcessing.Repositories;
using PX.Objects.CA;
using PX.Objects.CC;
using PX.Objects.CC.GraphExtensions;
using PX.Objects.CR;
using PX.Objects.Extensions.PaymentTransaction;
using PX.Objects.GL;
using PX.Objects.SO;
using PX.Reports.Data;
using PX.Reports;

using static PX.Objects.CC.PaymentProcessing.PayLinkProcessing;
using PX.Reports.Controls;
using PX.Objects.CC.Common;

namespace PX.Objects.Extensions.PayLink
{
	public abstract class PayLinkDocumentGraph<TGraph, TPrimary> : PXGraphExtension<TGraph>
	where TGraph : PXGraph, new()
	where TPrimary : class, IBqlTable, new()
	{
		public PXSelectExtension<PayLinkDocument> PayLinkDocument;
		private ICCPaymentProcessingRepository _paymentProcRepo;

		[InjectDependency]
		public ICompanyService CompanyService { get; set; }
		[InjectDependency]
		private IReportLoaderService ReportLoader { get; set; }
		[InjectDependency]
		private IReportRenderer ReportRenderer { get; set; }

		public PXAction<TPrimary> createLink;
		[PXUIField(DisplayName = "Create Payment Link", Visible = true)]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable CreateLink(PXAdapter adapter)
		{
			SaveDoc();
			var docs = adapter.Get<TPrimary>().ToList();

			PXLongOperation.StartOperation(Base, delegate
			{
				foreach (var doc in docs)
				{
					var graph = PXGraph.CreateInstance<TGraph>();
					var ext = graph.FindImplementation<PayLinkDocumentGraph<TGraph, TPrimary>>();
					ext.SetCurrentDocument(doc);
					ext.CollectDataAndCreateLink();
				}
			});
			return docs;
		}

		public PXAction<TPrimary> syncLink;
		[PXUIField(DisplayName = "Sync Payment Link", Visible = true)]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable SyncLink(PXAdapter adapter)
		{
			SaveDoc();
			var docs = adapter.Get<TPrimary>().ToList();
			PXLongOperation.StartOperation(Base, delegate
			{
				foreach (var doc in docs)
				{
					TGraph graph = PXGraph.CreateInstance<TGraph>();
					var ext = graph.FindImplementation<PayLinkDocumentGraph<TGraph, TPrimary>>();
					ext.SetCurrentDocument(doc);
					ext.CollectDataAndSyncLink();
				}
			});
			return docs;
		}

		public PXAction<TPrimary> resendLink;
		[PXUIField(DisplayName = "Resend Payment Link", Visible = true)]
		[PXButton(CommitChanges = true)]
		public virtual IEnumerable ResendLink(PXAdapter adapter)
		{
			SaveDoc();
			var docs = adapter.Get<TPrimary>().ToList();
			PXLongOperation.StartOperation(Base, delegate
			{
				foreach (var doc in docs)
				{
					var graph = PXGraph.CreateInstance<TGraph>();
					var ext = graph.FindImplementation<PayLinkDocumentGraph<TGraph, TPrimary>>();
					ext.SetCurrentDocument(doc);
					ext.SendNotification();
				}
			});
			return docs;
		}

		public void CreateStandalonePayments(SOOrder order, CCPayLink payLink, PayLinkData payLinkData)
		{
			CreatePayments(order, payLink, payLinkData, true);
		}

		public virtual void CreatePayments(SOOrder order, CCPayLink payLink, PayLinkData payLinkData)
		{
			CreatePayments(order, payLink, payLinkData, false);
		}

		protected virtual void ApplyPaymentToDocuments(ARPaymentEntry paymentGraph, SOOrder order)
		{
			SOAdjust orderAdjust = null;
			var orderLinked = false;
			var appliedOrdersTab = paymentGraph.GetOrdersToApplyTabExtension(true);
			if (order.CuryOrderTotal - order.CuryPaidAmt > 0
						&& order.Cancelled == false && order.Completed == false)
			{
				var newAdjust = new SOAdjust()
				{
					AdjdOrderType = order.OrderType,
					AdjdOrderNbr = order.OrderNbr,
				};

				orderAdjust = appliedOrdersTab.SOAdjustments.Insert(newAdjust);
				paymentGraph.Save.Press();
				orderLinked = true;
			}

			var invoiceLinked = false;
			foreach (ARInvoice invoice in GetInvoicesRelatedToOrder(order)
				.RowCast<ARInvoice>().Distinct(i => i.DocType + i.RefNbr))
			{
				var payment = paymentGraph.Document.Current;
		
				var amt = payment.CuryUnappliedBal + payment.CurySOApplAmt > invoice.CuryUnpaidBalance
					? invoice.CuryUnpaidBalance : payment.CuryUnappliedBal + payment.CurySOApplAmt;

				if (amt != 0)
				{
					var adjust = new ARAdjust
					{
						AdjdDocType = invoice.DocType,
						AdjdRefNbr = invoice.RefNbr,
					};

					if (orderLinked)
					{
						adjust.AdjdOrderNbr = order.OrderNbr;
						adjust.AdjdOrderType = order.OrderType;
					}

					adjust = paymentGraph.Adjustments.Insert(adjust);
					adjust.CuryAdjdAmt = amt;
					adjust.CuryAdjgAmt = amt;
					adjust = paymentGraph.Adjustments.Update(adjust);
					invoiceLinked = true;
				}
			}

			if (invoiceLinked)
			{
				if (orderLinked)
				{
					var payment = paymentGraph.Document.Current;
					var amt = payment.CuryUnappliedBal + payment.CurySOApplAmt > order.CuryUnpaidBalance
						? order.CuryUnpaidBalance : payment.CuryUnappliedBal + payment.CurySOApplAmt;
					orderAdjust = appliedOrdersTab.SOAdjustments.Locate(orderAdjust);
					orderAdjust.CuryAdjgAmt = amt;
					orderAdjust.CuryAdjdAmt = amt;
					appliedOrdersTab.SOAdjustments.Update(orderAdjust);
				}
				paymentGraph.Save.Press();
			}
		}

		protected virtual CC.PaymentProcessing.PayLinkProcessing GetPayLinkProcessing()
		{
			var paymentRepo = GetPaymentProcessingRepo();
			return new CC.PaymentProcessing.PayLinkProcessing(paymentRepo);
		}

		protected virtual ICCPaymentProcessingRepository GetPaymentProcessingRepo()
		{
			if (_paymentProcRepo == null)
			{
				_paymentProcRepo = CCPaymentProcessingRepository.GetCCPaymentProcessingRepository();
			}
			return _paymentProcRepo;
		}

		protected (CCProcessingCenter, CCProcessingCenterBranch) GetMappingRow(int? branchId, string procCenter)
		{
			var res = GetPaymentProcessingRepo().GetProcessingCenterBranchByBranchAndProcCenterIDs(branchId, procCenter);

			if (res.Item2 == null)
			{
				Branch branch = Branch.PK.Find(Base, branchId);
				throw new PXException(CC.Messages.ProcCenterBranchMappingNotFound, branch.BranchCD, procCenter);
			}

			return res;
		}

		[Obsolete(Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
		protected virtual string[] GetKeysAsString(List<TPrimary> docs)
		{
			var cnt = docs.Count;
			var ret = new string[cnt];
			var keys = Base.Caches[typeof(TPrimary)].BqlKeys;
			for(int i=0; i<cnt; i++)
			{
				var keyAsStr = string.Empty;
				foreach (var key in keys)
				{
					keyAsStr += Base.Caches[typeof(TPrimary)].GetValue(docs[i], key.Name);
				}
				ret[i] = keyAsStr;
			}
			return ret;
		}

		protected string GetCompanyName(string userName)
		{
			string companyName;
			if (CompanyService.IsMultiCompany)
			{
				companyName = CompanyService.ExtractCompany(userName);
			}
			else
			{
				companyName = CompanyService.GetSingleCompanyLoginName();
			}
			return companyName;
		}

		protected void CheckTranAgainstMapping(CCProcessingCenterBranch mappingRow, TransactionData tranData)
		{
			bool mappingOk = true;

			if (tranData.PaymentMethodType == MeansOfPayment.CreditCard
				&& (mappingRow?.CCPaymentMethodID == null || mappingRow?.CCCashAccountID == null))
			{
				mappingOk = false;
			}

			if (tranData.PaymentMethodType == MeansOfPayment.EFT
				&& (mappingRow?.EFTPaymentMethodID == null || mappingRow?.EFTCashAccountID == null))
			{
				mappingOk = false;
			}

			if (!mappingOk)
			{
				throw new PXException(CC.Messages.NoSuitablePMForPayment);
			}
		}

		protected MeansOfPayment GetMeansOfPayment(PayLinkDocument doc, CustomerClass customerClass)
		{
			var ret = MeansOfPayment.NotSpecified;

			if (doc == null)
			{
				throw new PXArgumentException(nameof(doc), ErrorMessages.ArgumentNullException);
			}

			if (customerClass == null)
			{
				throw new PXArgumentException(nameof(customerClass), ErrorMessages.ArgumentNullException);
			}

			var custClassExt = Base.Caches[typeof(CustomerClass)].GetExtension<CustomerClassPayLink>(customerClass);
			if (custClassExt.PayLinkPaymentMethod == PayLinkPaymentMethod.CreditCard)
			{
				ret = MeansOfPayment.CreditCard;
			}
			else if (custClassExt.PayLinkPaymentMethod == PayLinkPaymentMethod.Eft)
			{
				ret = MeansOfPayment.EFT;
			}

			var row = GetMappingRow(doc.BranchID, doc.ProcessingCenterID).Item2;

			if (ret == MeansOfPayment.NotSpecified && !CCMeansOfPmtIsReady(row)
				&& EFTMeansOfPmtIsReady(row))
			{
				ret = MeansOfPayment.EFT;
			}
			if (ret == MeansOfPayment.NotSpecified && !EFTMeansOfPmtIsReady(row)
				&& CCMeansOfPmtIsReady(row))
			{
				ret = MeansOfPayment.CreditCard;
			}

			if (ret == MeansOfPayment.CreditCard && !CCMeansOfPmtIsReady(row))
			{
				throw new PXException(CC.Messages.NoSuitablePMAndCAForMeansOfPayment, MeansOfPayment.CreditCard);
			}
			else if (ret == MeansOfPayment.EFT && !EFTMeansOfPmtIsReady(row))
			{
				throw new PXException(CC.Messages.NoSuitablePMAndCAForMeansOfPayment, MeansOfPayment.EFT);
			}

			return ret;
		}

		protected virtual void ShowActionStatusWarningIfNeeded(PXCache cache, CCPayLink payLink)
		{
			if (payLink.ActionStatus == PayLinkActionStatus.Error && payLink.ErrorMessage != null)
			{
				cache.RaiseExceptionHandling<CCPayLink.linkStatus>(payLink, payLink.Url,
					new PXSetPropertyException(PXMessages.LocalizeFormatNoPrefix(CC.Messages.PayLinkProcessingError, payLink.ErrorMessage), PXErrorLevel.Warning));
			}
		}

		protected string GetCustomerProfileId(int? baccountID, string procCenterID)
		{
			var row = GetPaymentProcessingRepo().GetCustomerProcessingCenterByAccountAndProcCenterIDs(baccountID, procCenterID);
			return row?.CustomerCCPID;
		}

		protected virtual bool CheckPayLinkRelatedToDoc(CCPayLink payLink)
		{
			bool ret = true;
			var payLinkDoc = PayLinkDocument.Current;

			if (payLinkDoc?.PayLinkID != null)
			{
				var origVal = PayLinkDocument.Cache.GetValueOriginal<PayLinkDocument.payLinkID>(payLinkDoc) as int?;
				if (origVal == payLinkDoc.PayLinkID) return ret;

				var rowStatus = PayLinkDocument.Cache.GetStatus(payLinkDoc);

				if (rowStatus == PXEntryStatus.Inserted)
				{
					ret = false;
				}

				bool isOrder = payLinkDoc.OrderType != null;

				if (rowStatus == PXEntryStatus.Updated)
				{
					if (isOrder && (payLinkDoc.OrderType != payLink.OrderType || payLinkDoc.OrderNbr != payLink.OrderNbr))
					{
						ret = false;
					}
					if(!isOrder && (payLinkDoc.DocType != payLink.DocType || payLinkDoc.RefNbr != payLink.RefNbr))
					{
						ret = false;
					}
				}

				if (!ret)
				{
					PayLinkDocument.Cache.SetValue<PayLinkDocument.payLinkID>(payLinkDoc, null);
				}
			}
			return ret;
		}

		protected virtual IEnumerable<ARInvoice> GetInvoicesRelatedToOrder(SOOrder order)
		{
			foreach (ARInvoice invoice in PXSelectReadonly2<ARInvoice,
				InnerJoin<SOOrderShipment, On<SOOrderShipment.invoiceType, Equal<ARInvoice.docType>,
					And<SOOrderShipment.invoiceNbr, Equal<ARInvoice.refNbr>>>,
				InnerJoin<ARRegister, On<ARRegister.docType, Equal<ARInvoice.docType>,
					And<ARRegister.refNbr, Equal<ARInvoice.refNbr>>>>>,
				Where<SOOrderShipment.orderType, Equal<Required<SOOrderShipment.orderType>>,
					And<SOOrderShipment.orderNbr, Equal<Required<SOOrderShipment.orderNbr>>,
					And<ARInvoice.docType, Equal<ARDocType.invoice>,
					And<ARRegister.openDoc, Equal<True>,
					And<ARRegister.curyDocBal, Greater<Zero>>>>>>,
				OrderBy<Asc<ARRegister.createdDateTime>>>.Select(Base, order.OrderType, order.OrderNbr))
			{
				yield return invoice;
			}
		}

		protected virtual Customer GetCustomer(int? customerId)
		{
			Customer cust = PXSelect<Customer, Where<Customer.bAccountID,
				Equal<Required<Customer.bAccountID>>>>.Select(Base, customerId);
			return cust;
		}

		protected string GetReportID(int? customerID, int? branchID, string defaultReportID, List<string> setupIdentifiers)
		{
			var customer = Customer.PK.Find(Base, customerID);

			foreach (var ident in setupIdentifiers)
			{
				var setup = new NotificationUtility(Base).SearchSetup(ARNotificationSource.Customer, ident, branchID);

				var source = new NotificationUtility(Base).GetSource(
					ARNotificationSource.Customer,
					customer,
					new[] { setup.SetupWithBranch?.SetupID, setup.SetupWithoutBranch?.SetupID },
					branchID
				);

				if (!string.IsNullOrEmpty(source?.ReportID))
				{
					return source.ReportID;
				}
			}
			return defaultReportID;
		}

		protected FileAttachment GetReportAttachment()
		{
			var parameters = GetReportAttachmentParams();
			if (parameters == null) return null;

			using (Report report = ReportLoader.LoadReport(parameters.ReportID, incoming: null))
			{
				if (report == null)
				{
					throw new PXException(ErrorMessages.ElementDoesntExistOrNoRights, parameters.ReportID);
				}

				ReportLoader.InitDefaultReportParameters(report, parameters.ReportParams);

				using (StreamManager streamMgr = new StreamManager())
				{
					ReportRenderer.Render(RenderType.FilterPdf, report, deviceInfo: null, streamMgr);
					return new FileAttachment
					{
						Content = streamMgr.MainStream.GetBytes(),
						Name = parameters.FileName
					};
				}
			}
		}

		protected void DoPayLinkAction(
			Action<PayLinkProcessingParams> payLinkAction,
			CCPayLink payLink,
			PayLinkProcessingParams payLinkData)
		{
			try
			{
				payLinkAction(payLinkData);
			}
			catch (CCProcessingException ex) when (ex.Reason == CCProcessingException.ExceptionReason.ProfileNotFound)
			{
				throw new PXException(CC.Messages.ContactNotFoundOrInactive,
					payLinkData.CustomerProfileId, payLink.ProcessingCenterID);
			}
			catch (CCProcessingException e) when (e.Reason == CCProcessingException.ExceptionReason.DetailsLimitExceeded)
			{
				if (payLinkData.Attachments == null)
				{
					if (payLinkData.DocumentData.DocumentDetails != null)
					{
						payLinkData.DocumentData.DocumentDetails = new List<DocumentDetailData>
						{
							GetSingleDetailItem(payLinkData.DocumentData.DocumentDetails.Sum(d=>d.Price))
						};
					}
					AttachReport(payLinkData, payLink.ReportAttachmentID);

					payLinkData.CheckLinkByGuid = false;
					payLinkAction(payLinkData);
				}
				else
				{
					throw;
				}
			}
		}

		protected DocumentDetailData GetSingleDetailItem(decimal price)
		{
			return new DocumentDetailData
			{
				LineNbr = 1,
				Quantity = 1,
				ItemName = "Line Item Total",
				Price = price
			};
		}

		protected void AttachReport(PayLinkProcessingParams payLinkData, string attachmentID = null)
		{
			var attachment = GetReportAttachment();
			if (attachment != null)
			{
				attachment.FileID = attachmentID;
				attachment.OwnerID = payLinkData.ExternalId;
				payLinkData.Attachments = new List<FileAttachment> { attachment };
			}
		}

		private void ApplyPaymentWithoutNeedSync(ARPaymentEntry paymentGraph, SOOrder order)
		{
			var pmtPayLinkExt = paymentGraph.GetExtension<ARPaymentEntryPayLink>();
			try
			{
				pmtPayLinkExt.DoNotSetNeedSync = true;
				ApplyPaymentToDocuments(paymentGraph, order);
			}
			finally
			{
				pmtPayLinkExt.DoNotSetNeedSync = false;
			}
		}

		private void CreatePayments(SOOrder order, CCPayLink payLink, PayLinkData payLinkData,
			bool createStandalonePmt)
		{
			if (payLinkData.Transactions == null) return;

			PXException ex = null;
			var orderExt = Base.Caches[typeof(SOOrder)].GetExtension<SOOrderPayLink>(order);
			var paymentGraph = PXGraph.CreateInstance<ARPaymentEntry>();

			var pc = GetPaymentProcessingRepo().GetProcessingCenterByID(orderExt.ProcessingCenterID);

			foreach (var tranData in payLinkData.Transactions.OrderBy(i => i.SubmitTime))
			{
				paymentGraph.AutoPaymentApp = true;
				using (var scope = new PXTransactionScope())
				{
					if (!(tranData.TranType == CCTranType.AuthorizeAndCapture
						&& tranData.TranStatus == CCTranStatus.Approved))
					{
						continue;
					}
					try
					{
						TranValidationHelper.CheckTranAlreadyRecorded(tranData,
							new TranValidationHelper.AdditionalParams()
							{
								ProcessingCenter = pc.ProcessingCenterID,
								Repo = new CCPaymentProcessingRepository(Base)
							});
					}
					catch (TranValidationHelper.TranValidationException)
					{
						continue;
					}

					var res = GetMappingRow(order.BranchID, orderExt.ProcessingCenterID);
					var mappingRow = res.Item2;
					var procCenter = res.Item1;

					try
					{
						CheckTranAgainstMapping(mappingRow, tranData);
					}
					catch (PXException checkMappingEx)
					{
						ex = checkMappingEx;
						continue;
					}

					string paymentMethodId = null;
					int? cashAccId = null;

					if (tranData.PaymentMethodType == MeansOfPayment.CreditCard)
					{
						paymentMethodId = mappingRow.CCPaymentMethodID;
						cashAccId = mappingRow.CCCashAccountID;
					}
					else
					{
						paymentMethodId = mappingRow.EFTPaymentMethodID;
						cashAccId = mappingRow.EFTCashAccountID;
					}

					var pmtDate = PXTimeZoneInfo.ConvertTimeFromUtc(tranData.SubmitTime, LocaleInfo.GetTimeZone()).Date;

					ARPayment payment = new ARPayment();
					payment.AdjDate = pmtDate;
					payment.BranchID = order.BranchID;
					payment.DocType = procCenter.DocTypeForSOPayLink;
					payment = paymentGraph.Document.Insert(payment);
					payment.CustomerID = order.CustomerID;
					payment.CustomerLocationID = order.CustomerLocationID;
					payment.PaymentMethodID = paymentMethodId;
					payment.CuryOrigDocAmt = tranData.Amount;
					payment.DocDesc = order.DocDesc;
					payment = paymentGraph.Document.Update(payment);
					payment.PMInstanceID = PaymentTranExtConstants.NewPaymentProfile;
					payment.ProcessingCenterID = pc.ProcessingCenterID;
					payment.CashAccountID = cashAccId;
					payment.Hold = false;
					payment.DocDesc = PXMessages.LocalizeFormatNoPrefix(CC.Messages.PayLinkPaymentDescr, payLink.OrderType, payLink.OrderNbr, payLink.ExternalID);
					payment = paymentGraph.Document.Update(payment);
					paymentGraph.Save.Press();

					if (!createStandalonePmt)
					{
						ApplyPaymentWithoutNeedSync(paymentGraph, order);
					}

					var extension = paymentGraph.GetExtension<AR.GraphExtensions.ARPaymentEntryPaymentTransaction>();
					CCPaymentEntry entry = new CCPaymentEntry(paymentGraph);
					extension.RecordTransaction(paymentGraph.Document.Current, tranData, entry);

					paymentGraph.Clear();
					scope.Complete();
				}
			}

			if (ex != null)
			{
				throw ex;
			}
		}

		private bool CCMeansOfPmtIsReady(CCProcessingCenterBranch row)
		{
			return row.CCPaymentMethodID != null && row.CCCashAccountID != null;
		}

		private bool EFTMeansOfPmtIsReady(CCProcessingCenterBranch row)
		{
			return row.EFTPaymentMethodID != null && row.EFTCashAccountID != null;
		}

		protected abstract void SaveDoc();
		protected abstract PayLinkReportAttachmentParams GetReportAttachmentParams();
		public abstract void SetCurrentDocument(TPrimary doc);
		public abstract void CollectDataAndSyncLink();
		public abstract void CollectDataAndCreateLink();
		public abstract void SendNotification(FileAttachment attachment = null);
	}
}
