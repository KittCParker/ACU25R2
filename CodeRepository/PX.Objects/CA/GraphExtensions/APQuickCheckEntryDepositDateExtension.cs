using PX.Data;
using PX.Objects.AP;
using PX.Objects.AP.Standalone;

namespace PX.Objects.CA
{
	public class APQuickCheckEntryDepositDateExtension : PXGraphExtension<APQuickCheckEntry>
	{
		public static bool IsActive() => true;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXSelector(typeof(Search<CADeposit.refNbr, Where<CADeposit.tranType, Equal<Current<APQuickCheck.depositType>>>>))]
		protected virtual void _(Events.CacheAttached<APQuickCheck.depositNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Selector<APQuickCheck.depositNbr, CADeposit.tranDate>))]
		protected virtual void _(Events.CacheAttached<APQuickCheck.depositDate> e) { }
	}
}
