using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.AR.GraphExtensions;
using PX.Objects.GL;
using System;
using System.Linq;
using PX.Objects.CM;
using PX.Objects.Common;

namespace PX.Objects.SO.GraphExtensions.SOInvoiceEntryExt
{
	public class CreatePaymentExt : CreatePaymentExtBase<SOInvoiceEntry, ARInvoiceEntry, ARInvoice, ARAdjust2, ARAdjust>
	{
		public override void Initialize()
		{
			base.Initialize();

			PXAction action = Base.Actions["action"];
			if (action != null)
			{
				// this action is never used for invoices
				action.AddMenuAction(createAndAuthorizePayment);
				action.SetVisible(nameof(CreateAndAuthorizePayment), false);
			}
		}

		#region Document events

		protected override void _(Events.RowSelected<ARInvoice> eventArgs)
		{
			base._(eventArgs);
			if (eventArgs.Row == null)
				return;

			bool paymentsAllowed = eventArgs.Row.DocType.IsIn(ARDocType.Invoice, ARDocType.DebitMemo);
			bool increaseAllowed = eventArgs.Row.DocType == ARDocType.Invoice
				&& PXAccess.FeatureInstalled<CS.FeaturesSet.integratedCardProcessing>();
			bool refundsAllowed = eventArgs.Row.DocType == ARDocType.CreditMemo;
			bool inserted = eventArgs.Cache.GetStatus(eventArgs.Row) == PXEntryStatus.Inserted;
			bool docStatusAllowsPayment = eventArgs.Row.Status.IsIn(ARDocStatus.Hold, ARDocStatus.CCHold, ARDocStatus.CreditHold, ARDocStatus.Balanced);
			bool docStatusAllowsRefund = docStatusAllowsPayment || eventArgs.Row.Status.IsIn(ARDocStatus.PendingEmail, ARDocStatus.PendingPrint);
			bool createPaymentEnabled = paymentsAllowed && !inserted && docStatusAllowsPayment && eventArgs.Row.CuryUnpaidBalance > 0m;
			bool createRefundEnabled = refundsAllowed && !inserted && docStatusAllowsRefund && eventArgs.Row.CuryUnpaidBalance > 0m;

			var paymentType = PaymentMethod.PK.Find(Base, eventArgs.Row.PaymentMethodID)?.PaymentType;

			bool importPaymentEnabled = createPaymentEnabled && eventArgs.Row.PaymentMethodID != null &&
				(paymentType == PaymentMethodType.CreditCard || paymentType == PaymentMethodType.EFT);

			createDocumentPayment.SetVisible(paymentsAllowed);
			createDocumentPayment.SetEnabled(createPaymentEnabled);
			createDocumentRefund.SetVisible(refundsAllowed);
			createDocumentRefund.SetEnabled(createRefundEnabled);
			importDocumentPayment.SetVisible(paymentsAllowed);
			importDocumentPayment.SetEnabled(importPaymentEnabled);
			increaseAuthorizedAmount.SetVisible(increaseAllowed);
		}

		protected virtual void _(Events.RowSelected<SOInvoice> eventArgs)
		{
			if (eventArgs.Row == null)
				return;

			bool allowPaymentInfo = Base.Document.Cache.AllowUpdate
				&& eventArgs.Row.DocType.IsIn(ARDocType.CashSale, ARDocType.CashReturn, ARDocType.Invoice, ARDocType.CreditMemo);
			bool isPMInstanceRequired = false;

			if (allowPaymentInfo && (String.IsNullOrEmpty(eventArgs.Row.PaymentMethodID) == false))
			{
				PaymentMethod pm = PaymentMethod.PK.Find(Base, eventArgs.Row.PaymentMethodID);
				isPMInstanceRequired = (pm?.IsAccountNumberRequired == true);
			}

			PXUIFieldAttribute.SetEnabled<SOInvoice.paymentMethodID>(Base.SODocument.Cache, eventArgs.Row, allowPaymentInfo);
			PXUIFieldAttribute.SetEnabled<SOInvoice.pMInstanceID>(Base.SODocument.Cache, eventArgs.Row, allowPaymentInfo && isPMInstanceRequired);
		}
		#endregion // Document events

		#region ARTran events

		protected virtual void _(Events.RowDeleted<ARTran> eventArgs)
		{
			MarkRefundAdjUpdatedForValidation(eventArgs.Row);
		}

		protected virtual void _(Events.RowUpdated<ARTran> eventArgs)
		{
			if (!eventArgs.Cache.ObjectsEqual<ARTran.qty>(eventArgs.OldRow, eventArgs.Row)
				&& eventArgs.Row.Qty == 0m)
			{
				MarkRefundAdjUpdatedForValidation(eventArgs.Row);
			}
		}

		#endregion // ARTran events

		#region ARAdjust events

		protected virtual void _(Events.RowSelected<ARAdjust> eventArgs)
		{
			if (eventArgs.Row == null)
				return;

			PXSetPropertyException exception = null;

			if (eventArgs.Row.AdjdDocType == ARDocType.CreditMemo &&
				eventArgs.Row.AdjgDocType == ARDocType.Refund &&
				PXAccess.FeatureInstalled<FeaturesSet.integratedCardProcessing>() &&
				eventArgs.Row.IsCCPayment == true &&
				eventArgs.Row.IsCCAuthorized != true &&
				eventArgs.Row.IsCCCaptured != true &&
				eventArgs.Row.Voided != true &&
				eventArgs.Row.Released != true &&
				eventArgs.Row.PaymentReleased != true &&
				eventArgs.Row.PaymentPendingProcessing == true)
			{
				exception = new PXSetPropertyException(Messages.PaymentHasNoActiveRefundedTransaction, PXErrorLevel.RowWarning, eventArgs.Row.AdjgRefNbr);
				eventArgs.Cache.RaiseExceptionHandling<ARAdjust.displayRefNbr>(eventArgs.Row, null, exception);
			}
		}

		protected virtual void _(Events.RowPersisting<ARAdjust> eventArgs)
		{
			if (eventArgs.Operation.Command().IsNotIn(PXDBOperation.Insert, PXDBOperation.Update)
				|| eventArgs.Row.AdjgDocType != ARPaymentType.Refund
				|| !string.IsNullOrEmpty(eventArgs.Row.AdjdOrderNbr))
				return;

			ARPayment refund = ARPayment.PK.Find(Base, eventArgs.Row.AdjgDocType, eventArgs.Row.AdjgRefNbr);
			if (!string.IsNullOrEmpty(refund?.RefTranExtNbr)
				&& !HasReturnLineForOrigTran(refund.ProcessingCenterID, refund.RefTranExtNbr))
			{
				eventArgs.Cache.RaiseExceptionHandling<ARAdjust.displayDocType>(
					eventArgs.Row, eventArgs.Row.AdjgDocType,
					new PXSetPropertyException(Messages.OrigTranNumberNotRelatedToReturnedInvoices,
					PXErrorLevel.RowError, refund.RefTranExtNbr));
			}
		}

		#endregion // ARAdjust events

		#region SOAdjust events

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Maximum<Sub<SOAdjust.curyOrigAdjgAmt, SOAdjust.curyAdjgBilledAmt>, decimal0>), typeof(SumCalc<ARPayment.curySOApplAmt>))]
		protected virtual void _(Events.CacheAttached<SOAdjust.curyAdjgAmt> e) { }


		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Maximum<Sub<SOAdjust.origAdjAmt, SOAdjust.adjBilledAmt>, decimal0>))]
		protected virtual void _(Events.CacheAttached<SOAdjust.adjAmt> e) { }


		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Maximum<Sub<SOAdjust.curyOrigAdjdAmt, SOAdjust.curyAdjdBilledAmt>, decimal0>))]
		protected virtual void _(Events.CacheAttached<SOAdjust.curyAdjdAmt> e) { }

		#endregion // SOAdjust events

		#region SOQuickPayment events

		#region SOQuickPayment CacheAttached

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(Switch<Case<Where<Current<ARInvoice.docType>, Equal<ARDocType.creditMemo>>, True>, False>))]
		protected virtual void _(Events.CacheAttached<SOQuickPayment.isRefund> eventArgs)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(Search2<ExternalTransaction.tranNumber,
			InnerJoin<ARPayment, On<ExternalTransaction.docType, Equal<ARPayment.docType>, And<ExternalTransaction.refNbr, Equal<ARPayment.refNbr>>>>,
			Where<ExternalTransaction.procStatus, Equal<ExtTransactionProcStatusCode.captureSuccess>,
				And<ARPayment.customerID, Equal<Current2<ARInvoice.customerID>>,
				And<ARPayment.paymentMethodID, Equal<Current2<SOQuickPayment.paymentMethodID>>>>>,
			OrderBy<Desc<ExternalTransaction.tranNumber>>>),
			typeof(ExternalTransaction.refNbr),
			typeof(ARPayment.docDate),
			typeof(ExternalTransaction.amount),
			typeof(ExternalTransaction.tranNumber))]
		[PXRestrictor(typeof(Where<Exists<Select2<ARAdjust,
			InnerJoin<ARTran, On<ARTran.origInvoiceType, Equal<ARAdjust.adjdDocType>, And<ARTran.origInvoiceNbr, Equal<ARAdjust.adjdRefNbr>>>>,
			Where<ARAdjust.adjgDocType, Equal<ARPayment.docType>, And<ARAdjust.adjgRefNbr, Equal<ARPayment.refNbr>,
				And<ARTran.tranType, Equal<Current2<ARInvoice.docType>>, And<ARTran.refNbr, Equal<Current2<ARInvoice.refNbr>>,
				And<ARAdjust.voided, NotEqual<True>, And<ARAdjust.curyAdjdAmt, NotEqual<decimal0>,
				And<ARTran.curyTranAmt, NotEqual<decimal0>>>>>>>>>>>),
			Messages.OrigTranNumberNotRelatedToReturnedInvoices, typeof(ExternalTransaction.tranNumber))]
		protected virtual void _(Events.CacheAttached<SOQuickPayment.refTranExtNbr> eventArgs)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(
			Coalesce<
				Search2<Customer.defPMInstanceID,
					InnerJoin<CustomerPaymentMethod,
						On<CustomerPaymentMethod.pMInstanceID, Equal<Customer.defPMInstanceID>,
						And<CustomerPaymentMethod.bAccountID, Equal<Customer.bAccountID>>>>,
					Where<Customer.bAccountID, Equal<Current<ARInvoice.customerID>>,
						And<CustomerPaymentMethod.isActive, Equal<True>,
						And<CustomerPaymentMethod.paymentMethodID, Equal<Current2<SOQuickPayment.paymentMethodID>>>>>>,
				Search2<CustomerPaymentMethod.pMInstanceID,
					LeftJoin<CCProcessingCenterPmntMethodBranch,
						On<CustomerPaymentMethod.paymentMethodID, Equal<CCProcessingCenterPmntMethodBranch.paymentMethodID>,
						And<CustomerPaymentMethod.cCProcessingCenterID, Equal<CCProcessingCenterPmntMethodBranch.processingCenterID>,
						And<Current2<ARInvoice.branchID>, Equal<CCProcessingCenterPmntMethodBranch.branchID>>>>>,
					Where<CustomerPaymentMethod.bAccountID, Equal<Current<ARInvoice.customerID>>,
						And<CustomerPaymentMethod.paymentMethodID, Equal<Current2<SOQuickPayment.paymentMethodID>>,
						And<CustomerPaymentMethod.isActive, Equal<True>>>>,
					OrderBy<Asc<Switch<Case<Where<CCProcessingCenterPmntMethodBranch.paymentMethodID, IsNull>, True>, False>,
						Desc<CustomerPaymentMethod.expirationDate,
						Desc<CustomerPaymentMethod.pMInstanceID>>>>>
			>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXSelector(typeof(Search<CustomerPaymentMethod.pMInstanceID, Where<CustomerPaymentMethod.bAccountID, Equal<Current2<ARInvoice.customerID>>,
			And<CustomerPaymentMethod.paymentMethodID, Equal<Current2<SOQuickPayment.paymentMethodID>>,
			And<Where<CustomerPaymentMethod.isActive, Equal<boolTrue>, Or<CustomerPaymentMethod.pMInstanceID,
					Equal<Current<SOQuickPayment.pMInstanceID>>>>>>>>), DescriptionField = typeof(CustomerPaymentMethod.descr))]
		protected virtual void _(Events.CacheAttached<SOQuickPayment.pMInstanceID> eventArgs)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(
			Coalesce<
				Search<CustomerPaymentMethod.cCProcessingCenterID,
					Where<CustomerPaymentMethod.pMInstanceID, Equal<Current2<SOQuickPayment.pMInstanceID>>>>,
				Coalesce<
					Search2<CCProcessingCenterPmntMethod.processingCenterID,
						InnerJoin<PaymentMethod,
							On<PaymentMethod.paymentMethodID, Equal<CCProcessingCenterPmntMethod.paymentMethodID>>,
						InnerJoin<CCProcessingCenter,
							On<CCProcessingCenter.processingCenterID, Equal<CCProcessingCenterPmntMethod.processingCenterID>>,
						InnerJoin<CCProcessingCenterPmntMethodBranch,
							On<CCProcessingCenterPmntMethodBranch.paymentMethodID, Equal<CCProcessingCenterPmntMethod.paymentMethodID>,
							And<CCProcessingCenterPmntMethodBranch.processingCenterID, Equal<CCProcessingCenterPmntMethod.processingCenterID>>>>>>,
						Where<CCProcessingCenterPmntMethod.paymentMethodID, Equal<Current<SOQuickPayment.paymentMethodID>>,
							And<CCProcessingCenterPmntMethod.isActive, Equal<True>,
							And2<Where<PaymentMethod.paymentType, NotEqual<PaymentMethodType.posTerminal>,
								And<CCProcessingCenterPmntMethodBranch.branchID, Equal<Current<ARInvoice.branchID>>,
								Or<PaymentMethod.paymentType, Equal<PaymentMethodType.posTerminal>,
								And<CCProcessingCenterPmntMethodBranch.branchID, Equal<Current<AccessInfo.branchID>>>>>>,
							And<CCProcessingCenterPmntMethodBranch.paymentMethodID, Equal<Current<SOQuickPayment.paymentMethodID>>,
							And<CCProcessingCenter.isActive, Equal<True>>>>>>>,
					Search2<CCProcessingCenterPmntMethod.processingCenterID,
						InnerJoin<CCProcessingCenter,
							On<CCProcessingCenter.processingCenterID, Equal<CCProcessingCenterPmntMethod.processingCenterID>>>,
						Where<CCProcessingCenterPmntMethod.paymentMethodID, Equal<Current<SOQuickPayment.paymentMethodID>>,
							And<CCProcessingCenterPmntMethod.isActive, Equal<True>,
							And<CCProcessingCenterPmntMethod.isDefault, Equal<True>,
							And<CCProcessingCenter.isActive, Equal<True>>>>>>>
			>), PersistingCheck = PXPersistingCheck.Nothing)]
		protected virtual void _(Events.CacheAttached<SOQuickPayment.processingCenterID> eventArgs)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(Coalesce<Search2<CustomerPaymentMethod.cashAccountID,
									InnerJoin<PaymentMethodAccount, On<PaymentMethodAccount.cashAccountID, Equal<CustomerPaymentMethod.cashAccountID>,
										And<PaymentMethodAccount.paymentMethodID, Equal<CustomerPaymentMethod.paymentMethodID>,
										And<PaymentMethodAccount.useForAR, Equal<True>>>>>,
									Where<CustomerPaymentMethod.bAccountID, Equal<Current<ARInvoice.customerID>>,
										And<CustomerPaymentMethod.pMInstanceID, Equal<Current2<SOQuickPayment.pMInstanceID>>>>>,
								Search2<CashAccount.cashAccountID,
								InnerJoin<PaymentMethodAccount, On<PaymentMethodAccount.cashAccountID, Equal<CashAccount.cashAccountID>,
									And<PaymentMethodAccount.useForAR, Equal<True>,
									And<PaymentMethodAccount.aRIsDefault, Equal<True>,
									And<PaymentMethodAccount.paymentMethodID, Equal<Current2<SOQuickPayment.paymentMethodID>>>>>>>,
									Where<CashAccount.branchID, Equal<Current<ARInvoice.branchID>>,
										And<Match<Current<AccessInfo.userName>>>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[CashAccount(typeof(ARInvoice.branchID), typeof(Search2<CashAccount.cashAccountID,
				InnerJoin<PaymentMethodAccount,
					On<PaymentMethodAccount.cashAccountID, Equal<CashAccount.cashAccountID>,
						And<PaymentMethodAccount.useForAR, Equal<True>,
						And<PaymentMethodAccount.paymentMethodID,
						Equal<Current2<SOQuickPayment.paymentMethodID>>>>>>,
						Where<Match<Current<AccessInfo.userName>>>>), SuppressCurrencyValidation = false, Required = true)]
		protected virtual void _(Events.CacheAttached<SOQuickPayment.cashAccountID> eventArgs)
		{
		}

		#endregion // SOQuickPayment CacheAttached

		#endregion // SOQuickPayment events

		#region Override methods

		protected override bool CanIncreaseAuthorizedAmount(ARAdjust2 adjust, ARPayment payment)
		{
			var currentDocument = Base.Document.Current;
			return base.CanIncreaseAuthorizedAmount(adjust, payment) &&
				currentDocument.DocType == ARDocType.Invoice &&
				currentDocument?.UnpaidBalance > 0;
		}
		public override void AuthorizePayment(ARAdjust2 adjustment, ARPaymentEntry paymentEntry, ARPaymentEntryPaymentTransaction paymentTransaction)
		{
			paymentEntry.ForcePaymentApp = true;
			using (new ForcePaymentAppScope())
				base.AuthorizePayment(adjustment, paymentEntry, paymentTransaction);
		}

		public override void VoidPayment(ARAdjust2 adjustment, ARPaymentEntry paymentEntry, ARPaymentEntryPaymentTransaction paymentTransaction)
		{
			paymentEntry.IgnoreNegativeOrderBal = true; /// TODO: SOCreatePayment: Temporary fix ARPayment bug (AC-159389), after fix we should remove this code.

			if (adjustment.IsCCPayment == true)
			{
				ARAdjust paymentAdjust = paymentEntry.Adjustments.Locate(adjustment);

				if (paymentAdjust != null)
				{
					if (paymentAdjust.Hold == true)
					{
						paymentAdjust.Hold = false;
						paymentAdjust = paymentEntry.Adjustments.Update(paymentAdjust);
						paymentEntry.Document.UpdateCurrent();
					}

					// TODO: SOCreatePayment: Temporary fix ARPayment bug (AC-163765), after fix we should remove this code.
					if (paymentEntry.Document.Current?.IsCCAuthorized == true)
					{
						paymentAdjust.CuryAdjgAmt = 0m;
						paymentEntry.Adjustments.Update(paymentAdjust);
					}
				}
			}

			base.VoidPayment(adjustment, paymentEntry, paymentTransaction);
		}

		public override void CapturePayment(ARAdjust2 adjustment, ARPaymentEntry paymentEntry, ARPaymentEntryPaymentTransaction paymentTransaction)
		{
			paymentEntry.IgnoreNegativeOrderBal = true; // TODO: SOCreatePayment: Temporary fix ARPayment bug (AC-159389), after fix we should remove this method.
			paymentEntry.ForcePaymentApp = true;
			using (new ForcePaymentAppScope())
				base.CapturePayment(adjustment, paymentEntry, paymentTransaction);
		}

		public override void IncreasePayment(ARAdjust2 adjustment, ARPaymentEntry paymentEntry, ARPaymentEntryPaymentTransaction paymentTransaction, bool capture)
		{
			paymentEntry.ForcePaymentApp = true;
			using (new ForcePaymentAppScope())
				base.IncreasePayment(adjustment, paymentEntry, paymentTransaction, capture);
		}

		protected override void RemoveUnappliedBalance(ARPaymentEntry paymentEntry)
		{
			var ordersToApplyTabExtension = paymentEntry.GetOrdersToApplyTabExtension(true);
			SOAdjust soadjust = ordersToApplyTabExtension.SOAdjustments.Select().AsEnumerable()
				.Where(a => a.GetItem<SOAdjust>().CuryAdjgAmt > 0m)
				.SingleOrDefault();

			if (soadjust != null)
			{
				ordersToApplyTabExtension.SOAdjustments.SetValueExt<SOAdjust.curyAdjgAmt>(soadjust, 0m);
				ordersToApplyTabExtension.SOAdjustments.Update(soadjust);
			}

			PXFormulaAttribute.CalcAggregate<SOAdjust.curyAdjgAmt>(ordersToApplyTabExtension.SOAdjustments.Cache, paymentEntry.Document.Current, false);

			base.RemoveUnappliedBalance(paymentEntry);
		}

		protected override void CheckUnappliedBalance(ARPaymentEntry paymentEntry, ARAdjust2 arAdjust, ARInvoice arInvoice)
		{
			base.CheckUnappliedBalance(paymentEntry, arAdjust, arInvoice);
			if (arAdjust.AdjdOrderType == null || arAdjust.AdjdOrderNbr == null)
				return;

			// Check unapplied balance in a parent SO
			var soAdjusts = paymentEntry.GetOrdersToApplyTabExtension(true)?.SOAdjustments.Select().RowCast<SOAdjust>();
			SOAdjust parentSoAdjust = soAdjusts
					.Where(a => a.AdjdOrderType == arAdjust.AdjdOrderType && a.AdjdOrderNbr == arAdjust.AdjdOrderNbr)
					.SingleOrDefault();
			if (parentSoAdjust != null && parentSoAdjust.CuryAdjdAmt > 0)
			{
				var payment = paymentEntry.Document.Current;
				string paymentTypeDisplayName = ARDocType.GetDisplayName(payment.DocType ?? ARDocType.Payment);
				string invoiceTypeDisplayName = ARDocType.GetDisplayName(arInvoice.DocType ?? ARDocType.Invoice);
				var amountRoundedToDisplay = CM.PXCurrencyAttribute.Round(paymentEntry.Caches[typeof(ARInvoice)],
					arInvoice, parentSoAdjust.CuryAdjgAmt ?? 0, CMPrecision.TRANCURY);
				throw new PXException(Messages.IncreasedAmountWithAvailableSOBalanceError, paymentTypeDisplayName, payment.RefNbr,
					amountRoundedToDisplay, payment.CuryID, arAdjust.AdjdOrderType, arAdjust.AdjdOrderNbr,
					invoiceTypeDisplayName, arInvoice.RefNbr, paymentTypeDisplayName, payment.RefNbr);
			}
		}
		protected override PXSelectBase<ARAdjust2> GetAdjustView()
			=> Base.Adjustments;

		protected override PXSelectBase<ARAdjust> GetAdjustView(ARPaymentEntry paymentEntry)
			=> paymentEntry.Adjustments;

		protected override ARSetup GetARSetup()
			=> Base.arsetup.Current;

		protected override CustomerClass GetCustomerClass()
			=> Base.customerclass.SelectSingle();

		protected override void SetCurrentDocument(ARInvoice document)
		{
			Base.Document.Current = Base.Document.Search<ARInvoice.refNbr>(document.RefNbr, document.DocType);
		}

		protected override void AddAdjust(ARPaymentEntry paymentEntry, ARInvoice document)
		{
			var newAdjust = new ARAdjust2()
			{
				AdjdRefNbr = document.RefNbr,
				AdjdDocType = document.DocType,
				Hold = true
			};

			paymentEntry.Adjustments.Insert(newAdjust);
			ARInvoice updatedInvoice = (ARInvoice)paymentEntry.Caches[typeof(ARInvoice)].Locate(document);
			ARInvoice.Events.FireOnPropertyChanged<ARInvoice.pendingProcessing>(
				paymentEntry, updatedInvoice);
		}


		protected override void VerifyAdjustments(ARPaymentEntry paymentEntry, string actionName)
		{
			ARPayment payment = paymentEntry.Document.Current;

			if (IsMultipleApplications(paymentEntry))
			{
				if (actionName == nameof(CaptureDocumentPayment))
				{
					if (payment.DocType == ARDocType.Payment)
						throw new PXException(Messages.CapturePaymentWithMultipleApplicationsError, payment.RefNbr);
					else
						throw new PXException(Messages.CapturePrepaymentWithMultipleApplicationsError, payment.RefNbr);
				}
				else if (actionName == nameof(IncreaseAuthorizedAmount))
				{
					string paymentTypeDisplayName = ARDocType.GetDisplayName(payment.DocType ?? ARDocType.Payment);
					throw new PXException(Messages.IncreaseAndCaptureWithMultipleApplicationsError, paymentTypeDisplayName, payment.RefNbr);
				}
				else
				{
					if (payment.DocType == ARDocType.Payment)
						throw new PXException(Messages.VoidPaymentWithMultipleApplicationsError, payment.RefNbr);
					else
						throw new PXException(Messages.VoidPrepaymentWithMultipleApplicationsError, payment.RefNbr);
				}
			}
		}

		protected override string GetDocumentDescr(ARInvoice document) => document.DocDesc;
		protected override string GetDocumentType(ARInvoice document) => document.DocType;
		protected override string GetDocumentNbr(ARInvoice document) => document.RefNbr;

		protected override bool CanVoid(ARAdjust2 adjust, ARPayment payment)
		{
			return base.CanVoid(adjust, payment) &&
				(payment.Released != true || adjust.AdjdOrderType == null);
		}

		protected override Type GetPaymentMethodField()
			=> typeof(SOInvoice.paymentMethodID);

		protected override bool IsCashSale()
			=> Base.Document.Current?.DocType.IsIn(ARInvoiceType.CashSale, ARInvoiceType.CashReturn) == true;

		protected override string GetCCPaymentIsNotSupportedMessage()
			=> Messages.CCPaymentMethodIsNotSupportedInSOInvoiceCashSale;

		protected override Type GetDocumentPMInstanceIDField()
			=> typeof(ARInvoice.pMInstanceID);

		public override void CopyError(ARAdjust2 errorAdjustment, Exception exception)
		{
			if (GetCurrent<ARInvoice>()?.DocType == ARDocType.CreditMemo)
			{
				base.CopyError<ARAdjust>(nameof(ARAdjust2.DisplayDocType), errorAdjustment, exception);
			}
			else
			{
				base.CopyError(errorAdjustment, exception);
			}
		}

		protected override bool HasReturnLineForOrigTran(string procCenterID, string tranNumber)
		{
			if (string.IsNullOrEmpty(procCenterID))
			{
				throw new PXArgumentException(nameof(procCenterID));
			}
			if (string.IsNullOrEmpty(tranNumber))
			{
				throw new PXArgumentException(nameof(tranNumber));
			}
			ARTran returnLine = SelectFrom<ARTran>
				.InnerJoin<ARAdjust>.On<ARAdjust.adjdDocType.IsEqual<ARTran.origInvoiceType>
					.And<ARAdjust.adjdRefNbr.IsEqual<ARTran.origInvoiceNbr>>>
				.InnerJoin<ExternalTransaction>.On<ExternalTransaction.docType.IsEqual<ARAdjust.adjgDocType>
					.And<ExternalTransaction.refNbr.IsEqual<ARAdjust.adjgRefNbr>>>
				.Where<ARTran.tranType.IsEqual<ARInvoice.docType.FromCurrent>
					.And<ARTran.refNbr.IsEqual<ARInvoice.refNbr.FromCurrent>>
					.And<ExternalTransaction.processingCenterID.IsEqual<@P.AsString>>
					.And<ExternalTransaction.tranNumber.IsEqual<@P.AsString>>
					.And<ARAdjust.voided.IsNotEqual<True>>.And<ARAdjust.curyAdjdAmt.IsNotEqual<decimal0>>
					.And<ARTran.curyTranAmt.IsNotEqual<decimal0>>>
				.View.SelectWindowed(Base, 0, 1, procCenterID, tranNumber);
			return returnLine != null;
		}

		protected override bool ValidateCCRefundOrigTransaction()
		{
			//Validation can only be ignored on Sales Order level for now.
			return true;
		}
		protected virtual void MarkRefundAdjUpdatedForValidation(ARTran line)
		{
			if (line.TranType == ARDocType.CreditMemo && !string.IsNullOrEmpty(line.OrigInvoiceNbr))
			{
				foreach (ARAdjust adj in Base.Adjustments_1.Select())
				{
					Base.Adjustments_1.Cache.MarkUpdated(adj, assertError: true);
				}
			}
		}

		protected override long? GetOrigDocumentCurrencyInfoID() =>
			Base.Document.Current?.CuryInfoID;

		protected override bool CanIncreaseAndCapture => true;

		protected override SOOrder GetDocIfAuthorizeRemainderRequired(ARPaymentEntry paymentEntry, ARAdjust2 arAdjust)
		{
			if (arAdjust.AdjdOrderType == null || arAdjust.AdjdOrderNbr == null)
				return null;

			// Find parent SO in the same payment
			var soAdjusts = paymentEntry.GetOrdersToApplyTabExtension(true)?.SOAdjustments.Select().RowCast<SOAdjust>();
			if (soAdjusts == null)
				return null;

			SOAdjust parentSoAdjust = soAdjusts
					.Where(a => a.AdjdOrderType == arAdjust.AdjdOrderType && a.AdjdOrderNbr == arAdjust.AdjdOrderNbr)
					.SingleOrDefault();
			if (parentSoAdjust == null)
				return null;

			SOOrder sOorder = PXSelectJoin<SOOrder,
				LeftJoin<SOOrderType, On<SOOrderType.orderType, Equal<SOOrder.orderType>>>,
				Where<SOOrder.orderType, Equal<Required<SOOrder.orderType>>,
					And<SOOrder.orderNbr, Equal <Required<SOOrder.orderNbr>>,
					And<SOOrderType.authorizeRemainderAfterPartialCapture, Equal<True>>>>>
				.Select(Base, parentSoAdjust.AdjdOrderType, parentSoAdjust.AdjdOrderNbr);

			if (sOorder != null &&
				   sOorder.Status != SOOrderStatus.Completed &&
				   sOorder.OpenDoc == true &&
				   sOorder.CuryUnbilledOrderTotal > 0)
			{
				return sOorder;
			}

			return null;
		}

		#endregion // Override methods
	}
}
