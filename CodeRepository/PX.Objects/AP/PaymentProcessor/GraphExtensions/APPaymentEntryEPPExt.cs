#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Descriptor;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.Objects.PO;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class APPaymentEntryEPPExt : PXGraphExtension<APPaymentEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		[InjectDependency]
		internal Func<string, PaymentProcessorManager> PaymentProcessorManagerProvider { get; set; } = null!;

		[InjectDependency]
		internal ICurrentUserInformationProvider CurrentUserInformationProvider { get; set; } = null!;

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class APPaymentEntryExternalPaymentProcessorHelper : ExternalPaymentProcessorHelper<APPaymentEntry> { }

		public PXSelectOrderBy<APPaymentProcessorPaymentTran,
			OrderBy<Desc<APPaymentProcessorPaymentTran.tranNbr>>> ExternalPaymentTrans = null!;

		public IEnumerable externalPaymentTrans()
		{
			APPayment payment = Base.CurrentDocument.Current;
			if (payment != null)
			{
				var result = SelectFrom<APPaymentProcessorPaymentTran>
				.Where<APPaymentProcessorPaymentTran.docType.IsEqual<@P.AsString>
					.And<APPaymentProcessorPaymentTran.refNbr.IsEqual<@P.AsString>>>
				.View.Select(Base, payment.DocType, payment.RefNbr);

				foreach (APPaymentProcessorPaymentTran extTran in result)
				{
					yield return extTran;
				}
			}
			else
				Array.Empty<APPaymentProcessorPaymentTran>();
		}

		#region Events

		protected virtual void _(Events.FieldVerifying<APPayment.paymentMethodID> e)
		{
			if (e.Row is not APPayment)
				return;

			string? newValue = (string?)e.NewValue;
			APPayment? row = e.Row as APPayment;
			if (row == null) return;

			if (newValue != null)
			{
				CA.PaymentMethod payMethod = CA.PaymentMethod.PK.Find(Base, newValue);

				if (payMethod != null && payMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor)
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, payMethod?.ExternalPaymentProcessorID!);
					if (externalProcessor.IsActive == false)
					{
						throw new PXSetPropertyException(row, PXMessages.LocalizeNoPrefix(Messages.DisabledPaymentProcessor), PXErrorLevel.Error);
					}
				}
			}
		}

		protected virtual void _(Events.FieldVerifying<APPayment.cashAccountID> e)
		{
			int? newValue = (int?)e.NewValue;
			APPayment? row = e.Row as APPayment;
			if (row == null) return;

			if (newValue != null)
			{
				string? msg = null;
				CA.PaymentMethod payMethod = CA.PaymentMethod.PK.Find(Base, row?.PaymentMethodID);

				if (row?.PaymentMethodID != null && payMethod?.PaymentType == PaymentMethodType.ExternalPaymentProcessor)
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, payMethod?.ExternalPaymentProcessorID!);
					CA.CashAccount cashAccount = CA.CashAccount.PK.Find(Base, newValue);

					GL.Branch branch = GL.Branch.PK.Find(Base, cashAccount?.BranchID);
					APPaymentProcessorAccount extenalAccount = Base.FindImplementation<ExternalPaymentProcessorHelper<APPaymentEntry>>().GetExternalProcessorAccount(cashAccount!, branch, externalProcessor!);

					if (extenalAccount == null)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.NotMappedFundingAccount, cashAccount?.CashAccountCD);
					}
					else if (extenalAccount?.Status != AccountStatus.Active && extenalAccount?.Status != AccountStatus.Pending)
					{
						msg = PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToDeletedAccount, cashAccount?.CashAccountCD);
					}
					else if (extenalAccount?.Status == AccountStatus.Pending)
					{
						e.Cache.RaiseExceptionHandling<APPayment.cashAccountID>(row, cashAccount?.CashAccountCD,
							new PXSetPropertyException(row, PXMessages.LocalizeFormatNoPrefix(Messages.CashAccountMappedToPendingAccount, cashAccount?.CashAccountCD), PXErrorLevel.Warning));
					}

					if (!string.IsNullOrEmpty(msg))
					{
						e.NewValue = cashAccount?.CashAccountCD;
						throw new PXSetPropertyException(row, msg, PXErrorLevel.Error);
					}
				}
			}
		}

		protected void _(Events.FieldUpdated<APPayment.paymentMethodID> e, PXFieldUpdated baseHandler)
		{
			baseHandler?.Invoke(e.Cache, e.Args);

			APPayment payment = (APPayment)e.Row;
			if (payment == null) return;

			PaymentMethod pm = Base.paymenttype.Current;
			if (pm != null)
			{
				APExternalPaymentProcessor extProcessor = APExternalPaymentProcessor.PK.Find(Base, pm.ExternalPaymentProcessorID);
				if (pm.PaymentType == PaymentMethodType.ExternalPaymentProcessor && pm.ExternalPaymentProcessorID != null)
				{
					if (payment.ExternalPaymentStatus == null)
					{
						e.Cache.SetValue<APRegister.pendingProcessing>(payment, payment?.DocType != APDocType.VoidCheck);
						APPayment.Events.Select(g => g.ProcessDocument).FireOn(Base, payment);
						e.Cache.SetValue<APPayment.clearDate>(payment, null);
						e.Cache.SetValue<APPayment.cleared>(payment, false);
						e.Cache.SetValue<APPayment.extRefNbr>(payment, null);
					}
					payment!.Printed = false;
				}
				else
				{
					e.Cache.SetValue<APRegister.pendingProcessing>(payment, false);
					APPayment.Events.Select(g => g.ProcessDocument).FireOn(Base, payment);
				}
			}
		}

		protected virtual void _(Events.RowSelected<APPayment> e, PXRowSelected baseHandler)
		{
			baseHandler?.Invoke(e.Cache, e.Args);

			APPayment? doc = e.Row as APPayment;
			if (doc == null) return;

			bool isVoidedPayment = doc?.DocType == APDocType.VoidCheck;

			PaymentMethod pm = Base.paymenttype.Current;
			bool isExternalPaymentProcessor = (pm?.PaymentType == PaymentMethodType.ExternalPaymentProcessor);
			bool isProcessedByExternalPaymentProcessor = isExternalPaymentProcessor && !string.IsNullOrEmpty(doc?.ExternalPaymentStatus);
			ExternalPaymentTrans.Cache.AllowSelect = isExternalPaymentProcessor && !isVoidedPayment;

			validatePayment.SetVisible(isExternalPaymentProcessor && !isVoidedPayment);
			validatePayment.SetEnabled(isProcessedByExternalPaymentProcessor && doc?.Voided != true);

			if (doc?.ExternalPaymentID != null && doc.Status.IsIn(APDocStatus.PendingProcessing, APDocStatus.Balanced))
			{
				e.Cache.AllowUpdate = false;
				e.Cache.AllowDelete = false;
				Base.Adjustments.Cache.AllowInsert = false;
				Base.Adjustments.Cache.AllowDelete = false;
				Base.Adjustments.Cache.AllowUpdate = false;

				if (!Base.IsApprovalRequired(doc))
				{
					e.Cache.AllowUpdate = true;
					var keepSet = new HashSet<string>
					{
						nameof(APPayment.DocDesc),
						nameof(APPayment.AdjFinPeriodID),
						nameof(APPayment.APAccountID),
						nameof(APPayment.APSubID),
					};

					foreach (string fieldName in e.Cache.Fields)
					{
						bool enabled = keepSet.Contains(fieldName) || e.Cache.Keys.Contains(fieldName);
						PXUIFieldAttribute.SetEnabled(e.Cache, e.Row, fieldName, enabled);
					}
				}
			}

			if (doc?.ExternalPaymentID != null)
			{
				bool voidOrCancel = PaymentStatus.CanVoid(doc.ExternalPaymentStatus) || PaymentStatus.CanCancel(doc.ExternalPaymentStatus);

				Base.voidCheck.SetEnabled(!(doc.ExternalPaymentCanceled == true || doc.ExternalPaymentIsVoidable == false)
					&& voidOrCancel);

				if (PaymentStatus.RequestVoiding(doc.ExternalPaymentStatus))
				{
					PXUIFieldAttribute.SetWarning<APPayment.externalPaymentStatus>(e.Cache, e.Row, Messages.PaymentShouldBeVoided);
				}

				if (doc?.ExternalPaymentIsVoidable == false && doc?.ExternalPaymentStatus.IsNotIn(PaymentStatus.Voided, PaymentStatus.VoidPending, PaymentStatus.FundingFailedVoid) == true)
				{
					PXUIFieldAttribute.SetVisible<APPayment.paymentCannotbeVoidedMessage>(e.Cache, e.Row, true);
				}

			}
			if (isExternalPaymentProcessor)
			{
				
				PXUIFieldAttribute.SetRequired<APPayment.extRefNbr>(e.Cache, false);
				PXUIFieldAttribute.SetEnabled<APPayment.extRefNbr>(e.Cache, doc, false);

				if (doc?.DocType.IsIn(APDocType.Check, APDocType.Prepayment, APDocType.VoidCheck) == true)
				{
					Base.Remittance_Address.Cache.AllowUpdate = false;
				}
			}
		}

		protected virtual void _(Events.RowPersisting<APPayment> e, PXRowPersisting baseHandler)
		{
			baseHandler?.Invoke(e.Cache, e.Args);

			APPayment? payment = e.Row as APPayment;
			if (payment == null) return;

			PaymentMethod pm = Base.paymenttype.Current;
			if (pm?.PaymentType == PaymentMethodType.ExternalPaymentProcessor && pm?.ExternalPaymentProcessorID != null)
			{
				if(payment.DocType.IsNotIn(APDocType.Check, APDocType.Prepayment, APDocType.VoidCheck))
				{
					throw new PXRowPersistingException(typeof(APPayment.docType).Name, payment.DocType, Messages.ExternalProcessorNotSupportedForDocType, APDocType.GetDisplayName(payment.DocType));
				}
				else if (Base.APSetup.Current?.MigrationMode == true)
				{
					throw new PXRowPersistingException(typeof(APPayment.paymentMethodID).Name, payment.PaymentMethodID, Messages.PaymentCannotBeCreatedInMigrationMode);
				}
			}
		}

		#endregion

		#region Actions
		private void StartAsyncOperationForPayment(APPayment payment, Func<APPaymentEntryEPPExt, APPayment, CancellationToken, Task> action)
		{
			var paymentCopy = (APPayment) Base.CurrentDocument.Cache.CreateCopy(payment);
			Base.LongOperationManager.StartAsyncOperation(cancellationToken => action(
				PXGraph.CreateInstance<APPaymentEntry>().FindImplementation<APPaymentEntryEPPExt>(),
				paymentCopy,
				cancellationToken
			));
		}

		public PXAction<APPayment> validatePayment = null!;
		[PXUIField(DisplayName = "Synchronize Payment", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable ValidatePayment(PXAdapter adapter)
		{
			APPayment? payment = Base.CurrentDocument.Current;
			if (payment != null)
			{
				StartAsyncOperationForPayment(payment, (ext, copy, cancellationToken) =>
					ext.UpdatePaymentDetailsAsync(copy, cancellationToken)
				);
			}
			return adapter.Get();
		}

		private async Task UpdatePaymentDetailsAsync(APPayment payment, CancellationToken cancellationToken)
		{
			Base.CurrentDocument.Current = payment;
			if (payment.CashAccountID == null)
				throw new PXException(Messages.FieldCannotBeEmpty, nameof(CashAccount));

			if (payment.ExternalPaymentID != null)
			{
				APPaymentProcessorOrganization organization = GetExternalOrganizationById(payment?.ExternalOrganizationID);
				APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, organization?.ExternalPaymentProcessorID);

				if (externalProcessor == null) return;

				PaymentProcessorManager manager = GetPaymentProcessorManager(externalProcessor.Type);
				var organizationUser = GetOrganizationUserData(organization.OrganizationID, null);

				await manager.UpdatePaymentDetailsAsync(externalProcessor, payment, organizationUser);
			}
			else
			{
				// Try search payment in external system using payment NoteID
				if (payment.PaymentMethodID != null)
				{
					var paymentMethod = PaymentMethod.PK.Find(Base, payment.PaymentMethodID);
					if (paymentMethod.PaymentType == PaymentMethodType.ExternalPaymentProcessor)
					{
						var latestTransaction = GetLatestTransactionForPayment(paymentMethod.ExternalPaymentProcessorID, payment);
						if (latestTransaction != null && latestTransaction.TransactionState == PaymentTransactionState.Open)
						{
							APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, paymentMethod.ExternalPaymentProcessorID);
							CashAccount cashAccount = CashAccount.PK.Find(Base, payment.CashAccountID);
							GL.Branch branch = GL.Branch.PK.Find(Base, cashAccount?.BranchID);
							PaymentProcessorManager manager = GetPaymentProcessorManager(externalProcessor.Type);
							var organizationUser = GetOrganizationUserData(branch.OrganizationID, null);

							await manager.UpdatePaymentDetailsAsync(externalProcessor, payment, organizationUser);
						}
						else
						{
							payment.ExternalPaymentStatus = null;
							Base.Document.Update(payment);
							Base.Save.Press();
						}
					}
				}
			}
		}

		private async Task CancelPaymentInEPPAsync(APPayment payment, CancellationToken cancellationToken)
		{
			Base.CurrentDocument.Current = payment;

			if (payment?.ExternalPaymentID != null)
			{
				APPaymentProcessorOrganization organization = GetExternalOrganizationById(payment?.ExternalOrganizationID);
				APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, organization?.ExternalPaymentProcessorID);

				if (externalProcessor == null) return;

				PaymentProcessorManager manager = GetPaymentProcessorManager(externalProcessor.Type);
				var organizationUser = GetOrganizationUserData(organization.OrganizationID, null);

				await manager.CancelPaymentAsync(externalProcessor, payment, organizationUser);
			}
		}

		private Task VoidPaymentInEPPAsync(APPayment payment, CancellationToken cancellationToken)
			=> VoidPaymentInEPPAsync(payment, userID: null, cancellationToken);

		//TODO: inline, as userID is never passed
		private async Task VoidPaymentInEPPAsync(APPayment payment, Guid? userID, CancellationToken cancellationToken)
		{
			Base.CurrentDocument.Current = payment;

			if (payment?.ExternalPaymentID != null)
			{
				APPaymentProcessorOrganization organization = GetExternalOrganizationById(payment?.ExternalOrganizationID);
				APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, organization?.ExternalPaymentProcessorID);

				if (externalProcessor == null) return;

				PaymentProcessorManager manager = GetPaymentProcessorManager(externalProcessor.Type);

				var organizationUser = GetOrganizationUserData(organization?.OrganizationID, userID);

				await manager.VoidPaymentAsync(externalProcessor, payment, organizationUser);
			}
		}

		public delegate IEnumerable VoidCheckDelegate(PXAdapter adapter);
		/// Overrides <seealso cref="APPaymentEntry.VoidCheck(PXAdapter)"/>
		[PXOverride]
		public IEnumerable VoidCheck(PXAdapter adapter,
			VoidCheckDelegate base_VoidCheck) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (Base.Document.Current != null)
			{
				APPayment document = Base.Document.Current;
				PaymentMethod pm = Base.paymenttype.Current;
				APExternalPaymentProcessor extProcessor = APExternalPaymentProcessor.PK.Find(Base, pm?.ExternalPaymentProcessorID);

				if (pm?.PaymentType == PaymentMethodType.ExternalPaymentProcessor && pm?.ExternalPaymentProcessorID != null
					&& extProcessor?.IsActive == true)
				{
					bool voided = PaymentStatus.IsVoided(document.ExternalPaymentStatus);

					if (!voided && document.ExternalPaymentIsVoidable == true && document.ExternalPaymentCanceled == false)
					{
						if (PaymentStatus.CanCancel(document.ExternalPaymentStatus) == true)
						{
							StartAsyncOperationForPayment(document, (ext, copy, cancellationToken) =>
								ext.CancelPaymentInEPPAsync(copy, cancellationToken)
							);
						}
						else if (PaymentStatus.CanVoid(document.ExternalPaymentStatus) == true)
						{
							StartAsyncOperationForPayment(document, (ext, copy, cancellationToken) =>
								ext.VoidPaymentInEPPAsync(copy, cancellationToken)
							);
						}
					}
					else
						return base_VoidCheck(adapter);
				}
				else
					return base_VoidCheck(adapter);
			}

			return adapter.Get();
		}

		#endregion

		internal async Task ProcessPaymentInEPPAsync(APExternalPaymentProcessor processor, APPayment payment, int? organizationId, Guid? userId = null)
		{
			if (payment != null)
			{
				try
				{
					PaymentProcessorManager manager = GetPaymentProcessorManager(processor.Type);
					var organizationUser = GetOrganizationUserData(organizationId, userId);
					await manager.ProcessPaymentAsync(processor, payment, organizationUser);
				}
				catch (Exception ex)
				{
					throw new PXException(ex.Message.ToString());
				}
			}
		}

		#region Public Methods

		public virtual APPaymentProcessorPaymentTran UpdatePayment(APPaymentProcessorOrganization extOrganization,
			APPayment apPayment,
			ExternalPayment paymentInfo,
			APPaymentProcessorPaymentTran? tran = null)
		{
			apPayment.ExternalPaymentStatus = paymentInfo?.SingleStatus;
			apPayment.ExternalPaymentDisbursementType = paymentInfo?.DisbursementType;
			apPayment.ExternalPaymentBatchNbr = paymentInfo?.DisbursementInfo?.BatchNumber ?? apPayment.ExternalPaymentBatchNbr;
			apPayment.ExternalPaymentTraceNbr = paymentInfo?.DisbursementInfo?.TraceNumber ?? apPayment.ExternalPaymentTraceNbr;
			apPayment.ExternalPaymentSentDate = paymentInfo?.DisbursementInfo?.SentDate ?? apPayment.ExternalPaymentSentDate;
			apPayment.ExternalPaymentUpdateTime = paymentInfo?.UpdatedTime ?? apPayment.ExternalPaymentUpdateTime;
			apPayment.ExternalPaymentCheckNbr = paymentInfo?.DisbursementInfo?.CheckNumber ?? apPayment.ExternalPaymentCheckNbr;
			apPayment.ExternalPaymentCardNbr = paymentInfo?.DisbursementInfo?.CardNumber ?? apPayment.ExternalPaymentCardNbr;

			if (string.IsNullOrEmpty(apPayment.ExtRefNbr) && !string.IsNullOrEmpty(paymentInfo?.ConfirmationNumber))
			{
				apPayment.ExtRefNbr = paymentInfo?.ConfirmationNumber;
			}

			APPaymentProcessorPaymentTran paymentTran = ConvertPaymentResponse(extOrganization, apPayment, paymentInfo, tran);
			paymentTran = ExternalPaymentTrans.Update(paymentTran);

			ClearPayment(apPayment, paymentTran);

			Base.Document.Current = Base.Document.Search<APPayment.refNbr>(apPayment.RefNbr, apPayment.DocType);
			Base.Document.Update(apPayment);
			Base.Save.Press();
			return paymentTran;
		}

		public virtual APPayment UpdatePaymentDate(APPayment apPayment, DateTime paymentDate)
		{
			FinPeriod adjFinPeriod = Base.FinPeriodRepository.FindFinPeriodByDate(paymentDate, PXAccess.GetParentOrganizationID(apPayment.BranchID));

			if (adjFinPeriod?.Status == FinPeriod.status.Inactive)
			{
				throw new FiscalPeriodInactiveException(PXMessages.LocalizeFormatNoPrefix(GL.Messages.FinPeriodIsInactiveInCompany,
					FinPeriodIDFormattingAttribute.FormatForError(adjFinPeriod.FinPeriodID), PXAccess.GetOrganizationCD(adjFinPeriod.OrganizationID)));
			}

			apPayment.AdjDate = paymentDate.Date;
			apPayment.FinPeriodID = adjFinPeriod?.FinPeriodID;

			Base.Document.Current = Base.Document.Search<APPayment.refNbr>(apPayment.RefNbr, apPayment.DocType);
			Base.Document.Update(apPayment);
			Base.Save.Press();

			return apPayment;
		}

		public virtual void UpdatePaymentForCreatePayment(APPaymentProcessorOrganization extOrganization,
			APPayment payment,
			APPaymentProcessorPaymentTran tran,
			ExternalPayment paymentInfo)
		{
			payment.ExternalPaymentID = paymentInfo.Id;
			payment.ExternalOrganizationID = extOrganization.ExternalOrganizationID;

			UpdatePayment(extOrganization, payment, paymentInfo, tran);
		}

		public virtual void UpdatePaymentForCancelRequest(APPaymentProcessorOrganization extOrganization, APPayment payment, ExternalPayment paymentInfo)
		{
			payment.ExternalPaymentCanceled = true;

			UpdatePayment(extOrganization, payment, paymentInfo);
		}

		public virtual void UpdatePaymentForVoidRequest(APPaymentProcessorOrganization extOrganization, APPayment payment, ExternalPayment paymentInfo)
		{
			payment.ExternalPaymentIsVoidable = paymentInfo.IsVoided;

			APPaymentProcessorPaymentTran paymentTran = UpdatePayment(extOrganization, payment, paymentInfo);

			CheckAndChangePaymentStatus(Base.Document.Current, paymentTran);

			if (paymentInfo.IsVoided == false)
			{
				throw new PXException(Messages.PaymentCannotbeVoided);
			}
		}

		public virtual void UpdatePaymentForPaymentDetail(APPaymentProcessorOrganization extOrganization, APPayment payment, ExternalPayment response)
		{
			var latestTransaction = GetLatestTransactionForPayment(extOrganization.ExternalPaymentProcessorID, payment);

			if (response != null)
			{
				if (payment.ExternalPaymentID is null)
					payment.ExternalPaymentID = response.Id;

				if (payment.ExternalOrganizationID is null)
					payment.ExternalOrganizationID = extOrganization.ExternalOrganizationID;

				APPaymentProcessorPaymentTran paymentTran = latestTransaction != null && latestTransaction.TransactionState == PaymentTransactionState.Open
					? UpdatePayment(extOrganization, payment, response, latestTransaction)
					: UpdatePayment(extOrganization, payment, response, null);
				CheckAndChangePaymentStatus(Base.Document.Current, paymentTran);
			}
			else
			{
				latestTransaction.TransactionState = PaymentTransactionState.Error;
				FinalizeUnsuccessfulTransaction(payment, latestTransaction, Messages.PaymentNotFound);
			}
		}

		public virtual APPaymentProcessorPaymentTran? StartNewTransaction(APExternalPaymentProcessor externalPaymentProcessor, APPayment apPayment)
		{
			if (apPayment == null || externalPaymentProcessor == null)
				return null;

			var paymentTran = new APPaymentProcessorPaymentTran()
			{
				TransactionState = PaymentTransactionState.Open,
				ExternalPaymentProcessorID = externalPaymentProcessor.ExternalPaymentProcessorID,
				RefNbr = apPayment.RefNbr,
				DocType = apPayment.DocType,
				TransactionNumber = apPayment.NoteID?.ToString("N")
			};
			paymentTran = ExternalPaymentTrans.Insert(paymentTran);

			apPayment.ExternalPaymentStatus = PaymentStatus.Undefined;
			Base.Document.Current = Base.Document.Search<APPayment.refNbr>(apPayment.RefNbr, apPayment.DocType);
			Base.Document.Update(apPayment);
			Base.Save.Press();

			CheckAndChangePaymentStatus(Base.Document.Current, paymentTran);
			return paymentTran;
		}

		public virtual void FinalizeUnsuccessfulTransaction(APPayment apPayment, APPaymentProcessorPaymentTran paymentTran, string? comment)
		{
			if (paymentTran.TransactionState == PaymentTransactionState.Error && apPayment.ExternalPaymentID is null)
				apPayment.ExternalPaymentStatus = null;
			else
				apPayment.ExternalPaymentStatus = PaymentStatus.Undefined;

			paymentTran.ExternalComment = comment;
			ExternalPaymentTrans.Update(paymentTran);
			Base.Document.Current = Base.Document.Search<APPayment.refNbr>(apPayment.RefNbr, apPayment.DocType);
			Base.Document.Update(apPayment);
			Base.Save.Press();
			CheckAndChangePaymentStatus(Base.Document.Current, paymentTran);
		}

		public virtual void UpdatePaymentFromWebhook(APPayment apPayment, APPaymentProcessorPaymentTran paymentTran)
		{
			IFinPeriod organizationFinPeriod = Base.FinPeriodRepository.GetByID(apPayment.AdjFinPeriodID, PXAccess.GetParentOrganizationID(apPayment.BranchID));
			PX.Objects.Common.ProcessingResult result = Base.FinPeriodUtils.CanPostToPeriod(organizationFinPeriod, typeof(FinPeriod.aPClosed));

			if (!result.IsSuccess)
			{
				throw new PXException(result.GetGeneralMessage());
			}

			ExternalPaymentTrans.Insert(paymentTran);
			apPayment.ExternalPaymentStatus = paymentTran?.Status ?? apPayment.ExternalPaymentStatus;
			apPayment.ExternalPaymentUpdateTime = paymentTran?.ExternalUpdatedDateTime ?? apPayment.ExternalPaymentUpdateTime;
			apPayment.ExternalPaymentDisbursementType = paymentTran?.DisbursementType ?? apPayment.ExternalPaymentDisbursementType;
			ClearPayment(apPayment, paymentTran);

			Base.Document.Current = Base.Document.Search<APPayment.refNbr>(apPayment.RefNbr, apPayment.DocType);
			Base.Document.Update(apPayment);
			Base.Save.Press();

			CheckAndChangePaymentStatus(Base.Document.Current, paymentTran);
		}

		public virtual void ClearPayment(APPayment apPayment, APPaymentProcessorPaymentTran? paymentTran)
		{
			bool fundMoves = PaymentStatus.FundsMoved(paymentTran?.Status);

			if (fundMoves)
			{
				if (apPayment.Cleared == false)
				{
					apPayment.Cleared = true;
					apPayment.ClearDate = paymentTran?.ProcessDate ?? apPayment?.AdjDate;
				}
			}
			else
			{
				apPayment.Cleared = false;
				apPayment.ClearDate = null;
			}
		}

		public virtual void CheckAndChangePaymentStatus(APPayment apPayment, APPaymentProcessorPaymentTran? paymentTran)
		{
			if (paymentTran == null || apPayment == null)
				return;

			bool isFundsMoved = PaymentStatus.FundsMoved(paymentTran.Status);
			bool isDisbursed = PaymentStatus.IsDisbursed(paymentTran.Status);
			bool isVoided = PaymentStatus.IsVoided(paymentTran.Status);
			bool isCancelled = PaymentStatus.IsCanceled(paymentTran.Status);
			bool isRequestVoid = PaymentStatus.RequestVoiding(paymentTran.Status);

			if (apPayment.Released == false)
			{
				if (isFundsMoved || isDisbursed)
				{
					if (apPayment.PendingProcessing == true)
					{
						Base.Document.Update(apPayment);

						APPayment.Events.Select(g => g.ProcessDocument).FireOn(Base, (APPayment)apPayment);// To Balance status
						Base.Document.Cache.Update(apPayment);

						Base.Save.Press();
					}
					ReleasePayment(apPayment);
				}
				else if (isVoided || isCancelled)
				{
					apPayment.ExternalPaymentIsVoidable = isVoided ? isVoided : apPayment.ExternalPaymentIsVoidable;
					apPayment.ExternalPaymentCanceled = isCancelled;
					VoidUnreleasedPayment(apPayment);
				}
			}

			if (apPayment.Released == true && isVoided)
			{
				VoidPayment(apPayment);
			}
		}

		protected virtual void VoidUnreleasedPayment(APPayment apPayment)
		{
			apPayment.Voided = true;
			apPayment.OpenDoc = false;
			apPayment.Hold = false;
			apPayment.CuryDocBal = 0m;
			apPayment.DocBal = 0m;

			foreach (APAdjust adjustment in Base.Adjustments_Raw.Select())
			{
				adjustment.Voided = true;
				Base.Adjustments_Raw.Update(adjustment);
			}
			Base.Document.Update(apPayment);

			APPayment.Events.Select(g => g.VoidDocument).FireOn(Base, (APPayment)apPayment);
			Base.Document.Cache.Update(apPayment);

			Base.Save.Press();
		}

		protected virtual void ReleasePayment(APPayment apPayment)
		{
			Base.Document.Current = Base.Document.Search<APPayment.refNbr>(apPayment.RefNbr, apPayment.DocType);
			Base.Document.Update(apPayment);
			Base.Save.Press();

			APDocumentRelease.ReleaseDoc(new List<APRegister> { apPayment }, false);
		}

		protected virtual void VoidPayment(APPayment apPayment)
		{
			PXAdapter adapter = CreateAdapterWithDummyView(Base, apPayment);

			Base.Document.Current = Base.Document.Search<APPayment.refNbr>(apPayment.RefNbr, apPayment.DocType);
			Base.Save.Press();

			APPayment afterVoidDoc = Base.VoidCheck(adapter).RowCast<APPayment>().FirstOrDefault();
			Base.Save.Press();
		}

		public static PXAdapter CreateAdapterWithDummyView(APPaymentEntry graph, APPayment doc)
		{
			var dummyView = new PXView.Dummy(graph, graph.Document.View.BqlSelect,
				new List<object>() { doc });
			return new PXAdapter(dummyView);
		}

		public virtual APPaymentProcessorPaymentTran ConvertPaymentResponse(APPaymentProcessorOrganization extOrganization,
			APPayment payment,
			ExternalPayment? response,
			APPaymentProcessorPaymentTran? tran = null)
		{
			var paymentTran = tran ?? new APPaymentProcessorPaymentTran();
			paymentTran.ExternalPaymentProcessorID = extOrganization.ExternalPaymentProcessorID;
			paymentTran.DocType = payment.DocType;
			paymentTran.RefNbr = payment.RefNbr;
			paymentTran.ExternalPaymentID = response?.Id;
			paymentTran.Status = response?.SingleStatus;
			paymentTran.ExternalUserID = response?.CreatedBy;
			paymentTran.ProcessDate = response?.ProcessDate;
			paymentTran.FundingAcctID = response?.FundingAccountId;
			paymentTran.DisbursementType = response?.DisbursementType;
			paymentTran.DisbursementAmount = response?.Amount;
			paymentTran.ExternalVendorID = response?.VendorId;
			paymentTran.TransactionNumber = response?.TransactionNumber;
			paymentTran.ExternalUpdatedDateTime = response?.UpdatedTime;
			paymentTran.DisbursementArriveDate = response?.DisbursementInfo?.ArrivesBy;
			paymentTran.ExternalComment = response?.Type + ": " + response?.ConfirmationNumber;

			if (payment.ExternalPaymentID != null)
				paymentTran.TransactionState = PaymentTransactionState.Successful;

			return paymentTran;
		}

		public virtual List<APAdjust> GetPaymentAdjustments(APPayment payment)
		{
			return PXSelectGroupBy<APAdjust,
				Where<APAdjust.adjgDocType, Equal<Required<APAdjust.adjgDocType>>,
					And<APAdjust.adjgRefNbr, Equal<Required<APAdjust.adjgRefNbr>>>>,
				Aggregate<
					GroupBy<APAdjust.adjdDocType,
						GroupBy<APAdjust.adjdRefNbr,
							Sum<APAdjust.curyAdjgAmt>>>>>
				.Select(Base, payment.DocType, payment.RefNbr).RowCast<APAdjust>().ToList();
		}

		public virtual List<POAdjust> GetPOAdjustments(APPayment payment)
		{
			return PXSelectGroupBy<POAdjust,
				Where<POAdjust.adjgDocType, Equal<Required<POAdjust.adjgDocType>>,
					And<POAdjust.adjgRefNbr, Equal<Required<POAdjust.adjgRefNbr>>>>,
				Aggregate<
					GroupBy<POAdjust.adjdOrderType,
						GroupBy<POAdjust.adjdOrderNbr,
							Sum<POAdjust.curyAdjgAmt>>>>>
				.Select(Base, payment.DocType, payment.RefNbr).RowCast<POAdjust>().ToList();
		}

		public virtual List<APTran> GetCashPurchaseAdjustments(APPayment payment)
		{
			return PXSelectGroupBy<APTran,
				Where<APTran.tranType, Equal<Required<APTran.tranType>>,
					And<APTran.refNbr, Equal<Required<APTran.refNbr>>>>,
				Aggregate<
					GroupBy<APTran.tranType,
						GroupBy<APTran.refNbr,
							Sum<APTran.lineAmt>>>>>
				.Select(Base, payment.DocType, payment.RefNbr).RowCast<APTran>().ToList();
		}

		public virtual APPaymentProcessorBill GetExternalPaymentProcessorBill(APExternalPaymentProcessor ePP, int? organizationID, string docType, string refNbr)
		{
			return SelectFrom<APPaymentProcessorBill>
				.Where<APPaymentProcessorBill.externalPaymentProcessorID.IsEqual<@P.AsString>
					.And<APPaymentProcessorBill.organizationID.IsEqual<@P.AsInt>
					.And<PX.Data.BQL.RTrim<APPaymentProcessorBill.docType>.IsEqual<@P.AsString>>
					.And<APPaymentProcessorBill.refNbr.IsEqual<@P.AsString>>>>
				.View
				.Select(Base, ePP?.ExternalPaymentProcessorID, organizationID, docType, refNbr);
		}

		public virtual APPaymentProcessorUser GetExternalOrganizationUser(int? organizationID, string eppID,
			string externalUserID)
		{
			return SelectFrom<APPaymentProcessorUser>
				.Where<APPaymentProcessorUser.externalPaymentProcessorID.IsEqual<@P.AsString>
					.And<APPaymentProcessorUser.organizationID.IsEqual<@P.AsInt>
					.And<APPaymentProcessorUser.externalUserID.IsEqual<@P.AsString>>>>
				.View
				.Select(Base, eppID, organizationID, externalUserID);
		}

		public virtual APPaymentProcessorOrganization GetExternalOrganizationById(string? externalOrgId)
		{
			APPaymentProcessorOrganization organization = SelectFrom<APPaymentProcessorOrganization>
				.Where<APPaymentProcessorOrganization.externalOrganizationID.IsEqual<@P.AsString>>
				.View
				.Select(Base, externalOrgId).FirstOrDefault();
			return organization;
		}

		public virtual APPaymentProcessorPaymentTran GetLatestTransactionForPayment(string? externalPaymentProcessorId, APPayment payment)
		{
			var tran = SelectFrom<APPaymentProcessorPaymentTran>
				.Where<APPaymentProcessorPaymentTran.externalPaymentProcessorID.IsEqual<@P.AsString>
				.And<APPaymentProcessorPaymentTran.refNbr.IsEqual<@P.AsString>
				.And<APPaymentProcessorPaymentTran.docType.IsEqual<@P.AsString>>>>
				.OrderBy<APPaymentProcessorPaymentTran.tranNbr.Desc>
				.View
				.SelectWindowed(Base, 0, 1, externalPaymentProcessorId, payment.RefNbr, payment.DocType)
				.RowCast<APPaymentProcessorPaymentTran>()
				.FirstOrDefault();
			return tran;
		}

		protected virtual PaymentProcessorManager GetPaymentProcessorManager(string type)
		{
			return PaymentProcessorManagerProvider(type);
		}

		private OrganizationUserData GetOrganizationUserData(int? organizationId, Guid? userId)
		{
			var organizationUser = new OrganizationUserData();
			organizationUser.OrganizationId = organizationId;
			organizationUser.UserId = userId;
			return organizationUser;
		}
		#endregion
	}
}
