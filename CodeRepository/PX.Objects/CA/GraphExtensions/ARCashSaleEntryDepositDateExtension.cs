using PX.Data;
using PX.Objects.AR.Standalone;
using PX.Objects.AR;

namespace PX.Objects.CA
{
	public class ARCashSaleEntryDepositDateExtension : PXGraphExtension<ARCashSaleEntry>
	{
		public static bool IsActive() => true;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXSelector(typeof(Search<CADeposit.refNbr, Where<CADeposit.tranType, Equal<Current<ARCashSale.depositType>>>>))]
		protected virtual void _(Events.CacheAttached<ARCashSale.depositNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Selector<ARCashSale.depositNbr, CADeposit.tranDate>))]
		protected virtual void _(Events.CacheAttached<ARCashSale.depositDate> e) { }
	}
}
