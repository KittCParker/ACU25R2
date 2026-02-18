#nullable enable

using PX.Data;
using PX.Objects.IN;
using PX.Objects.GL;

namespace PX.Objects.PM.GraphExtensions.AccountGroupDefaulting
{
	public abstract class AccountGroupDefaultingExt<TGraph, TLine> : PXGraphExtension<TGraph>
		where TGraph : PXGraph, new()
		where TLine : class, IBqlTable, new()
	{
		protected abstract string InventoryFieldName { get; }
		protected abstract string ProjectFieldName { get; }
		protected virtual string? TaskFieldName { get; }
		protected abstract string AccountGroupFieldName { get; }
		protected virtual string? AccountTypeFieldName { get; }

		public override void Initialize()
		{
			base.Initialize();
			Base.FieldDefaulting.AddHandler(typeof(TLine), AccountGroupFieldName, AccountGroupFieldDefaulting);
		}

		protected virtual void AccountGroupFieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			if (e.Row != null
				&& !sender.Graph.IsCopyPasteContext
				&& !sender.Graph.IsImportFromExcel
				&& (!sender.Graph.IsImport || sender.Graph.IsImport && sender.Graph.IsMobile) // It's a workaround because isImport = true is coming from the mobile app.
				&& !sender.Graph.IsContractBasedAPI)
			{
				var res = CalculateDefaultAccountGroup(sender, (TLine)e.Row);
				if (res != null)
				{
					e.NewValue = res;
					return;
				}
			}
			// No default found, leave as is
			e.NewValue = e.NewValue ?? sender.GetValue(e.Row, AccountGroupFieldName);
		}

		protected virtual int? CalculateDefaultAccountGroup(PXCache sender, TLine row)
		{
			var projectID = sender.GetValue(row, ProjectFieldName) as int?;
			var inventoryID = sender.GetValue(row, InventoryFieldName) as int?;
			if (projectID == null)
				return null;

			string acctType = GetDefaultAccountType();
			if (!string.IsNullOrEmpty(AccountTypeFieldName))
			{
				var explicitType = sender.GetValue(row, AccountTypeFieldName) as string;
				if (!string.IsNullOrEmpty(explicitType))
					acctType = explicitType;
			}

			if (acctType == GL.AccountType.Income)
			{
				var incomeGroups = PXSelect<PMAccountGroup,
					Where<PMAccountGroup.type, Equal<GL.AccountType.income>,
					  And<PMAccountGroup.isActive, Equal<True>>>>
					.Select(Base);
				if (incomeGroups.Count == 1)
					return ((PMAccountGroup)incomeGroups[0]).GroupID;
			}

			if (inventoryID != null
				&& inventoryID != PMInventorySelectorAttribute.EmptyInventoryID)
			{
				var item = InventoryItem.PK.Find(Base, inventoryID);
				if (item != null)
				{
					var acctID = (acctType == GL.AccountType.Income
								 ? item.SalesAcctID
								 : item.COGSAcctID);
					if (acctID != null)
					{
						var acc = Account.PK.Find(Base, acctID);
						if (acc?.AccountGroupID != null && acc.Type == acctType)
							return acc.AccountGroupID;
					}
				}
			}

			int? taskID = null;
			if (!string.IsNullOrEmpty(TaskFieldName))
			{
				taskID = sender.GetValue(row, TaskFieldName) as int?;
				if (taskID == null)
					return null;
			}

			var task = PMTask.PK.Find(Base, projectID, taskID);
			if (task != null)
			{
				var acctID = (acctType == GL.AccountType.Income
							 ? task.DefaultSalesAccountID
							 : task.DefaultExpenseAccountID);
				if (acctID != null)
				{
					var acc = Account.PK.Find(Base, acctID);
					if (acc?.AccountGroupID != null && acc.Type == acctType)
						return acc.AccountGroupID;
				}
			}
			return null;
		}

		protected virtual string GetDefaultAccountType() => GL.AccountType.Expense;
	}
}
