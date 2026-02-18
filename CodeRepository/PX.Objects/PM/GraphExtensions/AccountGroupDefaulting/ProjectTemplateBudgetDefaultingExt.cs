using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM.GraphExtensions.AccountGroupDefaulting;

namespace PX.Objects.PM
{
	public class TemplateRevenueBudgetDefaultingExt
		: AccountGroupDefaultingExt<TemplateMaint, PMRevenueBudget>
	{
		protected override string InventoryFieldName => nameof(PMRevenueBudget.inventoryID);
		protected override string ProjectFieldName => nameof(PMRevenueBudget.projectID);
		protected override string AccountGroupFieldName => nameof(PMRevenueBudget.accountGroupID);

		protected override string GetDefaultAccountType() => GL.AccountType.Income;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
	}

	public class TemplateCostBudgetDefaultingExt
		: AccountGroupDefaultingExt<TemplateMaint, PMCostBudget>
	{
		protected override string InventoryFieldName => nameof(PMCostBudget.inventoryID);
		protected override string ProjectFieldName => nameof(PMCostBudget.projectID);
		protected override string AccountGroupFieldName => nameof(PMCostBudget.accountGroupID);

		protected override string GetDefaultAccountType() => GL.AccountType.Expense;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
	}
}
