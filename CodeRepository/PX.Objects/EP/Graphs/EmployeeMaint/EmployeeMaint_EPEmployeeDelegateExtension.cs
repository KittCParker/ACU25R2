using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.EP
{
	/// <exclude/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class EmployeeMaint_EPEmployeeDelegateExtension : PX.Objects.Extension.EPEmployeeDelegateExtension<EmployeeMaint>
	{
		public static bool IsActive() => IsExtensionActive();

		#region Override

		public override void Initialize()
		{
			base.Initialize();

			Delegates.WhereNew<Where2<Where<
				EPWingman.employeeID.IsEqual<EPEmployee.bAccountID.FromCurrent>>,
				And2<Where<EPWingman.delegationOf, NotEqual<EPDelegationOf.approvals>,
					Or<FeatureInstalled<FeaturesSet.approvalWorkflow>>>,
				And2<Where<EPWingman.delegationOf, NotEqual<EPDelegationOf.expenses>,
					Or<FeatureInstalled<FeaturesSet.expenseManagement>>>,
				And<Where<EPWingman.delegationOf, NotEqual<EPDelegationOf.timeEntries>,
					Or2<FeatureInstalled<FeaturesSet.financialAdvanced>,
					Or<FeatureInstalled<FeaturesSet.timeReportingModule>>>>>>>>>();
		}

		#endregion

		#region Events

		#region CachAttach

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<EPEmployee.bAccountID, NotEqual<Current<EPEmployee.bAccountID>>>), null)]
		protected virtual void _(Events.CacheAttached<EPWingman.wingmanID> e) { }

		#endregion

		#endregion
	}
}
