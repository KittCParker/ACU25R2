using System.Collections;

using PX.Data;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.PR
{
	public class PRxCATranEnq : PXGraphExtension<CATranEnq>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		/// Overrides <seealso cref="CATranEnq.ViewBatchPayment(PXAdapter)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public IEnumerable ViewBatchPayment(PXAdapter adapter)
		{
			var currentTran = Base.CATranListRecords.Current;
			if (currentTran?.OrigModule == BatchModule.PR)
			{
				var prBatchEntry = PXGraph.CreateInstance<PRDirectDepositBatchEntry>();
				prBatchEntry.Document.Current = PRCABatch.PK.Find(prBatchEntry, currentTran.BatchPaymentRefNbr);
				PXRedirectHelper.TryRedirect(prBatchEntry, PXRedirectHelper.WindowMode.NewWindow);
			}
			return adapter.Get();
		}

		/// Overrides <seealso cref="CATranEnq.ViewDoc(PXAdapter)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public IEnumerable ViewDoc(PXAdapter adapter)
		{
			var currentTran = Base.CATranListRecords.Current;
			if (currentTran?.OrigModule == BatchModule.PR)
			{
				var destinationGraph = PXGraph.CreateInstance<PRPayChecksAndAdjustments>();
				destinationGraph.Document.Current = PRPayment.PK.Find(destinationGraph, currentTran.OrigTranType, currentTran.OrigRefNbr);
				PXRedirectHelper.TryRedirect(destinationGraph, PXRedirectHelper.WindowMode.NewWindow);
			}
			return adapter.Get();
		}
	}
}
