using System;
using PX.Common;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.FinPeriods;
using ARCashSale = PX.Objects.AR.Standalone.ARCashSale;
using APQuickCheck = PX.Objects.AP.Standalone.APQuickCheck;

namespace PX.Objects.CA
{
	[TableAndChartDashboardType]
	public class CABalValidate : PXGraph<CABalValidate>
	{
		#region Internal Types Definition
		[Serializable]
		public partial class CABalanceValidationPeriodFilter : PXBqlTable, IBqlTable
		{
			public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

			[FinPeriodNonLockedSelector]			
			[PXUIField(DisplayName = GL.Messages.FinPeriod)]
			public virtual string FinPeriodID
			{
				get;
				set;
			}
		}
		#endregion
		public CABalValidate()
		{
			CASetup setup = CASetup.Current;
			CABalanceValidationPeriodFilter filter = PeriodsFilter.Current;
			CABalValidateList.SetProcessDelegate<CATranEntryLight>((CATranEntryLight graph, CashAccount cashAccount)=> Validate(graph, cashAccount, filter));

			CABalValidateList.SetProcessCaption(GL.Messages.Process);
			CABalValidateList.SetProcessAllCaption(GL.Messages.ProcessAll);
			CABalValidateList.SetProcessTooltip(Messages.RecalculateBalanceTooltip);
			CABalValidateList.SetProcessAllTooltip(Messages.RecalculateBalanceTooltip);
			CABalValidateList.SuppressMerge = true;
			CABalValidateList.SuppressUpdate = true;

			PXUIFieldAttribute.SetEnabled<CashAccount.selected>(CABalValidateList.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<CashAccount.cashAccountCD>(CABalValidateList.Cache, null, false);
			PXUIFieldAttribute.SetEnabled<CashAccount.descr>(CABalValidateList.Cache, null, false);
		}

		public PXCancel<CABalanceValidationPeriodFilter> Cancel;

		public PXFilter<CABalanceValidationPeriodFilter> PeriodsFilter;

		[PXFilterable]
		public PXFilteredProcessing<CashAccount, CABalanceValidationPeriodFilter, Where<CashAccount.active, Equal<boolTrue>>> CABalValidateList;
		public PXSetup<CASetup> CASetup;

		public virtual void CABalanceValidationPeriodFilter_RowSelected(PXCache sender ,PXRowSelectedEventArgs e)
		{
			bool errorsOnForm = PXUIFieldAttribute.GetErrors(sender, null, PXErrorLevel.Error, PXErrorLevel.RowError).Count > 0;
			CABalValidateList.SetProcessEnabled(!errorsOnForm);
			CABalValidateList.SetProcessAllEnabled(!errorsOnForm);
		}

		private static void Validate(CATranEntryLight graph, CashAccount cashAccount, CABalanceValidationPeriodFilter filter)
		{
			if (string.IsNullOrEmpty(filter.FinPeriodID))
			{
				throw new PXException(GL.Messages.ProcessingRequireFinPeriodID);
			}

			MasterFinPeriod period = PXSelect<MasterFinPeriod, Where<MasterFinPeriod.finPeriodID, Equal<Required<MasterFinPeriod.finPeriodID>>>>.Select(graph, filter.FinPeriodID);
			if (period == null)
			{
				throw new PXException(GL.Messages.ProcessingRequireFinPeriodID);
			}

			ValidateAccount(graph, cashAccount);
			graph.Clear();

			ValidateReleasedDocumentsWithGL(graph, cashAccount, period);
			ValidateReleasedDocuments(graph, cashAccount, period);
			ValidateUnreleasedDocuments(graph, cashAccount, period);

			ValidateCleared(graph, cashAccount, period);
			graph.Clear();

			ValidateCADailySummary(graph, cashAccount, period);
		}

		private static void ValidateUnreleasedDocuments(CATranEntryLight graph, CashAccount cashAccount, MasterFinPeriod period)
		{
			ValidateCAAdjustments(graph, cashAccount, period, false);
			graph.Clear();

			ValidateCATransfers(graph, cashAccount, period, false);
			graph.Clear();

			ValidateCAExpences(graph, cashAccount, period, false);
			graph.Clear();

			ValidateCADeposits(graph, cashAccount, period, false);
			graph.Clear();

			ValidateCADepositDetails(graph, cashAccount, period, false);
			graph.Clear();

			ValidateARPayments(graph, cashAccount, period, false);
			graph.Clear();

			ValidateAPPayments(graph, cashAccount, period, false);
			graph.Clear();

			ValidateARPaymentChargeTranCharges(graph, cashAccount, period, false);
			graph.Clear();

			ValidateAPPaymentChargeTranCharges(graph, cashAccount, period, false);
			graph.Clear();
		}

		private static void ValidateReleasedDocumentsWithGL(CATranEntryLight graph, CashAccount cashAccount, MasterFinPeriod period)
		{
			ValidateCATrans(graph, cashAccount, period);
			graph.Clear();
		}

		private static void ValidateReleasedDocuments(CATranEntryLight graph, CashAccount cashAccount, MasterFinPeriod period)
		{
			ValidateCAAdjustments(graph, cashAccount, period, true);
			graph.Clear();

			ValidateCATransfers(graph, cashAccount, period, true);
			graph.Clear();

			ValidateCAExpences(graph, cashAccount, period, true);
			graph.Clear();

			ValidateCADeposits(graph, cashAccount, period, true);
			graph.Clear();

			ValidateCADepositDetails(graph, cashAccount, period, true);
			graph.Clear();

			ValidateARPayments(graph, cashAccount, period, true);
			graph.Clear();

			ValidateAPPayments(graph, cashAccount, period, true);
			graph.Clear();

			ValidateARPaymentChargeTranCharges(graph, cashAccount, period, true);
			graph.Clear();

			ValidateAPPaymentChargeTranCharges(graph, cashAccount, period, true);
			graph.Clear();
		}

		private static void ValidateCADailySummary(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period)
		{
			using (new PXConnectionScope())
			{
				using (PXTransactionScope ts = new PXTransactionScope())
				{

					graph.dailycache.Clear();
					ts.Complete(graph);
				}
			}

			PXDatabase.Delete<CADailySummary>(
					new PXDataFieldRestrict(nameof(CADailySummary.CashAccountID), PXDbType.Int, 4, cashAccount.CashAccountID, PXComp.EQ),
					new PXDataFieldRestrict(nameof(CADailySummary.TranDate), PXDbType.DateTime, 8, period.StartDate, PXComp.GE));

			foreach (CATran tran in PXSelect<CATran, 
				Where<CATran.cashAccountID, Equal<Required<CATran.cashAccountID>>, 
				And<CATran.tranDate, GreaterEqual<Required<CATran.tranDate>>>>>.Select(graph, cashAccount.CashAccountID, period.StartDate))
			{
				CADailyAccumulatorAttribute.RowInserted<CATran.tranDate>(graph.catrancache, tran);
			}

			graph.dailycache.Persist(PXDBOperation.Insert);
			graph.dailycache.Persist(PXDBOperation.Update);

			graph.dailycache.Persisted(false);

		}

		private static void ValidateCATrans(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period)
		{
			PXDBDefaultAttribute.SetDefaultForUpdate<GLTran.module>(graph.Caches[typeof(GLTran)], null, false);
			PXDBDefaultAttribute.SetDefaultForUpdate<GLTran.batchNbr>(graph.Caches[typeof(GLTran)], null, false);
			PXDBDefaultAttribute.SetDefaultForUpdate<GLTran.ledgerID>(graph.Caches[typeof(GLTran)], null, false);
			PXDBDefaultAttribute.SetDefaultForUpdate<GLTran.finPeriodID>(graph.Caches[typeof(GLTran)], null, false);

			using (new PXConnectionScope())
			{
				const int rowsPerCycle = 10000;
				bool noMoreTran = false;
				int? lastGLTranIDOnPreviousStep = null;
				int previousCountRows = 0;

				while (!noMoreTran)
				{
					noMoreTran = true;
					int countRows = 0;
					int? lastGLTranID = null;
					using (PXTransactionScope ts = new PXTransactionScope())
					{
						ProcessGLTransactions(graph, SelectGLTranWhereCATraIDIsNullOrCATranIDIsNotFound, cashAccount, period, rowsPerCycle, ref noMoreTran, ref countRows, ref lastGLTranID);

						if (!noMoreTran && countRows == previousCountRows && lastGLTranID == lastGLTranIDOnPreviousStep)
						{
							throw new PXException(Messages.ProcessCannotBeCompleted);
						}

						previousCountRows = countRows;
						lastGLTranIDOnPreviousStep = lastGLTranID;

						graph.gltrancache.ClearQueryCache();
						graph.gltrancache.Persist(PXDBOperation.Update);
						graph.gltrancache.Clear();
						graph.catrancache.Clear();
						graph.catrancache.ClearQueryCacheObsolete();
						graph.Caches[typeof(APPayment)].Clear();
						graph.Caches[typeof(ARPayment)].Clear();
						ts.Complete(graph);
					}
				}

				graph.gltrancache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ProcessGLTransactions(CATranEntryLight graph, Func<CATranEntryLight, CashAccount, IFinPeriod, int, PXResultset<GLTran>> selectGLTran, CashAccount cashAccount, IFinPeriod period, int rowsPerCycle, ref bool noMoreTran, ref int countRows, ref int? lastGLTranID)
		{
			foreach (PXResult<GLTran, Ledger, Batch> res in selectGLTran(graph, cashAccount, period, rowsPerCycle))
			{
				GLTran gltran = (GLTran)res;
				Batch batch = (Batch)res;
				lastGLTranID = gltran.TranID;
				noMoreTran = false;
				countRows++;
				CATran catran = GLCashTranIDAttribute.DefaultValues<GLTran.cATranID>(graph.gltrancache, gltran);
				if (catran != null)
				{
					try
					{
						catran = GetNewOrLocateCATran(graph, gltran, batch, catran, cashAccount, out var id, out var newCATRan);

						gltran.CATranID = id;
						graph.gltrancache.Update(gltran);
					}
					catch (PXException ex)
					{
						PXProcessing.SetError(ex.Message);
					}
				}
			}
		}

		private static PXResultset<GLTran> SelectGLTranWhereCATraIDIsNullOrCATranIDIsNotFound(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, int rowsPerCycle)
		{
			return PXSelectJoin<GLTran,
					InnerJoin<Ledger,
						On<Ledger.ledgerID, Equal<GLTran.ledgerID>>,
					InnerJoin<Batch,
						On<Batch.module, Equal<GLTran.module>,
						And<Batch.batchNbr, Equal<GLTran.batchNbr>,
						And<Batch.scheduled, Equal<False>, And<Batch.voided, NotEqual<True>>>>>,
					LeftJoin<CATran,
						On<CATran.tranID, Equal<GLTran.cATranID>>>>>,
					Where<GLTran.accountID, Equal<Required<GLTran.accountID>>,
						And<GLTran.subID, Equal<Required<GLTran.subID>>,
						And<GLTran.branchID, Equal<Required<GLTran.branchID>>,
						And<Ledger.balanceType, Equal<LedgerBalanceType.actual>,
						//ignoring CM because DefaultValues always return null for CM
						And<GLTran.module, NotEqual<BatchModule.moduleCM>,
						And2<Where<GLTran.cATranID, IsNull,
						Or<GLTran.cATranID, IsNotNull,
						And<CATran.tranID, IsNull>>>,
						And<GLTran.tranPeriodID, GreaterEqual<Required<GLTran.tranPeriodID>>>>>>>>>,
					OrderBy<
						Asc<Switch<Case<Where<GLTran.tranType, In3<CATranType.cAVoidDeposit, CATranType.cACashDropVoidTransaction,
						APPaymentType.voidCheck, APPaymentType.voidQuickCheck, APPaymentType.voidRefund,
						ARPaymentType.voidPayment, ARPaymentType.voidRefund>>, True>, False>,
						Asc<GLTran.tranID>>>>.SelectWindowed(graph, 0, rowsPerCycle, cashAccount.AccountID, cashAccount.SubID, cashAccount.BranchID, period.FinPeriodID);
		}

		private static CATran GetNewOrLocateCATran(CATranEntryLight graph, GLTran gltran, Batch batch, CATran catran, CashAccount cashAccount, out long id, out bool newCATRan)
		{
			newCATRan = false;
			var notFoundInCache = graph.catrancache.Locate(catran) == null;
			var notFoundExistingCATran = !TryToGetExistingCATran(graph, gltran, cashAccount.CashAccountID, out var existingCATran);

			if (notFoundInCache && notFoundExistingCATran)
			{
				SyncronizeClearedAndClearDate(cashAccount, catran);
				catran = (CATran)graph.catrancache.Insert(catran);
				newCATRan = true;
				graph.catrancache.PersistInserted(catran);
				id = Convert.ToInt64(PXDatabase.SelectIdentity());
			}
			else
			{
				if (notFoundInCache)
				{
					catran = existingCATran;
				}
				if (string.IsNullOrEmpty(catran.BatchNbr))
				{
					catran.BatchNbr = gltran.BatchNbr;
				}
				if (catran.Posted != batch.Posted)
				{
					catran.Posted = batch.Posted;
				}
				SyncronizeClearedAndClearDate(cashAccount, catran);
				catran = (CATran)graph.catrancache.Update(catran);
				graph.catrancache.PersistUpdated(catran);
				id = catran.TranID.Value;
			}

			return catran;
		}

		private static bool TryToGetExistingCATran(CATranEntryLight graph, GLTran gltran, int? cashAccountID, out CATran existingCATran)
		{
			existingCATran = (CATran)PXSelect<CATran, Where<CATran.cashAccountID, Equal<Required<CATran.cashAccountID>>,
								And<CATran.origModule, Equal<Required<CATran.origModule>>,
								And<CATran.origTranType, Equal<Required<CATran.origTranType>>,
								And<CATran.origRefNbr, Equal<Required<CATran.origRefNbr>>,
								And<CATran.origLineNbr, Equal<Required<CATran.origLineNbr>>>>>>>>.Select(graph, cashAccountID, gltran.Module, gltran.TranType, gltran.RefNbr, gltran.TranLineNbr);

			return existingCATran?.TranID != null;
		}

		private static CATran GetCATran(CATranEntryLight graph, int? cashAccountID, string module, string tranType, string refNbr, int? lineNbr)
		{
			if (lineNbr != null)
			{
				CATran existingCATran = PXSelect<CATran, Where<CATran.cashAccountID, Equal<Required<CATran.cashAccountID>>,
									And<CATran.origModule, Equal<Required<CATran.origModule>>,
									And<CATran.origTranType, Equal<Required<CATran.origTranType>>,
									And<CATran.origRefNbr, Equal<Required<CATran.origRefNbr>>,
									And<CATran.origLineNbr, Equal<Required<CATran.origLineNbr>>>>>>>>.Select(graph, cashAccountID, module, tranType, refNbr, lineNbr);

				return existingCATran;
			}
			else
			{
				CATran existingCATran = PXSelect<CATran, Where<CATran.cashAccountID, Equal<Required<CATran.cashAccountID>>,
									And<CATran.origModule, Equal<Required<CATran.origModule>>,
									And<CATran.origTranType, Equal<Required<CATran.origTranType>>,
									And<CATran.origRefNbr, Equal<Required<CATran.origRefNbr>>,
									And<CATran.origLineNbr, IsNull>>>>>>.Select(graph, cashAccountID, module, tranType, refNbr);

				return existingCATran;
			}
		}

		private static void ValidateCATransfers(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache transfercache = graph.Caches[typeof(CATransfer)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<CATransfer, CATran> res in PXSelectJoin<CATransfer,
						LeftJoin<CATran,
							On<CATran.tranID, Equal<CATransfer.tranIDIn>>>,
						Where<CATransfer.inAccountID, Equal<Required<CATransfer.inAccountID>>,
						And<CATransfer.released, Equal<Required<CATran.released>>,
						And<CATran.tranID, IsNull,
						And<CATransfer.inDate, GreaterEqual<Required<CATransfer.inDate>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.StartDate))
					{
						CATransfer catransfer = (CATransfer)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.CA, CATranType.CATransferIn, catransfer.TransferNbr, null);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								transfercache.SetValue<CATransfer.tranIDIn>(catransfer, catran.TranID);
								transfercache.Update(catransfer);
							}
						}
						else
						{
							transfercache.SetValue<CATransfer.tranIDIn>(catransfer, null);
							transfercache.SetValue<CATransfer.clearedIn>(catransfer, false);
							if (transfercache.GetValue<CATransfer.clearedOut>(catransfer) == null)
							{
								transfercache.SetValue<CATransfer.clearedOut>(catransfer, false);
							}

							CATran catran = TransferCashTranIDAttribute.DefaultValues<CATransfer.tranIDIn>(transfercache, catransfer);

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								long id = Convert.ToInt64(PXDatabase.SelectIdentity());

								transfercache.SetValue<CATransfer.tranIDIn>(catransfer, id);
								transfercache.Update(catransfer);
							}
						}
					}

					foreach (PXResult<CATransfer, CATran> res in PXSelectJoin<CATransfer, 
						LeftJoin<CATran, 
							On<CATran.tranID, Equal<CATransfer.tranIDOut>>>, 
						Where<CATransfer.outAccountID, Equal<Required<CATransfer.outAccountID>>,
						And<CATransfer.released, Equal<Required<CATran.released>>,
						And<CATran.tranID, IsNull,
						And<CATransfer.outDate, GreaterEqual<Required<CATransfer.outDate>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.StartDate))
					{
						CATransfer catransfer = (CATransfer)res;
						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.CA, CATranType.CATransferOut, catransfer.TransferNbr, null);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								transfercache.SetValue<CATransfer.tranIDOut>(catransfer, catran.TranID);
								transfercache.Update(catransfer);
							}
						}
						else
						{
							transfercache.SetValue<CATransfer.tranIDOut>(catransfer, null);
							transfercache.SetValue<CATransfer.clearedOut>(catransfer, false);
							if (transfercache.GetValue<CATransfer.clearedIn>(catransfer) == null)
							{
								transfercache.SetValue<CATransfer.clearedIn>(catransfer, false);
							}

							CATran catran = TransferCashTranIDAttribute.DefaultValues<CATransfer.tranIDOut>(transfercache, catransfer);

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								long id = Convert.ToInt64(PXDatabase.SelectIdentity());

								transfercache.SetValue<CATransfer.tranIDOut>(catransfer, id);
								transfercache.Update(catransfer);
							}
						}
					}

					transfercache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				transfercache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateCAAdjustments(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache adjcache = graph.Caches[typeof(CAAdj)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<CAAdj, CATran> res in PXSelectJoin<CAAdj, 
							LeftJoin<CATran, 
								On<CATran.tranID, Equal<CAAdj.tranID>>,
							LeftJoin<GLTranDoc, 
								On<GLTranDoc.refNbr, Equal<CAAdj.adjRefNbr>, 
								And<GLTranDoc.tranType, Equal<CAAdj.adjTranType>, 
								And<GLTranDoc.tranModule, Equal<BatchModule.moduleCA>>>>>>,
							Where<CAAdj.cashAccountID, Equal<Required<CAAdj.cashAccountID>>,
							And<CAAdj.released, Equal<Required<CATran.released>>,
							And<CATran.tranID, IsNull, 
							And<GLTranDoc.refNbr, IsNull,
							And<CAAdj.tranPeriodID, GreaterEqual<Required<CAAdj.tranPeriodID>>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.FinPeriodID))
					{
						CAAdj caadj = (CAAdj)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.CA, caadj.AdjTranType, caadj.AdjRefNbr, null);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								adjcache.SetValue<CAAdj.tranID>(caadj, catran.TranID);
								adjcache.Update(caadj);
							}
						}
						else
						{
							adjcache.SetValue<CAAdj.tranID>(caadj, null);
							adjcache.SetValue<CAAdj.cleared>(caadj, false);

							CATran catran = AdjCashTranIDAttribute.DefaultValues<CAAdj.tranID>(adjcache, caadj);

							long? id = null;

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								id = Convert.ToInt64(PXDatabase.SelectIdentity());

								graph.SelectTimeStamp();

								adjcache.SetValue<CAAdj.tranID>(caadj, id);
								adjcache.Update(caadj);
							}
						}
					}

					adjcache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				adjcache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateCAExpences(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache expensecache = graph.Caches[typeof(CAExpense)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<CAExpense, CATran> res in PXSelectJoin<CAExpense,
							LeftJoin<CATran,
								On<CATran.tranID, Equal<CAExpense.cashTranID>>>,
							Where<CAExpense.cashAccountID, Equal<Required<CAExpense.cashAccountID>>,
							And<CAExpense.released, Equal<Required<CATran.released>>,
							And<CATran.tranID, IsNull,
							And<CAExpense.tranPeriodID, GreaterEqual<Required<CAExpense.tranPeriodID>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.FinPeriodID))
					{
						var caexpense = (CAExpense)res;
						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.CA, CATranType.CATransferExp, caexpense.RefNbr, caexpense.LineNbr);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								expensecache.SetValue<CAExpense.cashTranID>(caexpense, catran.TranID);
								expensecache.Update(caexpense);
							}
						}
						else
						{
							expensecache.SetValue<CAExpense.cashTranID>(caexpense, null);
							expensecache.SetValue<CAExpense.cleared>(caexpense, false);

							CATran catran = ExpenseCashTranIDAttribute.DefaultValues<CAExpense.cashTranID>(expensecache, caexpense);

							long? id = null;

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								id = Convert.ToInt64(PXDatabase.SelectIdentity());

								graph.SelectTimeStamp();

								expensecache.SetValue<CAExpense.cashTranID>(caexpense, id);
								expensecache.Update(caexpense);
							}
						}
					}

					expensecache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				expensecache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateCADeposits(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache depositcache = graph.Caches[typeof(CADeposit)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<CADeposit, CATran> res in PXSelectJoin<CADeposit,
						LeftJoin<CATran,
							On<CATran.tranID, Equal<CADeposit.tranID>>>,
						Where<CADeposit.cashAccountID, Equal<Required<CADeposit.cashAccountID>>,
						And<CADeposit.released, Equal<Required<CATran.released>>,
						And <CATran.tranID, IsNull,
						And<CADeposit.tranDate, GreaterEqual<Required<CADeposit.tranDate>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.StartDate))
					{
						CADeposit deposit = (CADeposit)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.CA, deposit.TranType, deposit.RefNbr, null);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								depositcache.SetValue<CADeposit.tranID>(deposit, catran.TranID);
								depositcache.Update(deposit);
							}
						}
						else
						{
							depositcache.SetValue<CADeposit.tranID>(deposit, null);
							depositcache.SetValue<CADeposit.cleared>(deposit, false);
							if (depositcache.GetValue<CADeposit.cleared>(deposit) == null)
							{
								depositcache.SetValue<CADeposit.cleared>(deposit, false);
							}

							CATran catran = DepositTranIDAttribute.DefaultValues<CADeposit.tranID>(depositcache, deposit);

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								long id = Convert.ToInt64(PXDatabase.SelectIdentity());

								depositcache.SetValue<CADeposit.tranID>(deposit, id);
								depositcache.Update(deposit);
							}
						}
					}

					foreach (PXResult<CADeposit, CATran> res in PXSelectJoin<CADeposit,
						LeftJoin<CATran,
							On<CATran.tranID, Equal<CADeposit.cashTranID>>>,
						Where<CADeposit.extraCashAccountID, Equal<Required<CADeposit.extraCashAccountID>>,
						And<CADeposit.released, Equal<Required<CATran.released>>,
						And<CATran.tranID, IsNull,
						And<CADeposit.tranDate, GreaterEqual<Required<CADeposit.tranDate>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.StartDate))
					{
						CADeposit deposit = (CADeposit)res;

						if (released)
						{
							var tranType = deposit.TranType == CATranType.CADeposit ? CATranType.CACashDropTransaction : CATranType.CACashDropVoidTransaction;
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.CA, tranType, deposit.RefNbr, null);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								depositcache.SetValue<CADeposit.cashTranID>(deposit, catran.TranID);
								depositcache.Update(deposit);
							}
						}
						else
						{
							depositcache.SetValue<CADeposit.cashTranID>(deposit, null);

							CATran catran = DepositCashTranIDAttribute.DefaultValues<CADeposit.cashTranID>(depositcache, deposit);

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								long id = Convert.ToInt64(PXDatabase.SelectIdentity());

								depositcache.SetValue<CADeposit.cashTranID>(deposit, id);
								depositcache.Update(deposit);
							}
						}
					}

					depositcache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				depositcache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateCADepositDetails(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache depositdetailcache = graph.Caches[typeof(CADepositDetail)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<CADepositDetail, CADeposit, CATran> res in PXSelectJoin<CADepositDetail,
							InnerJoin<CADeposit, On<CADepositDetail.FK.CashAccountDeposit>,
							LeftJoin<CATran, On<CATran.tranID, Equal<CADepositDetail.tranID>>>>,
							Where<CADepositDetail.cashAccountID, Equal<Required<CADepositDetail.cashAccountID>>,
								And<CADeposit.released, Equal<Required<CATran.released>>,
								And<CATran.tranID, IsNull,
								And<CADeposit.tranPeriodID, GreaterEqual<Required<CADeposit.tranPeriodID>>>>>>>
							.Select(graph, cashAccount.CashAccountID, released, period.FinPeriodID))
					{
						CADepositDetail depositDetail = (CADepositDetail)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.CA, depositDetail.TranType, depositDetail.RefNbr, depositDetail.LineNbr);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								depositdetailcache.SetValue<CADepositDetail.tranID>(depositDetail, catran.TranID);
								depositdetailcache.Update(depositDetail);
							}
						}
						else
						{
							depositdetailcache.SetValue<CADepositDetail.tranID>(depositDetail, null);
							CATran catran = DepositDetailTranIDAttribute.DefaultValues<CADepositDetail.tranID>(depositdetailcache, depositDetail);

							long? id = null;

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								id = Convert.ToInt64(PXDatabase.SelectIdentity());

								graph.SelectTimeStamp();

								depositdetailcache.SetValue<CADepositDetail.tranID>(depositDetail, id);
								depositdetailcache.Update(depositDetail);
							}
						}
					}

					depositdetailcache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				depositdetailcache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateARPayments(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache paymentcache = graph.Caches[typeof(ARPayment)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<ARPayment, CATran> res in PXSelectJoin<ARPayment,
							LeftJoin<CATran, On<CATran.tranID, Equal<ARPayment.cATranID>>>,
							Where<ARPayment.cashAccountID, Equal<Required<ARPayment.cashAccountID>>,
							And<ARPayment.released, Equal<Required<CATran.released>>,
							And<CATran.tranID, IsNull,
							And<ARPayment.tranPeriodID, GreaterEqual<Required<ARPayment.tranPeriodID>>>>>>>
							.Select(graph, cashAccount.CashAccountID, released, period.FinPeriodID))
					{
						ARPayment payment = (ARPayment)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.AR, payment.DocType, payment.RefNbr, null);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								paymentcache.SetValue<ARPayment.cATranID>(payment, catran.TranID);
								paymentcache.Update(payment);
							}
						}
						else
						{
							paymentcache.SetValue<ARPayment.cATranID>(payment, null);
							paymentcache.SetValue<ARPayment.cleared>(payment, false);
							CATran catran = null;

							if (payment.DocType.IsIn(ARDocType.CashSale, ARDocType.CashReturn))
							{
								PXCache cashSaleCache = graph.Caches[typeof(ARCashSale)];
								ARCashSale arCashSale = ARCashSale.PK.Find(graph, payment.DocType, payment.RefNbr);
								catran = ARCashSaleCashTranIDAttribute.DefaultValues<ARCashSale.cATranID>(cashSaleCache, arCashSale);
							}
							else
							{
								catran = ARCashTranIDAttribute.DefaultValues<ARPayment.cATranID>(paymentcache, payment);
							}

							long? id = null;

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								id = Convert.ToInt64(PXDatabase.SelectIdentity());

								graph.SelectTimeStamp();

								paymentcache.SetValue<ARPayment.cATranID>(payment, id);
								paymentcache.Update(payment);
							}
						}
					}

					paymentcache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				paymentcache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateAPPayments(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache paymentcache = graph.Caches[typeof(APPayment)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<APPayment, CATran> res in PXSelectJoin<APPayment,
							LeftJoin<CATran, On<CATran.tranID, Equal<APPayment.cATranID>>>,
							Where<APPayment.cashAccountID, Equal<Required<APPayment.cashAccountID>>,
							And<APPayment.released, Equal<Required<CATran.released>>,
							And<CATran.tranID, IsNull,
							And<APPayment.tranPeriodID, GreaterEqual<Required<APPayment.tranPeriodID>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.FinPeriodID))
					{
						APPayment payment = (APPayment)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.AP, payment.DocType, payment.RefNbr, null);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								paymentcache.SetValue<APPayment.cATranID>(payment, catran.TranID);
								paymentcache.Update(payment);
							}
						}
						else
						{
							paymentcache.SetValue<APPayment.cATranID>(payment, null);
							paymentcache.SetValue<APPayment.cleared>(payment, false);


							CATran catran = null;

							if (payment.DocType.IsIn(APDocType.QuickCheck, APDocType.VoidQuickCheck))
							{
								PXCache quickCheckCache = graph.Caches[typeof(APQuickCheck)];
								APQuickCheck arCashSale = APQuickCheck.PK.Find(graph, payment.DocType, payment.RefNbr);
								catran = APQuickCheckCashTranIDAttribute.DefaultValues<APQuickCheck.cATranID>(quickCheckCache, arCashSale);
							}
							else
							{
								catran = APCashTranIDAttribute.DefaultValues<APPayment.cATranID>(paymentcache, payment);
							}

							long? id = null;

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								id = Convert.ToInt64(PXDatabase.SelectIdentity());

								graph.SelectTimeStamp();

								paymentcache.SetValue<APPayment.cATranID>(payment, id);
								paymentcache.Update(payment);
							}
						}
					}

					paymentcache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				paymentcache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateARPaymentChargeTranCharges(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache cache = graph.Caches[typeof(ARPaymentChargeTran)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<ARPaymentChargeTran, CATran> res in PXSelectJoin<ARPaymentChargeTran,
							LeftJoin<CATran, On<CATran.tranID, Equal<ARPaymentChargeTran.cashTranID>>>,
							Where<ARPaymentChargeTran.cashAccountID, Equal<Required<ARPaymentChargeTran.cashAccountID>>,
							And<ARPaymentChargeTran.released, Equal<Required<CATran.released>>,
							And<CATran.tranID, IsNull,
							And<ARPaymentChargeTran.tranPeriodID, GreaterEqual<Required<ARPaymentChargeTran.tranPeriodID>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.FinPeriodID))
					{
						ARPaymentChargeTran chargeTran = (ARPaymentChargeTran)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.AR, chargeTran.DocType, chargeTran.RefNbr, chargeTran.LineNbr);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								cache.SetValue<ARPaymentChargeTran.cashTranID>(chargeTran, catran.TranID);
								cache.Update(chargeTran);
							}
						}
						else
						{
							cache.SetValue<ARPaymentChargeTran.cashTranID>(chargeTran, null);
							cache.SetValue<ARPaymentChargeTran.cleared>(chargeTran, false);


							CATran catran = ARPaymentChargeCashTranIDAttribute.DefaultValues<ARPaymentChargeTran.cashTranID>(cache, chargeTran);

							long? id = null;

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								id = Convert.ToInt64(PXDatabase.SelectIdentity());

								graph.SelectTimeStamp();

								cache.SetValue<ARPaymentChargeTran.cashTranID>(chargeTran, id);
								cache.Update(chargeTran);
							}
						}
					}

					cache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				cache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateAPPaymentChargeTranCharges(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period, bool released)
		{
			using (new PXConnectionScope())
			{
				PXCache cache = graph.Caches[typeof(APPaymentChargeTran)];

				using (PXTransactionScope ts = new PXTransactionScope())
				{
					foreach (PXResult<APPaymentChargeTran, CATran> res in PXSelectJoin<APPaymentChargeTran,
							LeftJoin<CATran, On<CATran.tranID, Equal<APPaymentChargeTran.cashTranID>>>,
							Where<APPaymentChargeTran.cashAccountID, Equal<Required<APPaymentChargeTran.cashAccountID>>,
							And<APPaymentChargeTran.released, Equal<Required<CATran.released>>,
							And<CATran.tranID, IsNull,
							And<APPaymentChargeTran.tranPeriodID, GreaterEqual<Required<APPaymentChargeTran.tranPeriodID>>>>>>>.Select(graph, cashAccount.CashAccountID, released, period.FinPeriodID))
					{
						APPaymentChargeTran chargeTran = (APPaymentChargeTran)res;

						if (released)
						{
							CATran catran = GetCATran(graph, cashAccount.CashAccountID, BatchModule.AP, chargeTran.DocType, chargeTran.RefNbr, chargeTran.LineNbr);

							if (catran?.TranID != null)
							{
								graph.SelectTimeStamp();
								cache.SetValue<APPaymentChargeTran.cashTranID>(chargeTran, catran.TranID);
								cache.Update(chargeTran);
							}
						}
						else
						{
							cache.SetValue<APPaymentChargeTran.cashTranID>(chargeTran, null);
							cache.SetValue<APPaymentChargeTran.cleared>(chargeTran, false);


							CATran catran = APPaymentChargeCashTranIDAttribute.DefaultValues<APPaymentChargeTran.cashTranID>(cache, chargeTran);

							long? id = null;

							if (catran != null)
							{
								SyncronizeClearedAndClearDate(cashAccount, catran);
								catran = (CATran)graph.catrancache.Insert(catran);
								graph.catrancache.PersistInserted(catran);
								id = Convert.ToInt64(PXDatabase.SelectIdentity());

								graph.SelectTimeStamp();

								cache.SetValue<APPaymentChargeTran.cashTranID>(chargeTran, id);
								cache.Update(chargeTran);
							}
						}
					}

					cache.Persist(PXDBOperation.Update);

					ts.Complete(graph);
				}

				cache.Persisted(false);
				graph.catrancache.Persisted(false);
			}
		}

		private static void ValidateCleared(CATranEntryLight graph, CashAccount cashAccount, IFinPeriod period)
		{
			if (cashAccount.Reconcile != true)
			{
				graph.Clear();
				using (new PXConnectionScope())
				{
					using (PXTransactionScope ts = new PXTransactionScope())
					{
						foreach (CATran catran in PXSelect<CATran, Where<CATran.cashAccountID, Equal<Required<CATran.cashAccountID>>,
							And<CATran.tranPeriodID, GreaterEqual<Required<CATran.tranPeriodID>>>>>.Select(graph, cashAccount.CashAccountID, period.FinPeriodID))
						{
							SyncronizeClearedAndClearDate(cashAccount, catran, out var needToSync);
							if (needToSync)
							{
								graph.catrancache.Update(catran);
							}
						}

						graph.catrancache.Persist(PXDBOperation.Update);
						ts.Complete(graph);
					}
					graph.catrancache.Persisted(false);
				}
			}
		}

		private static void SyncronizeClearedAndClearDate(CashAccount cashAccount, CATran catran)
			=> SyncronizeClearedAndClearDate(cashAccount, catran, out var needToSync);

		private static void SyncronizeClearedAndClearDate(CashAccount cashAccount, CATran catran, out bool needToSync)
		{
			needToSync = cashAccount.Reconcile != true && (catran.Cleared != true || catran.TranDate == null);

			if (needToSync)
			{
				catran.Cleared = true;
				catran.ClearDate = catran.TranDate;
			}
		}

		private static void ValidateAccount(CATranEntryLight graph, CashAccount cashAccount)
		{
			using (new PXConnectionScope())
			{
				using (PXTransactionScope ts = new PXTransactionScope())
				{
					Account account = PXSelect<Account, Where<Account.isCashAccount, Equal<False>,
						And<Account.accountID, Equal<Required<Account.accountID>>>>>.Select(graph, cashAccount.AccountID);

					if (account != null)
					{
						account.IsCashAccount = true;
						graph.account.Update(account);
						graph.account.Cache.Persist(PXDBOperation.Update);
						graph.account.Cache.Persisted(false);
					}
					ts.Complete(graph);
				}
			}
		}
	}

	public class CATranEntryLight : CATranEntry
	{
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Batch Number", Enabled = false)]
		public override void CATran_BatchNbr_CacheAttached(PXCache sender) { }

		public PXSelect<CATransfer> transfer;
		public PXSelect<Account> account;

		public PXSelect<ARPaymentChargeTran> arPaymentCharges;
		public PXSelect<APPaymentChargeTran> apPaymentCharges;

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXDBDefaultAttribute))]
		protected virtual void _(Events.CacheAttached<ARPaymentChargeTran.cashAccountID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXDBDefaultAttribute))]
		protected virtual void _(Events.CacheAttached<APPaymentChargeTran.cashAccountID> e) { }
	}

}
