using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.AR.CCPaymentProcessing;
using PX.Objects.AR.CCPaymentProcessing.Helpers;
using PX.Objects.AR.CCPaymentProcessing.Interfaces;
using PX.Objects.AR.GraphExtensions;
using PX.Objects.AR.Repositories;
using PX.Objects.BQLConstants;
using PX.Objects.CC.Common;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.Extensions.PaymentTransaction;

using ARStandalone = PX.Objects.AR.Standalone;
using BAccount = PX.Objects.CA.Light.BAccount;
using Location = PX.Objects.CA.Light.Location;

namespace PX.Objects.CA
{
	public class CCBatchMaint : PXGraph<CCBatchMaint>
	{
		#region Internal Types Definition
		internal enum StatusMatchingResult
		{
			NoMatch,
			Match,
			SuccessMatch,
			NoMatchSkipValidation,
			VoidPaymentWithoutVoidTransaction
		}
		#endregion

		#region Selects
		public PXSelect<CCBatch> BatchView;

		public PXSelect<CCBatchStatistics, Where<CCBatchStatistics.batchID, Equal<Current<CCBatch.batchID>>>> CardTypeSummary;

		public PXSelectJoin<CCBatchTransaction,
			LeftJoin<ARPayment, On<CCBatchTransaction.docType, Equal<ARPayment.docType>,
				And<CCBatchTransaction.refNbr, Equal<ARPayment.refNbr>>>>,
			Where<CCBatchTransaction.batchID, Equal<Current<CCBatch.batchID>>>> Transactions;

		public PXSelect<CCBatchTransactionAlias1, Where<CCBatchTransactionAlias1.batchID, Equal<Current<CCBatch.batchID>>,
			And<CCBatchTransactionAlias1.processingStatus, Equal<CCBatchTranProcessingStatusCode.missing>>>> MissingTransactions;

		public PXSelectJoin<CCBatchTransactionAlias2,
			InnerJoin<ARPayment, On<ARPayment.docType, Equal<CCBatchTransactionAlias2.docType>,
				And<ARPayment.refNbr, Equal<CCBatchTransactionAlias2.refNbr>>>,
			InnerJoin<CCProcessingCenter, On<CCProcessingCenter.processingCenterID, Equal<Current<CCBatch.processingCenterID>>>>>,
			Where<CCBatchTransactionAlias2.batchID, Equal<Current<CCBatch.batchID>>,
				And<Where<ARPayment.depositAsBatch, Equal<boolFalse>,
					Or2<Where<ARPayment.deposited, Equal<boolTrue>,
						And<Where<ARPayment.depositNbr, IsNull, Or<IsNull<ARPayment.depositNbr, EmptyString>, NotEqual<IsNull<Current<CCBatch.depositNbr>, EmptyString>>>>>>,
					Or<NotExists<Select<CashAccountDeposit,
						Where<CashAccountDeposit.cashAccountID, Equal<CCProcessingCenter.depositAccountID>,
							And<CashAccountDeposit.depositAcctID, Equal<ARPayment.cashAccountID>,
							And<Where<CashAccountDeposit.paymentMethodID, Equal<ARPayment.paymentMethodID>,
									Or<CashAccountDeposit.paymentMethodID, Equal<BQLConstants.EmptyString>>>>>>>>>>>>>> ExcludedFromDepositTransactions;

		public PXSelect<ExternalTransaction> ExternalTransactions;
		public PXSelect<ARPayment> Payment;

		public PXSelect<CCProcessingCenter,
			Where<CCProcessingCenter.processingCenterID,
				Equal<Current<CCBatch.processingCenterID>>>> ProcessingCenter;
		#endregion

		#region Actions
		public PXSave<CCBatch> Save;
		public PXCancel<CCBatch> Cancel;
		public PXFirst<CCBatch> First;
		public PXPrevious<CCBatch> Previous;
		public PXNext<CCBatch> Next;
		public PXLast<CCBatch> Last;

		public PXAction<CCBatch> createDeposit;
		[PXUIField(DisplayName = "Create Deposit", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable CreateDeposit(PXAdapter adapter)
		{
			if (BatchView.Current != null)
			{
				CCProcessingCenter procCenter = ProcessingCenter.SelectSingle();

				if (procCenter.DepositAccountID == null)
				{
					throw new PXException(PXMessages.LocalizeFormatNoPrefix(Messages.SpecifyActiveDepositAccountInProcessingCenter, procCenter.ProcessingCenterID));
				}
				else
				{
					CashAccount depositAccount = CashAccount.PK.Find(this, procCenter.DepositAccountID);
					if (depositAccount?.Active != true)
					{
						throw new PXException(PXMessages.LocalizeFormatNoPrefix(Messages.SpecifyActiveDepositAccountInProcessingCenter, procCenter.ProcessingCenterID));
					}
				}

				CreateDepositProc(adapter.MassProcess);

				this.Save.Press();
			}
			return adapter.Get();
		}

		private List<CCBatchTransactionAlias1> SelectedMissingTransactions(int? batchID, out bool allSelected)
		{
			allSelected = true;
			var selectedLines = new List<CCBatchTransactionAlias1>();
			foreach (CCBatchTransactionAlias1 row in MissingTransactions.Cache.Cached)
			{
				if (row.BatchID != batchID) continue;
				if (row.SelectedToHide == true)
				{
					selectedLines.Add(row);
				}
				else
				{
					allSelected = false;
				}
			}
			return selectedLines;
		}

		public PXAction<CCBatch> record;
		[PXUIField(DisplayName = "Record", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton(PopupCommand = nameof(refreshGraph))]
		public virtual IEnumerable Record(PXAdapter adapter)
		{
			var batch = BatchView.Current;
			if (batch == null)
				return adapter.Get();

			var selectedLines = SelectedMissingTransactions(batch.BatchID, out var _);
			if (selectedLines.Count() > 1)
			{
				throw new PXException(Messages.SelectOnlyOneTransaction);
			}

			Save.Press();

			CCBatchTransaction tran = selectedLines.First();
			switch (tran.SettlementStatus)
			{
				case CCBatchTranSettlementStatusCode.SettledSuccessfully:
					{
						var documentGraph = PXGraph.CreateInstance<ARPaymentEntry>();
						CreatePayment(documentGraph, batch, tran, ARDocType.Payment);
						throw new PXRedirectRequiredException(documentGraph, Messages.ViewDocument)
						{
							Mode = PXBaseRedirectException.WindowMode.NewWindow
						};
					}
				case CCBatchTranSettlementStatusCode.RefundSettledSuccessfully:
					{
						var documentGraph = PXGraph.CreateInstance<ARPaymentEntry>();
						CreatePayment(documentGraph, batch, tran, ARDocType.Refund);
						throw new PXRedirectRequiredException(documentGraph, Messages.ViewDocument)
						{
							Mode = PXBaseRedirectException.WindowMode.NewWindow
						};
					}
				case CCBatchTranSettlementStatusCode.Voided:
				case CCBatchTranSettlementStatusCode.Rejected:
					{
						string docType = tran.DocType, refNbr = tran.RefNbr;
						if (docType == null || refNbr == null)
						{
							var extTran = GetExternalTransaction(batch.ProcessingCenterID, tran.PCTranNumber);
							docType = extTran?.DocType;
							refNbr = extTran?.RefNbr;
						}

						if (docType == null || refNbr == null)
						{
							throw new PXException(Messages.CantRecordRejectionOrVoid);
						}

						var documentGraph = GetDocumentGraph(docType, refNbr);
						if (documentGraph is ARPaymentEntry paymentGraph)
						{
							ValidateDocumentOnRecord(paymentGraph.Document.Current, tran);

							using (new SettlementProcessScope(tran.SettlementStatus))
							{
								paymentGraph.VoidCheck(adapter);
							}
							SetIsRejection(paymentGraph.Document.Current?.GetExtension<Payment>(), tran.SettlementStatus);
						}
						else if (documentGraph is ARCashSaleEntry cashSaleGraph)
						{
							ValidateDocumentOnRecord(cashSaleGraph.Document.Current, tran);

							using (new SettlementProcessScope(tran.SettlementStatus))
							{
								cashSaleGraph.VoidCheck(adapter);
							}
							SetIsRejection(cashSaleGraph.Document.Current?.GetExtension<Payment>(), tran.SettlementStatus);
						}
						throw new PXRedirectRequiredException(documentGraph, Messages.ViewDocument)
						{
							Mode = PXBaseRedirectException.WindowMode.NewWindow
						};
					}
			}
			return adapter.Get();
		}

		private void SetIsRejection(Payment payment, string code)
		{
			if (payment == null)
				return;
			payment.IsRejection = code == CCBatchTranSettlementStatusCode.Rejected;
		}

		public PXAction<CCBatch> refreshGraph;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		protected virtual IEnumerable RefreshGraph(PXAdapter adapter)
		{
			return Cancel.Press(adapter);
		}

		private void CreatePayment(ARPaymentEntry te, CCBatch batch, CCBatchTransaction batchTran, string arDocType)
		{
			var extension = te.GetExtension<ARPaymentEntryPaymentTransaction>();
			var inputInfo = extension?.InputPmtInfo?.Current;
			if (inputInfo != null)
				inputInfo.PCTranNumber = batchTran.PCTranNumber;

			var paymentCache = te.Caches[typeof(ARPayment)];

			var doc = new ARPayment();
			doc.DocType = arDocType;
			doc = te.Document.Insert(doc);

			var repo = new CustomerPaymentMethodRepository(this);
			var cpmData = repo.GetCustomerPaymentMethodWithProfileDetail(batch.ProcessingCenterID, batchTran.PCCustomerID, batchTran.PCPaymentProfileID);
			if (cpmData != null)
			{
				var (cpm, _) = cpmData;
				paymentCache.SetValueExt<ARPayment.customerID>(doc, cpm.BAccountID);
				paymentCache.SetValueExt<ARPayment.paymentMethodID>(doc, cpm.PaymentMethodID);
				paymentCache.SetValueExt<ARPayment.pMInstanceID>(doc, cpm.PMInstanceID);
			}
			else
			{
				doc.NewCard = true;
				var cpm = GetCPM(this, batch.ProcessingCenterID, batchTran.PCCustomerID);
				paymentCache.SetValueExt<ARPayment.customerID>(doc, cpm?.BAccountID);
			}

			paymentCache.SetValueExt<ARPayment.processingCenterID>(doc, batch.ProcessingCenterID);
			paymentCache.SetValueExt<ARPayment.curyOrigDocAmt>(doc, batchTran.Amount);
		}

		private CustomerPaymentMethod GetCPM(PXGraph graph, string processingCenterID, string pcCustomerID)
		{
			var query = new PXSelectReadonly<CustomerPaymentMethod,
				Where<CustomerPaymentMethod.cCProcessingCenterID, Equal<Required<CustomerPaymentMethod.cCProcessingCenterID>>,
					And<CustomerPaymentMethod.customerCCPID, Equal<Required<CustomerPaymentMethod.customerCCPID>>>>>(graph);

			return query.SelectSingle(processingCenterID, pcCustomerID);
		}

		public PXAction<CCBatch> hide;
		[PXUIField(DisplayName = "Hide", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable Hide(PXAdapter adapter)
		{
			var batch = BatchView.Current;
			if (batch == null)
				return adapter.Get();

			var selectedLines = SelectedMissingTransactions(batch.BatchID, out bool hideAll);
			if (selectedLines.Any())
			{
				WebDialogResult wdr =
					MissingTransactions.Ask(
						Messages.ThisTransactionWillBeExcludedProceed,
						MessageButtons.YesNo);

				if (wdr == WebDialogResult.Yes)
				{
					foreach (var tran in selectedLines)
					{
						tran.ProcessingStatus = CCBatchTranProcessingStatusCode.Hidden;
						tran.SelectedToHide = false;
						this.MissingTransactions.Update(tran);
					}

					if (hideAll && batch.Status == CCBatchStatusCode.PendingReview)
					{
						batch.Status = CCBatchStatusCode.Processed;
					}

					this.Actions.PressSave();
				}
			}

			Transactions.View.Cache.Clear();
			Transactions.View.Cache.ClearQueryCache();

			return adapter.Get();
		}

		public PXAction<CCBatch> unhide;
		[PXUIField(DisplayName = "Unhide", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable Unhide(PXAdapter adapter)
		{
			var batch = BatchView.Current;
			if (batch == null)
				return adapter.Get();

			var selectedLines = new List<CCBatchTransaction>();
			foreach (CCBatchTransaction row in Transactions.Cache.Cached)
			{
				if (row.BatchID != batch.BatchID) continue;
				if (row.SelectedToUnhide == true)
					selectedLines.Add(row);
			}

			if (selectedLines.Any())
			{
				foreach (var tran in selectedLines)
				{
					tran.ProcessingStatus = CCBatchTranProcessingStatusCode.Missing;
					tran.SelectedToUnhide = false;
					Transactions.Update(tran);
				}

				if (batch.Status == CCBatchStatusCode.Processed)
				{
					batch.Status = CCBatchStatusCode.PendingReview;
				}

				this.Actions.PressSave();
			}

			return adapter.Get();
		}

		public PXAction<CCBatch> repeatMatching;
		[PXUIField(DisplayName = "Match", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable RepeatMatching(PXAdapter adapter)
		{
			MissingTransactions.View.Cache.Clear();
			MissingTransactions.View.Cache.ClearQueryCache();

			var batch = BatchView.Current;
			if (batch != null)
			{
				bool fullyProcessed = MatchTransactions();
				if (fullyProcessed && batch.Status != CCBatchStatusCode.Deposited)
				{
					batch.Status = CCBatchStatusCode.Processed;
					BatchView.UpdateCurrent();
					Save.Press();
				}
			}

			return adapter.Get();
		}

		private void CreateDepositProc(bool isMassProcess)
		{
			CCBatch batch = BatchView.Current;
			CADepositEntry cadGraph = PXGraph.CreateInstance<CADepositEntry>();

			var paymentsToAdd = new List<PaymentInfo>();
			var chargesToAdd = new List<KeyValuePair<string, CCBatchTransaction>>();

			PXSelectBase<Light.ARPayment> paymentSelect = new PXSelectJoin<Light.ARPayment,
				LeftJoin<CADepositDetail, On<CADepositDetail.origDocType, Equal<Light.ARPayment.docType>,
					And<CADepositDetail.origRefNbr, Equal<Light.ARPayment.refNbr>,
					And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAR>,
					And<CADepositDetail.tranType, Equal<CATranType.cADeposit>>>>>,
				LeftJoin<CADeposit, On<CADeposit.tranType, Equal<CADepositDetail.tranType>,
					And<CADeposit.refNbr, Equal<CADepositDetail.refNbr>>>,
				InnerJoin<CashAccountDeposit, On<CashAccountDeposit.depositAcctID, Equal<Light.ARPayment.cashAccountID>,
					And<Where<CashAccountDeposit.paymentMethodID, Equal<Light.ARPayment.paymentMethodID>,
						Or<CashAccountDeposit.paymentMethodID, Equal<BQLConstants.EmptyString>>>>>,
				InnerJoin<PaymentMethod, On<PaymentMethod.paymentMethodID, Equal<Light.ARPayment.paymentMethodID>>,
				InnerJoin<CCBatchTransaction, On<CCBatchTransaction.docType, Equal<Light.ARPayment.docType>,
					And<CCBatchTransaction.refNbr, Equal<Light.ARPayment.refNbr>>>,
				InnerJoin<CCProcessingCenter, On<CCProcessingCenter.depositAccountID, Equal<CashAccountDeposit.cashAccountID>>,
				InnerJoin<BAccount, On<BAccount.bAccountID, Equal<Light.ARPayment.customerID>>,
				InnerJoin<Location, On<Location.locationID, Equal<Light.ARPayment.customerLocationID>>>>>>>>>>,
				Where<CCProcessingCenter.processingCenterID, Equal<Required<CCProcessingCenter.processingCenterID>>,
					And<CCBatchTransaction.batchID, Equal<Required<CCBatchTransaction.batchID>>,
					And<Light.ARPayment.depositAsBatch, Equal<boolTrue>,
					And<Light.ARPayment.deposited, NotEqual<boolTrue>,
					And<Light.ARPayment.depositNbr, IsNull,
					And<Where<CADepositDetail.refNbr, IsNull,
						Or<CADeposit.voided, Equal<boolTrue>>>>>>>>>>(this);

			foreach (PXResult<Light.ARPayment, CADepositDetail, CADeposit, CashAccountDeposit, PaymentMethod, CCBatchTransaction, CCProcessingCenter, BAccount, Location> res in paymentSelect.Select(batch.ProcessingCenterID, batch.BatchID))
			{
				Light.ARPayment payment = res;
				CCBatchTransaction batchTran = res;

				ExternalTransaction extTran = GetExternalTransaction(batch.ProcessingCenterID, batchTran.PCTranNumber);
				var extTranStatus = ExternalTranHelper.GetTransactionState(this, extTran);
				if (!DocumentRequiresDeposit(batchTran, extTranStatus.IsVoided, batch.BatchType))
					continue;

				if (payment.Released == false)
					throw new PXException(PXMessages.LocalizeNoPrefix(Messages.UnreleasedDocumentsCannotBeIncludedInBankDeposit));

				if (!paymentsToAdd.Any(p => p.DocType == payment.DocType && p.RefNbr == payment.RefNbr))
				{
					var bAccount = (BAccount)res;
					var location = (Location)res;
					PaymentInfo paymentInfo = cadGraph.Copy(payment, bAccount, location, new PaymentInfo());
					paymentsToAdd.Add(paymentInfo);
				}
			}

			var chargeSelect = new PXSelectJoin<CCBatchTransaction,
				LeftJoin<CCProcessingCenterFeeType, On<CCProcessingCenterFeeType.processingCenterID, Equal<Required<CCProcessingCenter.processingCenterID>>,
					And<CCProcessingCenterFeeType.feeType, Equal<CCBatchTransaction.feeType>>>>,
				Where<CCBatchTransaction.batchID, Equal<Required<CCBatchTransaction.batchID>>,
					And<CCBatchTransaction.totalFee, NotEqual<decimal0>>>>(this);

			foreach (PXResult<CCBatchTransaction, CCProcessingCenterFeeType> res in chargeSelect.Select(batch.ProcessingCenterID, batch.BatchID))
			{
				CCBatchTransaction batchTran = res;
				CCProcessingCenterFeeType feeType = res;

				if (feeType.EntryTypeID == null)
					throw new PXException(PXMessages.LocalizeFormatNoPrefix(Messages.TheFeeTypeIsNotLinkedToEntryType, batchTran.FeeType));

				chargesToAdd.Add(new KeyValuePair<string, CCBatchTransaction>(feeType.EntryTypeID, batchTran));
			}

			if (!paymentsToAdd.Any() && !chargesToAdd.Any_())
			{
				var customButtonNames = new Dictionary<WebDialogResult, string>()
				{
					{WebDialogResult.OK, Messages.NoPaymentsSetBatchStatusToDepositedButtonOK },
					{WebDialogResult.Cancel, Messages.NoPaymentsSetBatchStatusToDepositedButtonCancel }
				};
				if (isMassProcess
					|| BatchView.Ask(header: Messages.NoPaymentsSetBatchStatusToDepositedTitle,
						message: Messages.NoPaymentsSetBatchStatusToDeposited,
						buttons: MessageButtons.OKCancel,
						buttonNames: customButtonNames) == WebDialogResult.OK)
				{
					batch.Status = CCBatchStatusCode.Deposited;
					BatchView.Update(batch);
				}
				return;
			}

			CADeposit deposit = CreateCADepositHeader(cadGraph);
			if (deposit == null) return;

			int addedPaymentsCount = 0;
			if (paymentsToAdd.Any())
			{
				addedPaymentsCount = cadGraph.AddPaymentInfoBatch(paymentsToAdd);
			}

			if (chargesToAdd.Any_())
			{
				foreach (var chargeGroup in chargesToAdd.GroupBy(res => res.Key, res => res.Value, StringComparer.OrdinalIgnoreCase))
				{
					string entryTypeID = chargeGroup.Key;
					var charge = new CADepositCharge
					{
						EntryTypeID = entryTypeID,
						CuryChargeableAmt = 0,
						CuryChargeAmt = 0
					};

					foreach (var bt in chargeGroup)
					{
						charge.CuryChargeableAmt += bt.Amount;
						charge.CuryChargeAmt += bt.TotalFee;
					}

					charge = cadGraph.Charges.Insert(charge);
				}
			}

			cadGraph.Document.SetValueExt<CADeposit.curyControlAmt>(deposit, deposit.CuryTranAmt);
			cadGraph.Document.Update(deposit);
			cadGraph.Save.Press();

			batch.DepositType = cadGraph.Document.Current.TranType;
			batch.DepositNbr = cadGraph.Document.Current.RefNbr;
			if (paymentsToAdd.Count == addedPaymentsCount)
				batch.Status = CCBatchStatusCode.Deposited;
			BatchView.Update(batch);
		}

		private bool DocumentRequiresDeposit(CCBatchTransaction batchTran, bool isVoidedPayment, string batchType)
		{
			switch (batchTran.SettlementStatus)
			{
				case CCBatchTranSettlementStatusCode.SettledSuccessfully:
					if (batchType == CCBatchType.ACHSettlement)
						return isVoidedPayment != true;
					return true;
				case CCBatchTranSettlementStatusCode.RefundSettledSuccessfully:
					return true;
				case CCBatchTranSettlementStatusCode.Rejected:
					return batchTran.DocType == ARDocType.CashReturn;
				default:
					return false;
			}
		}

		[Obsolete(InternalMessages.MethodIsObsoleteAndWillBeRemoved2024R2, true)]
		public static PXGraph CreateGraph()
		{
			return PXGraph.CreateInstance<CCBatchMaint>();
		}

		private CADeposit CreateCADepositHeader(CADepositEntry graph)
		{
			CCBatch batch = BatchView.Current;
			string extRefNbr = batch.ProcessingCenterID + "." + batch.SettlementTime.Value.Date.ToShortDateString();
			CCProcessingCenter procCenter = ProcessingCenter.SelectSingle();
			var deposit = new CADeposit()
			{
				TranType = CATranType.CADeposit,
				CashAccountID = procCenter.DepositAccountID,
				TranDate = batch.SettlementTime.Value.Date,
				ExtRefNbr = batch.ProcessingCenterID + "." + batch.SettlementTime.Value.Date.ToShortDateString(),
				TranDesc = PXMessages.LocalizeFormatNoPrefix(Messages.DepositOfSettlementBatch, extRefNbr)
			};

			deposit = graph.Document.Insert(deposit);

			if (deposit != null)
			{
				// MultiCurrencyGraph replaces the proper default value of CuryID
				// on inserting into the cache, so we need to default CuryID again
				graph.Document.Cache.SetDefaultExt<CADeposit.curyID>(deposit);
			}

			return deposit;
		}

		public bool MatchTransactions()
		{
			CCBatch ccBatch = BatchView.Current;

			bool fullyProcessed = true;
			var exceptions = new Dictionary<string, Exception>(StringComparer.Ordinal);
			foreach (CCBatchTransaction batchTran in GetBatchTransactions(ccBatch.BatchID, CCBatchTranProcessingStatusCode.Missing, CCBatchTranProcessingStatusCode.PendingProcessing))
			{
				try
				{
					var paymentGraph = CreateInstance<ARPaymentEntry>();
					ARPayment payment = null;

					ExternalTransaction extTran = GetExternalTransaction(ccBatch.ProcessingCenterID, batchTran.PCTranNumber);
					if (extTran != null)
					{
						payment = FindARPayment(paymentGraph, extTran.DocType, extTran.RefNbr, batchTran.SettlementStatus);
					}
					else
					{
						var tranData = GetTranDetails(ccBatch.ProcessingCenterID, batchTran.PCTranNumber);
						extTran = GetExternalTransactionByNoteID(tranData?.TranUID);
						if (extTran != null && string.IsNullOrEmpty(extTran.TranNumber))
						{
							extTran.TranNumber = batchTran.PCTranNumber;
							ExternalTransactions.Update(extTran);
							this.Actions.PressSave();

							payment = FindARPayment(paymentGraph, extTran.DocType, extTran.RefNbr, batchTran.SettlementStatus);

							// In case of refund missing transaction should be recorded in ValidateTransaction to avoid locking of the document
							if (payment != null &&
								payment.DocType != ARDocType.Refund &&
								!(payment.DocType == ARDocType.VoidPayment && batchTran.SettlementStatus == CCBatchTranSettlementStatusCode.RefundSettledSuccessfully))
							{
								paymentGraph.Document.Current = payment;
								var extension = paymentGraph.GetExtension<ARPaymentEntryPaymentTransaction>();
								var extTranDetail = extTran.GetExtension<ExternalTransactionDetail>();
								extension.CheckAndRecordTransaction(extTranDetail, tranData);

								extTran = extension.ExternalTransaction.Select().RowCast<ExternalTransactionDetail>().FirstOrDefault(tran => tran.TranNumber == batchTran.PCTranNumber)?.Base as ExternalTransaction;

								fullyProcessed &= HandleExternalUpdate(batchTran);
								continue;
							}
						}
						PickValuablesFromTransactionData(tranData, batchTran);
					}

					if (extTran == null || payment == null)
					{
						fullyProcessed &= ProcessTranWithMissingDocument(batchTran);
						continue;
					}

					var matchingResult = MatchStatuses(batchTran.SettlementStatus, extTran, payment, paymentGraph);
					if (matchingResult == StatusMatchingResult.NoMatch)
					{
						ValidateTransaction(extTran);
						fullyProcessed &= HandleExternalUpdate(batchTran);
						ccBatch = BatchView.Current;
						continue;
					}
					else if (matchingResult == StatusMatchingResult.VoidPaymentWithoutVoidTransaction)
					{
						try
						{
							VoidCardPayment(paymentGraph, payment);
						}
						catch
						{
							matchingResult = StatusMatchingResult.NoMatch;
						}
					}

					fullyProcessed &= UpdateRelatedRecords(ccBatch, batchTran, extTran, payment, matchingResult, paymentGraph);
				}
				catch (Exception e)
				{
					exceptions[batchTran.PCTranNumber] = e;
				}
			}

			if (exceptions.Any())
			{
				fullyProcessed = false;
				string Prefix(string id) => string.Format(Messages.ErrorWhileProcessingTransaction, id);
				string aggregatedMessage = string.Join(Environment.NewLine, exceptions.Select(e => Prefix(e.Key) + " " + e.Value.Message));
				throw new PXException(aggregatedMessage);
			}

			return fullyProcessed;
		}

		private bool HandleExternalUpdate(CCBatchTransaction batchTran)
		{
			var batchID = BatchView.Current.BatchID;
			BatchView.Cache.Clear();
			BatchView.Cache.ClearQueryCache();
			BatchView.Current = CCBatch.PK.Find(this, batchID);
			SelectTimeStamp();
			var updatedBatchTran = CCBatchTransaction.PK.Find(this, batchTran);
			if (updatedBatchTran?.ProcessingStatus != CCBatchTranProcessingStatusCode.Processed)
			{
				SetBatchTranStatus(batchTran, CCBatchTranProcessingStatusCode.Missing);
				return false;
			}
			return true;
		}

		internal static StatusMatchingResult MatchStatuses(string batchTranSettlementStatus, ExternalTransaction extTran, ARRegister payment, PXGraph graph)
		{
			if (IsMatchUnsupported(batchTranSettlementStatus))
			{
				return StatusMatchingResult.NoMatch;
			}

			string extTranProcStatus = extTran.ProcStatus;
			switch (batchTranSettlementStatus)
			{
				case CCBatchTranSettlementStatusCode.SettledSuccessfully:
					{
						if (extTranProcStatus == ExtTransactionProcStatusCode.CaptureSuccess)
							return StatusMatchingResult.SuccessMatch;

						if (extTranProcStatus.IsIn(
							ExtTransactionProcStatusCode.VoidFail,
							ExtTransactionProcStatusCode.VoidDecline))
						{
							var extTranStatus = ExternalTranHelper.GetTransactionState(graph, extTran);
							if (extTranStatus.IsCaptured || extTranStatus.IsRefunded)
							{
								return StatusMatchingResult.SuccessMatch;
							}
						}
					}
					break;

				case CCBatchTranSettlementStatusCode.Rejected:
				case CCBatchTranSettlementStatusCode.Voided:
					{
						var extTranStatus = ExternalTranHelper.GetTransactionState(graph, extTran);
						if (payment.DocType.IsIn(ARDocType.VoidPayment, ARDocType.CashReturn))
						{
							return extTranStatus.IsCaptured ? StatusMatchingResult.VoidPaymentWithoutVoidTransaction : StatusMatchingResult.Match;
						}
						else
						{
							return (extTranStatus.IsCaptured && !extTranStatus.IsOpenForReview) ? StatusMatchingResult.NoMatchSkipValidation : StatusMatchingResult.Match;
						}
					}
				case CCBatchTranSettlementStatusCode.RefundSettledSuccessfully:
					{
						if (extTranProcStatus == ExtTransactionProcStatusCode.CreditSuccess)
							return StatusMatchingResult.SuccessMatch;
					}
					break;
				case CCBatchTranSettlementStatusCode.Declined:
					{
						if (extTranProcStatus.IsIn(
							ExtTransactionProcStatusCode.AuthorizeDecline,
							ExtTransactionProcStatusCode.CaptureDecline,
							ExtTransactionProcStatusCode.CreditDecline))
							return StatusMatchingResult.Match;
					}
					break;
				case CCBatchTranSettlementStatusCode.GeneralError:
					{
						if (extTranProcStatus.IsIn(
							ExtTransactionProcStatusCode.AuthorizeFail,
							ExtTransactionProcStatusCode.AuthorizeIncreaseFail,
							ExtTransactionProcStatusCode.CaptureFail))
							return StatusMatchingResult.Match;
					}
					break;
				case CCBatchTranSettlementStatusCode.Expired:
					{
						if (extTranProcStatus.IsIn(
							ExtTransactionProcStatusCode.AuthorizeExpired,
							ExtTransactionProcStatusCode.CaptureExpired))
							return StatusMatchingResult.Match;
					}
					break;
			}
			return StatusMatchingResult.NoMatch;
		}

		private static bool IsMatchUnsupported(string batchTranSettlementStatus)
		{
			return batchTranSettlementStatus.IsIn(CCBatchTranSettlementStatusCode.RefundRejected, CCBatchTranSettlementStatusCode.RefundVoided);
		}

		private static ARPayment FindARPayment(PXGraph graph, string docType, string refNbr, string settlementStatus)
		{
			if (settlementStatus.IsIn(CCBatchTranSettlementStatusCode.Voided,
				CCBatchTranSettlementStatusCode.RefundSettledSuccessfully,
				CCBatchTranSettlementStatusCode.Rejected,
				CCBatchTranSettlementStatusCode.RefundRejected))
			{
				ARStandalone.ARRegister returnARRegister = PXSelect<ARStandalone.ARRegister,
					Where<ARStandalone.ARRegister.origDocType, Equal<Required<ARStandalone.ARRegister.origDocType>>,
					And<ARStandalone.ARRegister.origRefNbr, Equal<Required<ARStandalone.ARRegister.origRefNbr>>,
					And<ARStandalone.ARRegister.docType, In3<ARDocType.voidPayment, ARDocType.cashReturn>>>>>
					.Select(graph, docType, refNbr);
				if (returnARRegister != null)
					return ARPayment.PK.Find(graph, returnARRegister.DocType, returnARRegister.RefNbr);
			}

			return ARPayment.PK.Find(graph, docType, refNbr);
		}

		private void SetBatchTranStatus(CCBatchTransaction batchTran, string processingStatus)
		{
			using (var scope = new PXTransactionScope())
			{
				batchTran.ProcessingStatus = processingStatus;
				Transactions.Update(batchTran);
				Actions.PressSave();
				scope.Complete();
			}
		}

		private bool UpdateRelatedRecords(CCBatch ccBatch, CCBatchTransaction batchTran, ExternalTransaction extTran, ARPayment payment, StatusMatchingResult matchingResult, ARPaymentEntry paymentGraph)
		{
			bool success = true;
			using (var scope = new PXTransactionScope())
			{
				if (matchingResult != StatusMatchingResult.NoMatchSkipValidation)
				{
					batchTran.TransactionID = extTran.TransactionID;
					batchTran.OriginalStatus = extTran.ProcStatus;
					batchTran.DocType = payment.DocType;
					batchTran.RefNbr = payment.RefNbr;
				}

				if (matchingResult == StatusMatchingResult.NoMatch ||
					matchingResult == StatusMatchingResult.NoMatchSkipValidation)
				{
					batchTran.ProcessingStatus = CCBatchTranProcessingStatusCode.Missing;
					success = false;
				}
				else
				{
					batchTran.CurrentStatus = batchTran.OriginalStatus;
					batchTran.ProcessingStatus = CCBatchTranProcessingStatusCode.Processed;
					if (matchingResult == StatusMatchingResult.SuccessMatch)
					{
						extTran.Settled = true;
						ExternalTransactions.Update(extTran);
						MarkPaymentSettled(paymentGraph, payment, ccBatch);
					}
				}

				Transactions.Update(batchTran);
				BatchView.Update(ccBatch);
				Actions.PressSave();
				scope.Complete();
			}
			return success;
		}

		private void MarkPaymentSettled(ARPaymentEntry paymentGraph, ARPayment payment, CCBatch ccBatch)
		{
			if (new ARStandalone.ARCashSaleType.ListAttribute().ValueLabelDic.ContainsKey(payment.DocType))
			{
				var cashSaleGraph = PXGraph.CreateInstance<ARCashSaleEntry>();
				var arCashSale = ARStandalone.ARCashSale.PK.Find(cashSaleGraph, payment.DocType, payment.RefNbr);

				arCashSale.Settled = true;
				arCashSale.Cleared = true;
				arCashSale.ClearDate = ccBatch.SettlementTime;

				cashSaleGraph.Caches[typeof(ARStandalone.ARCashSale)].Update(arCashSale);
				cashSaleGraph.Save.Press();
			}
			else
			{
				payment = ARPayment.PK.Find(paymentGraph, payment);
				payment.Settled = true;
				payment.Cleared = true;
				payment.ClearDate = ccBatch.SettlementTime;

				paymentGraph.Caches[typeof(ARPayment)].Update(payment);
				paymentGraph.Save.Press();
			}
		}

		private bool ProcessTranWithMissingDocument(CCBatchTransaction batchTran)
		{
			if (batchTran.SettlementStatus.IsIn(
							CCBatchTranSettlementStatusCode.Declined,
							CCBatchTranSettlementStatusCode.Expired,
							CCBatchTranSettlementStatusCode.GeneralError))
			{
				SetBatchTranStatus(batchTran, CCBatchTranProcessingStatusCode.Processed);
				return true;
			}
			else
			{
				SetBatchTranStatus(batchTran, CCBatchTranProcessingStatusCode.Missing);
				return false;
			}
		}

		private void ValidateTransaction(ExternalTransaction transaction)
		{
			ExternalTransactionValidation.ValidateCCPayment(this, new List<IExternalTransaction> { transaction }, false);
		}

		private void VoidCardPayment(ARPaymentEntry graph, ARPayment payment)
		{
			graph.Document.Current = payment;
			var paymentTransactionExt = graph.GetExtension<ARPaymentEntryPaymentTransaction>();
			paymentTransactionExt.voidCCPayment.Press();
		}

		protected CCProcessingBase.Interfaces.V2.TransactionData GetTranDetails(string procCenterId, string transactionId)
		{
			var paymentProcessing = new CCPaymentProcessing(this);
			var details = paymentProcessing.GetTransactionById(transactionId, procCenterId);
			return details;
		}

		private void PickValuablesFromTransactionData(CCProcessingBase.Interfaces.V2.TransactionData tranData, CCBatchTransaction batchTran)
		{
			if (tranData != null && batchTran.PCCustomerID == null)
			{
				batchTran.PCCustomerID = tranData.CustomerId;
				batchTran.PCPaymentProfileID = tranData.PaymentId;
				Transactions.Update(batchTran);
			}
		}
		#endregion

		#region Navigation
		public PXAction<CCBatchTransaction> ViewPaymentAll;
		[PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewPaymentAll(PXAdapter adapter)
		{
			return ViewPayment(adapter, Transactions.Current);
		}

		public PXAction<CCBatchTransaction> ViewPaymentExcl;
		[PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewPaymentExcl(PXAdapter adapter)
		{
			return ViewPayment(adapter, ExcludedFromDepositTransactions.Current);
		}

		private IEnumerable ViewPayment(PXAdapter adapter, CCBatchTransaction batchTransaction)
		{
			if (batchTransaction != null)
			{
				PXGraph documentGraph = GetDocumentGraph(batchTransaction.DocType, batchTransaction.RefNbr);
				if (documentGraph != null)
					throw new PXRedirectRequiredException(documentGraph, true, Messages.ViewDocument) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
			}
			return adapter.Get();
		}

		private void ValidateDocumentOnRecord(ARRegister doc, CCBatchTransaction tran)
		{
			if (tran.SettlementStatus == CCBatchTranSettlementStatusCode.Rejected
				&& (doc?.DocType == ARPaymentType.VoidPayment || doc?.DocType == ARPaymentType.CashReturn)
				&& doc.Status == ARDocStatus.Closed)
			{
				throw new PXException(Messages.CannotRecordRejectionWithExistingVoidedPayment,
					ARDocType.GetDisplayName(doc.OrigDocType), doc.OrigRefNbr);
			}
		}

		private PXGraph GetDocumentGraph(string docType, string refNbr)
		{
			if (new ARPaymentType.ListAttribute().ValueLabelDic.ContainsKey(docType))
				return GetARPaymentGraph(docType, refNbr);
			if (new ARStandalone.ARCashSaleType.ListAttribute().ValueLabelDic.ContainsKey(docType))
				return GetCashSaleGraph(docType, refNbr);
			throw new PXException(AR.Messages.UnknownDocumentType);
		}

		private ARCashSaleEntry GetCashSaleGraph(string docType, string refNbr)
		{
			var doc = ARStandalone.ARCashSale.PK.Find(this, docType, refNbr);
			if (doc == null)
				return null;
			var graph = PXGraph.CreateInstance<ARCashSaleEntry>();
			graph.Document.Current = doc;
			return graph;
		}

		private ARPaymentEntry GetARPaymentGraph(string docType, string refNbr)
		{
			var doc = ARPayment.PK.Find(this, docType, refNbr);
			if (doc == null)
				return null;
			var graph = PXGraph.CreateInstance<ARPaymentEntry>();
			graph.Document.Current = doc;
			return graph;
		}
		#endregion

		#region Events
		protected void _(Events.RowSelected<CCBatch> e)
		{
			PXCache cache = e.Cache;
			CCBatch row = e.Row;
			if (row == null) return;

			bool batchProcessed = row.Status == CCBatchStatusCode.Processed && string.IsNullOrEmpty(row.DepositNbr);
			this.createDeposit.SetEnabled(batchProcessed);

			bool batchDeposited = row.Status == CCBatchStatusCode.Deposited;
			bool anythingSelected = MissingTransactions.Cache.Cached.RowCast<CCBatchTransactionAlias1>()
				.Any(tran => tran?.BatchID == row.BatchID && tran?.SelectedToHide == true);
			bool recordUnsupportedForAnySelected = anythingSelected && MissingTransactions.Cache.Cached.RowCast<CCBatchTransactionAlias1>()
				.Any(tran => tran?.BatchID == row.BatchID && tran?.SelectedToHide == true && IsMatchUnsupported(tran.SettlementStatus));
			this.hide.SetEnabled(!batchDeposited && anythingSelected);
			this.record.SetEnabled(!batchDeposited && anythingSelected && !recordUnsupportedForAnySelected);

			bool anythingSelectedToUnhide = Transactions.Cache.Cached.RowCast<CCBatchTransaction>().Any(tran => tran?.BatchID == row.BatchID && tran?.SelectedToUnhide == true);
			this.unhide.SetEnabled(!batchDeposited && anythingSelectedToUnhide);

			this.repeatMatching.SetEnabled(!batchDeposited);

			bool isCCBatch = row.BatchType == CCBatchType.CCSettlement;
			PXUIVisibility rejectionVisibility = isCCBatch ? PXUIVisibility.Invisible : PXUIVisibility.Visible;

			PXUIFieldAttribute.SetVisible<CCBatch.rejectedAmount>(cache, row, !isCCBatch);
			PXUIFieldAttribute.SetVisible<CCBatch.rejectedCount>(cache, row, !isCCBatch);

			PXUIFieldAttribute.SetVisible<CCBatchStatistics.rejectedAmount>(CardTypeSummary.Cache, null, !isCCBatch);
			PXUIFieldAttribute.SetVisible<CCBatchStatistics.rejectedCount>(CardTypeSummary.Cache, null, !isCCBatch);
			PXUIFieldAttribute.SetVisibility<CCBatchStatistics.rejectedAmount>(CardTypeSummary.Cache, null, rejectionVisibility);
			PXUIFieldAttribute.SetVisibility<CCBatchStatistics.rejectedCount>(CardTypeSummary.Cache, null, rejectionVisibility);
		}

		protected virtual void _(Events.FieldSelecting<CCBatch.excludedCount> e)
		{
			e.ReturnValue = ExcludedFromDepositTransactions.Select().Count;
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Imported Count")]
		protected void _(Events.CacheAttached<CCBatch.importedTransactionCount> _) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Missing Count")]
		protected void _(Events.CacheAttached<CCBatch.missingCount> _) { }

		protected void _(Events.RowSelected<CCBatchTransaction> e)
		{
			CCBatchTransaction row = e.Row;
			if (row == null) return;
			PXCache cache = e.Cache;

			PXUIFieldAttribute.SetEnabled<CCBatchTransaction.selectedToUnhide>(cache, row, row.ProcessingStatus == CCBatchTranProcessingStatusCode.Hidden);

			ARPayment doc = Payment.Search<ARPayment.docType, ARPayment.refNbr>(row.DocType, row.RefNbr);
			UIState.RaiseOrHideError<CCBatchTransaction.pCTranNumber>(cache, row, doc?.Status == ARDocStatus.Balanced, Messages.UnreleasedDocsCannotBeDeposited, PXErrorLevel.RowWarning);
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Bank Deposit")]
		protected void _(Events.CacheAttached<ARPayment.depositNbr> _) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Doc. Status")]
		protected void _(Events.CacheAttached<ARPayment.status> _) { }
		#endregion

		#region Constructor and properties
		Lazy<ExternalTransactionRepository> _extTranRepo;
		ExternalTransactionRepository ExtTranRepo => _extTranRepo.Value;

		public CCBatchMaint()
		{
			this._extTranRepo = new Lazy<ExternalTransactionRepository>(() => new ExternalTransactionRepository(this));
			Save.SetVisible(false);
			Cancel.SetVisible(false);
			BatchView.Cache.AllowInsert = false;
			BatchView.Cache.AllowDelete = false;
		}
		#endregion

		#region Repository handling

		private PXResultset<CCBatchTransaction> GetBatchTransactions(int? batchID, params string[] procStatuses)
		{
			return PXSelect<CCBatchTransaction, Where<CCBatchTransaction.batchID, Equal<Required<CCBatch.batchID>>,
				And<CCBatchTransaction.processingStatus, In<Required<CCBatchTransaction.processingStatus>>>>>
				.Select(this, batchID, procStatuses);
		}

		private ExternalTransaction GetExternalTransaction(string cCProcessingCenterID, string tranNumber)
		{
			ExternalTransactions.Cache.Clear();
			ExternalTransactions.Cache.ClearQueryCache();

			var records = ExtTranRepo.GetExternalTransaction(cCProcessingCenterID, tranNumber);
			foreach (var extTran in records)
			{
				if (extTran.NeedSync != true && extTran.SyncStatus != CCSyncStatusCode.Error)
				{
					return extTran;
				}
			}
			return null;
		}

		private ExternalTransaction GetExternalTransactionByNoteID(Guid? noteID)
		{
			ExternalTransactions.Cache.Clear();
			ExternalTransactions.Cache.ClearQueryCache();

			var extTran = ExtTranRepo.GetExternalTransactionByNoteID(noteID);
			if (extTran?.NeedSync != true && extTran?.SyncStatus != CCSyncStatusCode.Error)
			{
				return extTran;
			}
			return null;
		}
		#endregion Repository handling
	}
}
