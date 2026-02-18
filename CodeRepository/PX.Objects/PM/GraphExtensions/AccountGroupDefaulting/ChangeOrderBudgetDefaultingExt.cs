using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM.GraphExtensions.AccountGroupDefaulting;

namespace PX.Objects.PM
{
	public class ChangeOrderRevenueBudgetDefaultingExt : AccountGroupDefaultingExt<ChangeOrderEntry, PMChangeOrderRevenueBudget>
	{
		protected override string InventoryFieldName => nameof(PMChangeOrderRevenueBudget.inventoryID);
		protected override string ProjectFieldName => nameof(PMChangeOrderRevenueBudget.projectID);
		protected override string TaskFieldName => nameof(PMChangeOrderRevenueBudget.projectTaskID);
		protected override string AccountGroupFieldName => nameof(PMChangeOrderRevenueBudget.accountGroupID);
		protected override string GetDefaultAccountType() => GL.AccountType.Income;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
	}

	public class ChangeOrderCostBudgetDefaultingExt : AccountGroupDefaultingExt<ChangeOrderEntry, PMChangeOrderCostBudget>
	{
		protected override string InventoryFieldName => nameof(PMChangeOrderCostBudget.inventoryID);
		protected override string ProjectFieldName => nameof(PMChangeOrderCostBudget.projectID);
		protected override string TaskFieldName => nameof(PMChangeOrderCostBudget.projectTaskID);
		protected override string AccountGroupFieldName => nameof(PMChangeOrderCostBudget.accountGroupID);
		protected override string GetDefaultAccountType() => GL.AccountType.Expense;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
	}
}
