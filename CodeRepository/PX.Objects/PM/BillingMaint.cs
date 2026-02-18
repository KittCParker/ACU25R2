using PX.Data;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public class BillingMaint : PXGraph<BillingMaint, PMBilling>
	{
		// ReSharper disable InconsistentNaming
		[InjectDependency]
		private ICurrentUserInformationProvider _currentUserInformationProvider { get; set; }
		// ReSharper restore InconsistentNaming

		#region Metadata for PMFormulaEditor (only for Classic UI)
		public PXSelect<PMTran> PMTranMetaData;
		public PXSelect<PMProject> PMProjectMetaData;
		public PXSelect<PMTask> PMTaskMetaData;
		public PXSelect<PMAccountGroup> PMAccountGroupMetaData;
		public PXSelect<PMBudget> PMBudget;
		public PXSelect<PX.Objects.EP.EPEmployee> EmployeesMetaData;
		public PXSelect<PX.Objects.AP.Vendor> VendorMetaData;
		public PXSelect<PX.Objects.AR.Customer> CustomerMetaData;
		public PXSelect<PX.Objects.IN.InventoryItem> InventoryItemMetaData;
		#endregion

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Billing Rule ID", Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<PMBilling.billingID> e) { }

		public PXSelect<PMBilling> Billing;
		public PXSelect<PMBillingRule, Where<PMBillingRule.billingID, Equal<Current<PMBilling.billingID>>>> BillingRules;
		public PXSelect<PMBillingRule, Where<PMBillingRule.billingID, Equal<Current<PMBilling.billingID>>, And<PMBillingRule.stepID, Equal<Current<PMBillingRule.stepID>>>>> BillingRule;

		#region Event Handlers

		protected virtual void PMBillingRule_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			var row = e.Row as PMBillingRule;
			if (row != null)
			{
				PXUIFieldAttribute.SetVisible<PMBillingRule.subMask>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.subMaskBudget>(sender, e.Row, row.Type == PMBillingType.Budget);
				PXUIFieldAttribute.SetVisible<PMBillingRule.branchSourceBudget>(sender, e.Row, ShowBranchOptions() && row.Type == PMBillingType.Budget);
				PXUIFieldAttribute.SetVisible<PMBillingRule.accountID>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.accountGroupID>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.amountFormula>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.qtyFormula>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.rateTypeID>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.noRateOption>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.includeNonBillable>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.copyNotes>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.includeZeroAmountAndQty>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.includeZeroAmount>(sender, e.Row, row.Type == PMBillingType.Budget);
				PXUIFieldAttribute.SetVisible<PMBillingRule.groupByDate>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.groupByEmployee>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.groupByItem>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.groupByVendor>(sender, e.Row, row.Type == PMBillingType.Transaction);
				PXUIFieldAttribute.SetVisible<PMBillingRule.branchSource>(sender, e.Row, ShowBranchOptions() && row.Type == PMBillingType.Transaction);

				PXUIFieldAttribute.SetEnabled<PMBillingRule.amountFormula>(sender, e.Row, true);
				PXUIFieldAttribute.SetEnabled<PMBillingRule.qtyFormula>(sender, e.Row, true);
				PXUIFieldAttribute.SetEnabled<PMBillingRule.invoiceFormula>(sender, e.Row, true);
				PXUIFieldAttribute.SetEnabled<PMBillingRule.descriptionFormula>(sender, e.Row, true);
			}
		}

		public static IDictionary<string, string> GetAccountSources(string billingType)
		{
			var valueCollection = new Dictionary<string, string>();
			bool isTransaction = billingType == PMBillingType.Transaction;

			if (isTransaction)
			{
				valueCollection.Add(PMAccountSource.None, Messages.GetLocal(Messages.AccountSource_SourceTransaction));
				valueCollection.Add(PMAccountSource.BillingRule, Messages.GetLocal(Messages.AccountSource_BillingRule));
			}
			else
			{
				valueCollection.Add(PMAccountSource.AccountGroup, Messages.GetLocal(Messages.AccountSource_AccountGroup));
			}

			valueCollection.Add(PMAccountSource.Project, Messages.GetLocal(Messages.AccountSource_Project));
			valueCollection.Add(PMAccountSource.Task, Messages.GetLocal(Messages.AccountSource_Task));
			valueCollection.Add(PMAccountSource.InventoryItem, Messages.GetLocal(Messages.AccountSource_InventoryItem));

			if (isTransaction)
			{
				valueCollection.Add(PMAccountSource.Customer, Messages.GetLocal(Messages.AccountSource_Customer));
				valueCollection.Add(PMAccountSource.Employee, Messages.GetLocal(Messages.AccountSource_Employee));
			}

			return valueCollection;
		}

		[Obsolete("Remove due to AC-295442.")]
		protected virtual void _(Events.RowUpdated<PMBillingRule> e) {}

		[Obsolete("Remove due to AC-295442.")]
		protected virtual void _(Events.RowPersisting<PMBilling> e) {}

		protected virtual void _(Events.FieldSelecting<PMBillingRule, PMBillingRule.accountSource> e)
		{
			if (e.Row != null)
			{
				IDictionary<string, string> accountSources = GetAccountSources(e.Row.Type);

				string[] allowedValues = accountSources.Keys.ToArray();
				string[] allowedLabels = accountSources.Values.ToArray();

				e.ReturnState = PXStringState.CreateInstance(e.ReturnState, 1, false, typeof(PMBillingRule.accountSource).Name, true, 1, null, allowedValues, allowedLabels, true, allowedValues[0]);
			}
		}

		protected virtual void PMBillingRule_Type_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			PMBillingRule row = e.Row as PMBillingRule;
			if (row == null) return;

			if (row.Type == PMBillingType.Budget)
			{
				row.AccountGroupID = null;
				row.AccountSource = PMAccountSource.AccountGroup;
			}
			else
			{
				row.AccountSource = PMAccountSource.None;
			}

			row.AccountID = null;
			row.SubID = null;

		}

		protected virtual void PMBillingRule_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			PMBillingRule row = e.Row as PMBillingRule;

			if (row == null) return;

			if (row.Type == PMBillingType.Transaction && row.AccountGroupID == null)
			{
				sender.RaiseExceptionHandling<PMBillingRule.accountGroupID>(row, null, new PXSetPropertyException<PMBillingRule.accountGroupID>(ErrorMessages.FieldIsEmpty, $"[{nameof(PMBillingRule.accountGroupID)}]"));
			}

			if (row.BranchSourceBudget == PMAccountSource.BillingRule && !row.TargetBranchID.HasValue)
			{
				sender.RaiseExceptionHandling<PMBillingRule.targetBranchID>(
					row, null, new PXSetPropertyException<PMBillingRule.targetBranchID>(Messages.BillingRuleDestinationBranchCannotBeEmpty));
			}

			if (row.AccountSource == PMAccountSource.BillingRule && !row.AccountID.HasValue)
			{
				sender.RaiseExceptionHandling<PMBillingRule.accountID>(
					row, null, new PXSetPropertyException<PMBillingRule.accountID>(Messages.BillingRuleSalesAccountCannotBeEmpty));
			}

			if (row.SubMask == null)
			{
				if (PXAccess.FeatureInstalled<FeaturesSet.subAccount>())
					sender.RaiseExceptionHandling<PMBillingRule.subMask>(row, null, new PXSetPropertyException<PMBillingRule.subID>(ErrorMessages.FieldIsEmpty, $"[{nameof(PMBillingRule.subMask)}]"));
			}
			else if (row.SubMask.Contains(AcctSubDefault.BillingRule) && !row.SubID.HasValue)
			{
				sender.RaiseExceptionHandling<PMBillingRule.subID>(
					row, null, new PXSetPropertyException<PMBillingRule.subID>(Messages.BillingRuleSalesSubaccountCannotBeEmpty));
			}

			if (row.SubMaskBudget == null)
			{
				if (PXAccess.FeatureInstalled<FeaturesSet.subAccount>())
					sender.RaiseExceptionHandling<PMBillingRule.subMaskBudget>(row, null, new PXSetPropertyException<PMBillingRule.subID>(ErrorMessages.FieldIsEmpty, $"[{nameof(PMBillingRule.subMaskBudget)}]"));
			}
			else if (row.SubMaskBudget.Contains(AcctSubDefault.BillingRule) && !row.SubID.HasValue)
			{
				sender.RaiseExceptionHandling<PMBillingRule.subID>(
					row, null, new PXSetPropertyException<PMBillingRule.subID>(Messages.BillingRuleSalesSubaccountCannotBeEmpty));
			}
		}

		#endregion

		public virtual bool ShowBranchOptions()
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.branch>())
				return false;

			var ids = _currentUserInformationProvider.GetActiveBranches();

			return !(ids == null || ids.Count() <= 1);
		}

		[Obsolete("Remove due to AC-295442.")]
		protected virtual bool DoesExistActiveBillingRuleWithTheSameAccountGroupId(
			int? accountGroupId, int? exceptStepId)
			=> throw new NotImplementedException();

		[Obsolete("Remove due to AC-295442.")]
		protected virtual PMAccountGroup GetRepeatingAccountGroup(
			out PMBillingRule ruleWithRepeatingAccountGroupId)
			=> throw new NotImplementedException();

		[Obsolete("Remove due to AC-295442.")]
		protected virtual PMAccountGroup GetAccountGroupByGroupId(int? groupId)
			=> throw new NotImplementedException();
	}
}
