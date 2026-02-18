#nullable enable

namespace PX.Objects.PM
{
	public static class BudgetLevelHelper
	{
		public static bool ContainsItem(string budgetLevel)
			=> budgetLevel == BudgetLevels.Item || budgetLevel == BudgetLevels.Detail;

		public static bool ContainsCostCode(string budgetLevel)
			=> budgetLevel == BudgetLevels.CostCode || budgetLevel == BudgetLevels.Detail;
	}
}
