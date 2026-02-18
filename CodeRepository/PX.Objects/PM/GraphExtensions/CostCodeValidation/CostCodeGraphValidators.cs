using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.GL.Reclassification.Common;
using PX.Objects.GL.Reclassification.UI;
using PX.Objects.PO;
using PX.Objects.SO;

using ReclassifyReplaceOptions = PX.Objects.GL.Reclassification.UI.ReclassifyTransactionsProcess.ReplaceOptions;

namespace PX.Objects.PM
{
	public class APInvoiceEntryCostCodeValidator
		: CostCodeInBudgetValidator<APInvoiceEntry, APTran, APTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(APTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class APPaymentEntryCostCodeValidator
		: CostCodeInBudgetValidator<APPaymentEntry, APTran, APTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(APTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class APQuickCheckEntryCostCodeValidator
		: CostCodeInBudgetValidator<APQuickCheckEntry, APTran, APTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(APTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class ARCashSaleEntryCostCodeValidator
		: CostCodeInBudgetValidator<ARCashSaleEntry, ARTran, ARTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(ARTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Income;
	}

	public class ARInvoiceEntryCostCodeValidator
		: CostCodeInBudgetValidator<ARInvoiceEntry, ARTran, ARTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(ARTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Income;
	}

	public class ARPaymentEntryCostCodeValidator
		: CostCodeInBudgetValidator<ARPaymentEntry, ARTran, ARTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(ARTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Income;
	}

	public class ChangeOrderEntryCostCodeValidator
		: CostCodeInBudgetValidator<ChangeOrderEntry, PMChangeOrderLine, PMChangeOrderLine.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(PMChangeOrderLine row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class ChangeOrderEntryCostBudgetCostCodeValidator
		: CostCodeInBudgetValidator<ChangeOrderEntry, PMChangeOrderCostBudget, PMChangeOrderCostBudget.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(PMChangeOrderCostBudget row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.ProjectTaskID,
				AccountGroupID = row.AccountGroupID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class ChangeOrderEntryRevenueBudgetCostCodeValidator
		: CostCodeInBudgetValidator<ChangeOrderEntry, PMChangeOrderRevenueBudget, PMChangeOrderRevenueBudget.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(PMChangeOrderRevenueBudget row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.ProjectTaskID,
				AccountGroupID = row.AccountGroupID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Income;
	}

	public class ExpenseClaimDetailEntryCostCodeValidator
		: CostCodeInBudgetValidator<ExpenseClaimDetailEntry, EPExpenseClaimDetails, EPExpenseClaimDetails.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(EPExpenseClaimDetails row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.ExpenseAccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class ExpenseClaimEntryCostCodeValidator
		: CostCodeInBudgetValidator<ExpenseClaimEntry, EPExpenseClaimDetails, EPExpenseClaimDetails.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(EPExpenseClaimDetails row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountGroupID = row.ExpenseAccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class JournalEntryCostCodeValidator
		: CostCodeInBudgetValidator<JournalEntry, GLTran, GLTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(GLTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};
	}

	public class POOrderEntryCostCodeValidator
		: CostCodeInBudgetValidator<POOrderEntry, POLine, POLine.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(POLine row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.ExpenseAcctID
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class ProformaEntryProgressCostCodeValidator
		: CostCodeInBudgetValidator<ProformaEntry, PMProformaProgressLine, PMProformaProgressLine.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(PMProformaProgressLine row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Income;
	}

	public class ProformaEntryTransactCostCodeValidator
		: CostCodeInBudgetValidator<ProformaEntry, PMProformaTransactLine, PMProformaTransactLine.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(PMProformaTransactLine row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountID = row.AccountID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Income;
	}

	public class ReclassifyTransactionsProcessCostCodeValidator
		: CostCodeInBudgetValidator<ReclassifyTransactionsProcess,
			GLTranForReclassification, GLTranForReclassification.newCostCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(GLTranForReclassification row)
			=> new CostCodeContext
			{
				CostCodeID = row.NewCostCodeID,
				TaskID = row.NewTaskID,
				AccountID = row.NewAccountID,
				IsRowReleased = row.Released
			};
	}

	public class ReclassifyTransactionsProcessReplaceCostCodeValidator
		: CostCodeInBudgetValidator<ReclassifyTransactionsProcess,
			ReclassifyReplaceOptions, ReclassifyReplaceOptions.newCostCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(ReclassifyReplaceOptions row)
			=> new CostCodeContext
			{
				CostCodeID = row.NewCostCodeID,
				TaskID = row.NewTaskID,
				AccountID = row.NewAccountID
			};
	}

	public class RegisterEntryCostCodeValidator
		: CostCodeInBudgetValidator<RegisterEntry, PMTran, PMTran.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(PMTran row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountGroupID = row.AccountGroupID,
				IsRowReleased = row.Released
			};

		protected override string BudgetType => AccountType.Expense;
	}

	public class SOOrderEntryCostCodeValidator
		: CostCodeInBudgetValidator<SOOrderEntry, SOLine, SOLine.costCodeID>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override CostCodeContext GetCostCodeContext(SOLine row)
			=> new CostCodeContext
			{
				CostCodeID = row.CostCodeID,
				TaskID = row.TaskID,
				AccountGroupID = row.SalesAcctID
			};

		protected override string BudgetType => AccountType.Income;
	}
}
