using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PM.ChangeRequest;
using PX.Objects.PM.GraphExtensions.AccountGroupDefaulting;

namespace PX.Objects.PM
{
	public class ChangeRequestCostBudgetDefaultingExt
		: AccountGroupDefaultingExt<ChangeRequestEntry, PMChangeRequestLine>
	{
		protected override string InventoryFieldName => nameof(PMChangeRequestLine.inventoryID);
		protected override string ProjectFieldName => nameof(PMChangeRequestLine.projectID);
		protected override string TaskFieldName => nameof(PMChangeRequestLine.costTaskID);
		protected override string AccountGroupFieldName => nameof(PMChangeRequestLine.costAccountGroupID);

		protected override string GetDefaultAccountType() => GL.AccountType.Expense;

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
	}

	public class ChangeRequestRevenueBudgetDefaultingExt
		: AccountGroupDefaultingExt<ChangeRequestEntry, PMChangeRequestLine>
	{
		protected override string InventoryFieldName => nameof(PMChangeRequestLine.revenueInventoryID);
		protected override string ProjectFieldName => nameof(PMChangeRequestLine.projectID);
		protected override string TaskFieldName => nameof(PMChangeRequestLine.revenueTaskID);
		protected override string AccountGroupFieldName => nameof(PMChangeRequestLine.revenueAccountGroupID);

		protected override string GetDefaultAccountType() => GL.AccountType.Income;

		protected override int? CalculateDefaultAccountGroup(PXCache sender, PMChangeRequestLine row)
		{
			if (row.ProjectID == null)
				return null;

			var incomeGroups = PXSelect<PMAccountGroup,
				Where<PMAccountGroup.type, Equal<GL.AccountType.income>,
				  And<PMAccountGroup.isActive, Equal<True>>>>
				.Select(Base);
			if (incomeGroups.Count == 1)
				return ((PMAccountGroup)incomeGroups[0]).GroupID;

			if (row.CostAccountGroupID != null)
			{
				var costAG = PMAccountGroup.PK.Find(Base, row.CostAccountGroupID);
				if (costAG?.RevenueAccountGroupID != null)
					return costAG.RevenueAccountGroupID;
			}

			if (row.RevenueInventoryID != null
				&& row.RevenueInventoryID != PMInventorySelectorAttribute.EmptyInventoryID)
			{
				var item = InventoryItem.PK.Find(Base, row.RevenueInventoryID);
				if (item?.SalesAcctID != null)
				{
					var acc = Account.PK.Find(Base, item.SalesAcctID);
					if (acc?.AccountGroupID != null && acc.Type == GetDefaultAccountType())
						return acc.AccountGroupID;
				}
			}

			if (row.RevenueTaskID == null)
				return null;

			var task = PMTask.PK.Find(Base, row.ProjectID, row.RevenueTaskID);
			if (task?.DefaultSalesAccountID != null)
			{
				var acc = Account.PK.Find(Base, task.DefaultSalesAccountID);
				if (acc?.AccountGroupID != null && acc.Type == GetDefaultAccountType())
					return acc.AccountGroupID;
			}

			return null;
		}

		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
	}
}
