using PX.Data;
using PX.Objects.AR;

namespace PX.Objects.CA
{
	public class ARPaymentEntryDepositDateExtension : PXGraphExtension<ARPaymentEntry>
	{
		public static bool IsActive() => true;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Selector<ARPayment.depositNbr, CADeposit.tranDate>))]
		protected virtual void _(Events.CacheAttached<ARPayment.depositDate> e) { }
	}
}
