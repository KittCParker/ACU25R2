using PX.Data;
using PX.Objects.CS;
using System.Collections.Generic;

namespace PX.Objects.EP
{
	public class ExpenseClaimDetailBankFeedExt : PXGraphExtension<ExpenseClaimDetailEntry>
	{
		public delegate void CopyPasteGetScriptDelegate(bool isImportSimple, List<Api.Models.Command> script, List<Api.Models.Container> containers);

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();
		}

		protected virtual void _(Events.FieldUpdated<EPExpenseClaimDetails.hold> e)
		{
			var row = e.Row as EPExpenseClaimDetails;
			if (row == null) return;

			bool? oldValue = (bool?)e.OldValue;

			var bankFeedExt = PXCache<EPExpenseClaimDetails>.GetExtension<DAC.ExpenseClaimDetailsBankFeedExt>(row);

			if (oldValue == true && row.Hold == false && bankFeedExt.BankTranStatus == EPBankTranStatus.Pending)
			{
				throw new PXException(Messages.BankTranIsPending);
			}
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXSubordinateAndWingmenSelectorAttribute))]
		[PXConfigureSubordinateAndWingmenSelector]
		protected virtual void _(Events.CacheAttached<EPExpenseClaimDetails.employeeID> e)
		{
		}

		/// Overrides <seealso cref="PXGraph.CopyPasteGetScript(bool, List{Api.Models.Command}, List{Api.Models.Container})"/>
		[PXOverride]
		public void CopyPasteGetScript(bool isImportSimple, List<Api.Models.Command> script, List<Api.Models.Container> containers,
			CopyPasteGetScriptDelegate base_CopyPasteGetScript) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_CopyPasteGetScript(isImportSimple, script, containers);

			int bankTranStatusIndex = script.FindIndex(i => i.FieldName == nameof(DAC.ExpenseClaimDetailsBankFeedExt.BankTranStatus));

			if (bankTranStatusIndex == -1) return;

			script.RemoveAt(bankTranStatusIndex);
			containers.RemoveAt(bankTranStatusIndex);
		}
	}
}
