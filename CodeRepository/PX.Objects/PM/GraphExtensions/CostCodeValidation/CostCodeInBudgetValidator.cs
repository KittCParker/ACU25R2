using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.PM
{
	public abstract class CostCodeInBudgetValidator<TGraph, TRow, TCostCodeField> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TRow : class, IBqlTable, new()
		where TCostCodeField : class, IBqlField
	{
		// In derived extensions use: public static bool IsActive() => IsExtensionEnabled().
		public static bool IsExtensionEnabled() => PXAccess.FeatureInstalled<FeaturesSet.costCodes>();

		public class CostCodeContext
		{
			public int? CostCodeID { get; set; }
			public int? TaskID { get; set; }
			public int? AccountID { get; set; }
			public int? AccountGroupID { get; set; }
			public bool? IsRowReleased { get; set; }
		}

		protected abstract CostCodeContext GetCostCodeContext(TRow row);

		protected virtual bool SkipVerificationForDefaultCostCode => false;

		protected virtual string BudgetType => null;

		protected virtual void _(Events.RowSelected<TRow> e)
		{
			var row = e.Row;
			if (row != null)
				ValidateCostCode(row, e.Cache, newCostCodeID: null, skipReleased: true);
		}

		protected virtual void _(Events.FieldVerifying<TRow, TCostCodeField> e)
		{
			var row = e.Row;
			if (row != null)
				ValidateCostCode(row, e.Cache, newCostCodeID: (int?) e.NewValue, skipReleased: false);
		}

		protected virtual void ValidateCostCode(TRow row, PXCache cache,
			int? newCostCodeID, bool skipReleased)
		{
			var costCodeContext = GetCostCodeContext(row);
			if (newCostCodeID != null)
				costCodeContext.CostCodeID = newCostCodeID;

			if (costCodeContext.CostCodeID == null
				|| costCodeContext.TaskID == null
				|| (costCodeContext.AccountID == null && costCodeContext.AccountGroupID == null)
				|| (costCodeContext.IsRowReleased == true && skipReleased))
				return;

			var costCode = PMCostCode.PK.Find(Base, costCodeContext.CostCodeID);
			// No budget validation for inactive cost codes.
			if (costCode?.IsActive != true)
				return;

			if (SkipVerificationForDefaultCostCode && costCode.IsDefault == true)
				return;

			var accountGroup = GetAccountGroup(costCodeContext);
			PMTask task = SelectFrom<PMTask>
				.Where<PMTask.taskID.IsEqual<@P.AsInt>>
				.View
				.ReadOnly
				.Select(Base, costCodeContext.TaskID);
			var project = PMProject.PK.Find(Base, task?.ProjectID);

			if (!HasCostCodeInProjectBudgetLevel(project, accountGroup))
				return;

			PMBudgetedCostCode budgetCostCode = CostCodeSelectorAttribute.GetProjectSpecificRecords(Base,
				costCodeContext.TaskID,
				accountGroup?.GroupID,
				BudgetType,
				costCodeContext.CostCodeID);
			if (budgetCostCode != null)
				return;

			var message = GetValidationMessage(costCode, task, accountGroup, cache, row);
			ShowValidationMessage(cache, row, costCodeContext.CostCodeID, message);
		}

		protected virtual PMAccountGroup GetAccountGroup(CostCodeContext costCodeContext)
		{
			var group = PMAccountGroup.PK.Find(Base, costCodeContext.AccountGroupID);
			if (group != null)
				return group;

			var account = Account.PK.Find(Base, costCodeContext.AccountID);
			group = PMAccountGroup.PK.Find(Base, account?.AccountGroupID);
			return group;
		}

		protected virtual bool HasCostCodeInProjectBudgetLevel(PMProject project, PMAccountGroup accountGroup)
		{
			if (accountGroup?.Type == AccountType.Income)
				// Show warnings only if cost code is contained in revenue budget level for project.
				return project?.BudgetLevel == BudgetLevels.CostCode
					|| project?.BudgetLevel == BudgetLevels.Detail;
			else
				// Show warnings only if cost code is contained in cost budget level for project.
				return project?.CostBudgetLevel == BudgetLevels.CostCode
					|| project?.CostBudgetLevel == BudgetLevels.Detail;
		}

		protected virtual string GetValidationMessage(PMCostCode costCode, PMTask task, PMAccountGroup accountGroup,
			PXCache cache, TRow row)
		{
			var costCodeCD = CostCodeSelectorAttribute.FormatValueByMask<TCostCodeField>(cache, row, costCode.CostCodeCD);
			return string.Format(Messages.CostCodeNotInBudget,
				costCodeCD,
				task.TaskCD.Trim(),
				accountGroup?.GroupCD.Trim());
		}

		protected virtual void ShowValidationMessage(PXCache cache, TRow row, int? costCodeID, string message)
			=> cache.RaiseExceptionHandling<TCostCodeField>(row, costCodeID,
				new PXSetPropertyException(message, PXErrorLevel.Warning));
	}
}
