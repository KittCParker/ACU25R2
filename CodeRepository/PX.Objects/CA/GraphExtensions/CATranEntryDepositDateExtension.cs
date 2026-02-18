using PX.Data;

namespace PX.Objects.CA
{
	public class CATranEntryDepositDateExtension : PXGraphExtension<CATranEntry>
	{
		public static bool IsActive() => true;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Selector<CAAdj.depositNbr, CADeposit.tranDate>))]
		protected virtual void _(Events.CacheAttached<CAAdj.depositDate> e) { }
	}
}
