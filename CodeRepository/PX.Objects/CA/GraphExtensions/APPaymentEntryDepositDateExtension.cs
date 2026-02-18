using PX.Data;
using PX.Objects.AP;

namespace PX.Objects.CA
{
	public class APPaymentEntryDepositDateExtension : PXGraphExtension<APPaymentEntry>
	{
		public static bool IsActive() => true;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Selector<APPayment.depositNbr, CADeposit.tranDate>))]
		protected virtual void _(Events.CacheAttached<APPayment.depositDate> e) { }
	}
}
