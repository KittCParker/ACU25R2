using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.Common.Formula;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using System.Collections.Generic;

namespace PX.Objects.SO
{
	public class SOOrderEntryVisibilityRestriction : PXGraphExtension<SOOrderEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		public delegate void CopyPasteGetScriptDelegate(bool isImportSimple, List<Api.Models.Command> script, List<Api.Models.Container> containers);

		/// Overrides <seealso cref="SOOrderEntry.CopyPasteGetScript(bool, List{Api.Models.Command}, List{Api.Models.Container})"/>
		[PXOverride]
		public void CopyPasteGetScript(bool isImportSimple, List<Api.Models.Command> script, List<Api.Models.Container> containers,
			CopyPasteGetScriptDelegate base_CopyPasteGetScript) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_CopyPasteGetScript(isImportSimple, script, containers);

			Common.Utilities.SetFieldCommandToTheTop(
				script, containers, nameof(Base.CurrentDocument), nameof(SOOrder.BranchID));
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictVendorByUserBranches]
		public void _(Events.CacheAttached<SOLine.vendorID> e)
		{
		}
	}


	public sealed class SOOrderVisibilityRestriction : PXCacheExtension<SOOrder>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.visibilityRestriction>();
		}

		#region BranchID
		[Branch(typeof(AccessInfo.branchID), IsDetail = false, TabOrder = 0)]
		[PXFormula(typeof(Switch<
				Case<Where<IsCopyPasteContext, Equal<True>, And<Current2<SOOrder.branchID>, IsNotNull>>, Current2<SOOrder.branchID>,
				Case<Where<SOOrder.customerLocationID, IsNotNull,
						And<Selector<SOOrder.customerLocationID, Location.cBranchID>, IsNotNull>>,
					Selector<SOOrder.customerLocationID, Location.cBranchID>,
				Case<Where<Current2<SOOrder.customerID>, IsNotNull,
						And<Selector<Current2<SOOrder.customerID>, Customer.cOrgBAccountID>, IsNotNull,
						And<Not<Selector<Current2<SOOrder.customerID>, Customer.cOrgBAccountID>, RestrictByBranch<Current2<SOOrder.branchID>>>>>>,
					Null,
				Case<Where<Current2<SOOrder.branchID>, IsNotNull>,
					Current2<SOOrder.branchID>>>>>,
				Current<AccessInfo.branchID>>), KeepIdleSelfUpdates = true)]
		public int? BranchID { get; set; }
		#endregion

		#region CustomerID
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[RestrictCustomerByBranch(typeof(BAccountR.cOrgBAccountID),
			WhereType: typeof(Or<Current<SOOrder.behavior>, Equal<SOBehavior.tR>>),
			branchID: typeof(SOOrder.branchID))]
		public int? CustomerID { get; set; }
		#endregion
	}
}
