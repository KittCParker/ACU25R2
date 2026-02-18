using System.Collections;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.PR
{
	public class PRxCAReconEntry : PXGraphExtension<CAReconEntry>
	{
		public PXSelectJoin<CAReconEntry.CATranInBatch,
			InnerJoinSingleTable<PRPayment,
				On<PRPayment.caTranID, Equal<CAReconEntry.CATranInBatch.tranID>>,
			InnerJoin<CABatchDetail,
				On<BatchModule.modulePR, Equal<CABatchDetail.origModule>,
				And<PRPayment.docType, Equal<CABatchDetail.origDocType>,
				And<PRPayment.refNbr, Equal<CABatchDetail.origRefNbr>>>>>>,
			Where<CABatchDetail.batchNbr, Equal<Required<CABatch.batchNbr>>>> PRPaymentTransactionsInBatch;

		public PXSelectJoin<CAReconEntry.CATranInBatch,
			InnerJoinSingleTable<PRDirectDepositSplit,
				On<PRDirectDepositSplit.caTranID, Equal<CAReconEntry.CATranInBatch.tranID>>,
			InnerJoin<CABatchDetail,
				On<BatchModule.modulePR, Equal<CABatchDetail.origModule>,
				And<PRDirectDepositSplit.docType, Equal<CABatchDetail.origDocType>,
				And<PRDirectDepositSplit.refNbr, Equal<CABatchDetail.origRefNbr>,
				And<PRDirectDepositSplit.lineNbr, Equal<CABatchDetail.origLineNbr>>>>>>>,
			Where<CABatchDetail.batchNbr, Equal<Required<CABatch.batchNbr>>>> PRDDSplitTransactionsInBatch;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		public delegate IEnumerable ViewDocDelegate(PXAdapter adapter);

		/// Overrides <seealso cref="CAReconEntry.ViewDoc(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ViewDoc(PXAdapter adapter,
			ViewDocDelegate base_ViewDoc) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			CAReconEntry.CATranExt caTransaction = Base.CAReconTranRecords.Current;
			if (caTransaction == null || caTransaction.OrigModule != BatchModule.PR)
				return base_ViewDoc(adapter);

			if (caTransaction.OrigTranType == CATranType.CABatch)
			{
				PRCABatch directDepositBatch =
					SelectFrom<PRCABatch>
						.Where<PRCABatch.batchNbr.IsEqual<P.AsString>.And<CABatch.origModule.IsEqual<BatchModule.modulePR>>>.View
						.SelectSingleBound(Base, null, caTransaction.OrigRefNbr);

				PRDirectDepositBatchEntry graph = PXGraph.CreateInstance<PRDirectDepositBatchEntry>();
				graph.Document.Current = directDepositBatch;
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);

				return adapter.Get();
			}

			PRPayment payment =
				SelectFrom<PRPayment>
					.Where<PRPayment.refNbr.IsEqual<P.AsString>.And<PRPayment.docType.IsEqual<P.AsString>>>.View
					.SelectSingleBound(Base, null, caTransaction.OrigRefNbr, caTransaction.OrigTranType);

			if (payment != null)
			{
				PRPayChecksAndAdjustments graph = PXGraph.CreateInstance<PRPayChecksAndAdjustments>();
				graph.Document.Current = payment;
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
			}
			return adapter.Get();
		}

		public delegate void UpdateBatchTransactionsDelegate(CAReconEntry.CATranExt row);

		/// Overrides <seealso cref="CAReconEntry.UpdateBatchTransactions(CAReconEntry.CATranExt)"/>
		[PXOverride]
		public void UpdateBatchTransactions(CAReconEntry.CATranExt row,
			UpdateBatchTransactionsDelegate base_UpdateBatchTransactions) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_UpdateBatchTransactions(row);

			if (row.OrigModule == BatchModule.PR && row.OrigTranType == CATranType.CABatch)
			{
				foreach (CAReconEntry.CATranInBatch innerTran in PRPaymentTransactionsInBatch.Select(row.OrigRefNbr))
				{
					innerTran.CopyFrom(row);
					PRPaymentTransactionsInBatch.Update(innerTran);
				}
				foreach (CAReconEntry.CATranInBatch innerTran in PRDDSplitTransactionsInBatch.Select(row.OrigRefNbr))
				{
					innerTran.CopyFrom(row);
					PRDDSplitTransactionsInBatch.Update(innerTran);
				}

				Base.UpdateBatch(row);
			}
		}

		public delegate bool SkipTransactionDelegate(CATran caTran, CABatch batch);

		/// Overrides <seealso cref="CAReconEntry.SkipTransaction(CATran, CABatch)"/>
		[PXOverride]
		public bool SkipTransaction(CATran caTran, CABatch batch,
			SkipTransactionDelegate base_SkipTransaction) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (caTran.OrigModule == BatchModule.PR)
			{
				PaymentMethod pm = PXSelect<PaymentMethod, Where<PaymentMethod.paymentMethodID, Equal<Required<PaymentMethod.paymentMethodID>>>>.Select(this.Base, batch.PaymentMethodID);
				var pmExt = PXCache<PaymentMethod>.GetExtension<PRxPaymentMethod>(pm);

				return pmExt.PRPrintChecks == true;
			}

			return base_SkipTransaction(caTran, batch);
		}
	}
}
