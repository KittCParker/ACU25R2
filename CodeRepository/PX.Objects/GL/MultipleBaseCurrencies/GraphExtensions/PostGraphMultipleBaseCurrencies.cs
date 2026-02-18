using PX.Data;
using PX.Objects.CS;
using PX.Objects.CM;

namespace PX.Objects.GL
{
	public sealed class PostGraphMultipleBaseCurrencies : PXGraphExtension<PostGraph>
	{

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate void PostBatchProcDelegate(Batch b, bool createintercompany);
		/// Overrides <seealso cref="PostGraph.PostBatchProc(Batch, bool)"/>
		[PXOverride]
		public void PostBatchProc(Batch b, bool createintercompany,
			PostBatchProcDelegate base_PostBatchProc) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			CheckBatchAndLedgerBaseCurrency(Base.Caches<Batch>(), b);
			base_PostBatchProc(b, createintercompany);
		}

		public delegate void ReleaseBatchProcDelegate(Batch b, bool unholdBatch = false);
		/// Overrides <seealso cref="PostGraph.ReleaseBatchProc(Batch, bool)"/>
		[PXOverride]
		public void ReleaseBatchProc(Batch b, bool unholdBatch = false,
			ReleaseBatchProcDelegate base_ReleaseBatchProc = null) // TODO: use generic delegate instead (Action<...> or Func<...>), don't use default values
		{
			CheckBatchAndLedgerBaseCurrency(Base.Caches<Batch>(), b);
			base_ReleaseBatchProc(b, unholdBatch);
		}

		protected void CheckBatchAndLedgerBaseCurrency(PXCache cache, Batch batch)
		{
			CurrencyInfo tranCurrencyInfo = PXSelect<CurrencyInfo, Where<CurrencyInfo.curyInfoID, Equal<Required<CurrencyInfo.curyInfoID>>>>
											.Select(cache.Graph, batch.CuryInfoID);
			Ledger ledger = Ledger.PK.Find(cache.Graph, batch.LedgerID) as Ledger;

			if (tranCurrencyInfo != null && ledger != null
				&& !tranCurrencyInfo.BaseCuryID.Equals(ledger.BaseCuryID))
			{
				throw new PXException(Messages.IncorrectBaseCurrency, ledger.LedgerCD);
			}
		}
	}
}
