using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using CommonServiceLocator;

using PX.Common;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CN.ProjectAccounting.AP.CacheExtensions;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;

namespace PX.Objects.PM
{
	[PXDBInt]
	[PXInt]
	[PXUIField(DisplayName = "Cost Code", FieldClass = COSTCODE)]
	public class CostCodeAttribute : PXEntityAttribute, IPXRowPersistingSubscriber, IPXFieldVerifyingSubscriber,
									 IPXRowSelectedSubscriber
	{
		public const string COSTCODE = "COSTCODE";
		protected Type task;
		public bool AllowNullValue { get; set; }
		public bool SkipVerification { get; set; }
		public bool SkipVerificationForDefault { get; set; }
		public bool AllowNullValueIfReleased { get; set; }
		public Type ReleasedField { get; set; }
		/// <summary>
		/// If you want to use new default-handling logic that is based on ProjectTask, InventoryItem, and Vendor.
		/// </summary>
		public bool UseNewDefaulting { get; set; }
		/// <summary>
		/// If you want to erase the cost code for an empty project.
		/// </summary>
		public Type ProjectField { get; set; }
		/// <summary>
		/// If you want to set the default cost code according to the item.
		/// </summary>
		public Type InventoryField { get; set; }
		/// <summary>
		/// If you want to set the default cost code according to the vendor.
		/// </summary>
		public Type VendorField { get; set; }

		public CostCodeAttribute() : this(null, null, null)
		{
		}

		public CostCodeAttribute(Type account, Type task) : this(account, task, null)
		{
		}

		public CostCodeAttribute(Type account, Type task, string budgetType) : this(account, task, budgetType, null) { }

		public CostCodeAttribute(Type account, Type task, string budgetType, Type accountGroup): this(account, task, budgetType, accountGroup, false) { }

		public CostCodeAttribute(Type account, Type task, string budgetType, Type accountGroup, bool disableProjectSpecific, bool useNewDefaulting = false)
		{
			this.task = task;
			CostCodeDimensionSelectorAttribute select = new CostCodeDimensionSelectorAttribute(account, task, budgetType, accountGroup, disableProjectSpecific);

			_Attributes.Add(select);
			_SelAttrIndex = _Attributes.Count - 1;
			UseNewDefaulting = useNewDefaulting;
		}

		public static bool UseCostCode()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.costCodes>();
		}

		public static int GetDefaultCostCode()
		{
			return DefaultCostCode.GetValueOrDefault();
		}

		public static int? DefaultCostCode
		{
			get
			{
				ICostCodeManager ccm = ServiceLocator.Current.GetInstance<ICostCodeManager>();
				return ccm.DefaultCostCodeID;
			}
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			if (ProjectField != null)
			{
				sender.Graph.FieldUpdated.AddHandler(sender.GetItemType(), ProjectField.Name, OnProjectUpdated);
			}
			sender.Graph.FieldDefaulting.AddHandler(sender.GetItemType(), _FieldName, FieldDefaulting);
		}

		protected virtual void OnProjectUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			var row = e.Row;
			if (row != null)
			{
				if (IsCostCodeClearingRequired(sender, row))
				{
					sender.SetValueExt(row, _FieldName, null);
				}
			}
		}

		protected virtual bool IsCostCodeClearingRequired(PXCache sender, object row)
		{
			if (ProjectField != null)
			{
				object projectID = sender.GetValue(row, ProjectField.Name);
				if (projectID == null || ProjectDefaultAttribute.IsNonProject((int?)projectID))
				{
					return true;
				}
			}
			return false;
		}

		public void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			if (e.Cancel) return;
			var row = e.Row;
			if (UseNewDefaulting && row != null && !sender.Graph.IsCopyPasteContext)
			{
				var status = sender.GetStateExt(row, _FieldName) as PXFieldState;
				if (UseCostCode() && !status.IsReadOnly && !IsCostCodeClearingRequired(sender, row))
				{
					// Retrieve Default Cost Code from Project Task
					var taskID = task?.Name != null ? (int?)sender.GetValue(row, task.Name) : null;
					if (taskID != null)
					{
						PMTask pmTask = PMTask.PK.Find(sender.Graph, (int?)sender.GetValue(row, ProjectField.Name), taskID);
						if (pmTask.DefaultCostCodeID != null)
						{
							e.NewValue = pmTask.DefaultCostCodeID;
							e.Cancel = true;
							return;
						}
					}

					// Retrieve Default Cost Code from Inventory Item
					var inventoryID = InventoryField?.Name != null ? (int?)sender.GetValue(row, InventoryField.Name) : null;
					if (inventoryID != null)
					{
						InventoryItem item = InventoryItem.PK.Find(sender.Graph, inventoryID);
						if (item.DefaultCostCodeID != null)
						{
							e.NewValue = item.DefaultCostCodeID;
							e.Cancel = true;
							return;
						}
					}

					// Retrieve Default Cost Code from Vendor
					var vendorID = VendorField?.Name != null ? (int?)sender.GetValue(row, VendorField.Name) : null;
					if (vendorID != null)
					{
						Vendor vendor = Vendor.PK.Find(sender.Graph, vendorID);
						var vendorDefaultCostCode = PXCache<Vendor>.GetExtension<VendorExt>(vendor)?.VendorDefaultCostCodeId;
						if (vendorDefaultCostCode != null)
						{
							e.NewValue = vendorDefaultCostCode;
							e.Cancel = true;
							return;
						}
					}
				}
			}
			// No default found, leave as is
			e.NewValue = e.NewValue ?? sender.GetValue(row, _FieldName);
		}

		public void RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			if (task == null)
				return;

			if (AllowNullValue)
				return;

			if (!UseCostCode())
				return;

			int? taskID = (int?)sender.GetValue(e.Row, task.Name);
			if (taskID == null)
				return;

			if(AllowNullValueIfReleased)
			{
				if (ReleasedField != null)
				{
					bool? released = (bool?)sender.GetValue(e.Row, ReleasedField.Name);
					if (released == true)
					{
						return;
					}
				}
			}

			int? costCodeID = (int?)sender.GetValue(e.Row, FieldOrdinal);

			if (costCodeID == null)
			{
				if (sender.RaiseExceptionHandling(FieldName, e.Row, null, new PXSetPropertyException(ErrorMessages.FieldIsEmpty, $"[{FieldName}]")))
				{
					throw new PXRowPersistingException(FieldName, null, ErrorMessages.FieldIsEmpty, FieldName);
				}
			}
		}

		public void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (task != null && !SkipVerification && e.NewValue != null && UseCostCode())
			{
				int costCodeID = (int) e.NewValue;
				if (SkipVerificationForDefault == true && costCodeID == GetDefaultCostCode())
					return;

				var costCode = PMCostCode.PK.Find(sender.Graph, costCodeID);
				if (costCode?.IsActive == false)
				{
					var warning = GetCostCodeInactiveWarning(costCodeID, sender, e.Row);
					sender.RaiseExceptionHandling(FieldName, e.Row, e.NewValue,
						new PXSetPropertyException(warning, PXErrorLevel.Warning));
				}
			}
		}

		protected virtual string GetCostCodeInactiveWarning(int? costCodeID, PXCache cache, object row)
		{
			var costCode = PMCostCode.PK.Find(cache.Graph, costCodeID);
			var costCodeCD = CostCodeSelectorAttribute.FormatValueByMask(cache, row, FieldName, costCode?.CostCodeCD);
			return string.Format(PXLocalizer.Localize(Messages.CostCodeInactiveWithFormat), costCodeCD);
		}

		public void RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			if (SkipVerification)
				return;

			if (e.Row == null)
				return;

			if (!UseCostCode())
				return;

			int? costCode = (int?) sender.GetValue(e.Row, _FieldName);
			if (costCode == null)
				return;

			if (ReleasedField != null)
			{
				bool? released = (bool?)sender.GetValue(e.Row, ReleasedField.Name);
				if (released == true)
				{
					return;
				}
			}

			if (SkipVerificationForDefault == true && costCode == GetDefaultCostCode())
				return;

			var costCodeEntity = PMCostCode.PK.Find(sender.Graph, costCode);
			if (costCodeEntity.IsActive == false)
			{
				var warning = GetCostCodeInactiveWarning(costCode.Value, sender, e.Row);
				sender.RaiseExceptionHandling(FieldName, e.Row, costCode.Value,
					new PXSetPropertyException(warning, PXErrorLevel.Warning));
			}
		}
	}

	[PXRestrictor(typeof(Where<PMCostCode.isActive, Equal<True>>), Messages.CostCodeInactiveWithFormat, typeof(PMCostCode.costCodeCD))]
	public class CostCodeDimensionSelectorAttribute : PXDimensionSelectorAttribute
	{
		protected readonly bool _disableProjectSpecific;
		protected readonly Type _taskID;
		protected readonly Type _accountID;
		protected readonly Type _accountGroupID;
		protected PXGraph _graph;
		protected Type _cacheType;

		public CostCodeDimensionSelectorAttribute(Type searchType) :
			base(CostCodeAttribute.COSTCODE, typeof(Search<PMCostCode.costCodeID>), typeof(PMCostCode.costCodeCD))
		{
			DescriptionField = typeof(PMCostCode.description);

			_disableProjectSpecific = true;
			var costCodeSelector = new PXSelectorAttribute(searchType);
			costCodeSelector.SubstituteKey = typeof(PMCostCode.costCodeCD);
			costCodeSelector.DescriptionField = typeof(PMCostCode.description);
			_Attributes[_Attributes.Count - 1] = costCodeSelector;
		}

		public CostCodeDimensionSelectorAttribute(Type account, Type task, string budgetType, Type accountGroup, bool disableProjectSpecific) :
			base(CostCodeAttribute.COSTCODE, typeof(Search<PMCostCode.costCodeID>), typeof(PMCostCode.costCodeCD))
		{
			_disableProjectSpecific = disableProjectSpecific;
			_taskID = task;
			_accountID = account;
			_accountGroupID = accountGroup;

			DescriptionField = typeof(PMCostCode.description);

			if (disableProjectSpecific)
			{
				var searchType = typeof(PMCostCode.costCodeID);
				var costCodeSelector = new PXSelectorAttribute(searchType);
				costCodeSelector.SubstituteKey = typeof(PMCostCode.costCodeCD);
				costCodeSelector.DescriptionField = typeof(PMCostCode.description);
				_Attributes[_Attributes.Count - 1] = costCodeSelector;
			}
			else
			{
				_Attributes[_Attributes.Count - 1] = new CostCodeSelectorAttribute()
				{
					TaskID = task,
					AccountID = account,
					BudgetType = budgetType,
					AccountGroup = accountGroup,
					DisableProjectSpecific = disableProjectSpecific
				};
			}
		}

		public override void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			foreach (var attr in _Attributes.OfType<PXRestrictorAttribute>())
			{
				attr.FieldVerifying(sender, e);
			}

			base.FieldVerifying(sender, e);
		}

		public override void CacheAttached(PXCache sender)
		{
			_cacheType = sender.GetItemType();
			_graph = sender.Graph;
			
			base.CacheAttached(sender);
		}
	}

	public class CostCodeSelectorAttribute : PXCustomSelectorAttribute
	{
		public string BudgetType { get; set; }
		public Type TaskID { get; set; }
		public Type AccountID { get; set; }
		public Type AccountGroup { get; set; }
		public bool DisableProjectSpecific { get; set; }

		public CostCodeSelectorAttribute() : base(typeof(PMCostCode.costCodeID))
		{
			SubstituteKey = typeof(PMCostCode.costCodeCD);
			DescriptionField = typeof(PMCostCode.description);
			Filterable = true;
			FilterEntity = typeof(PMCostCode);
		}

		protected virtual IEnumerable GetRecords()
		{
			var query = new PXSelect<PMCostCode>(_Graph);
			
			PXResultset<PMCostCode> resultset = query.Select();
			Dictionary<int, PMCostCode> list = new Dictionary<int, PMCostCode>(resultset.Count);
			foreach (PMCostCode record in resultset)
			{
				record.IsProjectOverride = false;
				if (!list.ContainsKey(record.CostCodeID.Value) && record.IsActive == true)
				{
					list.Add(record.CostCodeID.Value, record);
				}
			}

			if (!DisableProjectSpecific)
			{
				foreach (PMBudgetedCostCode budget in GetProjectSpecificRecords().Values)
				{
					if (list.TryGetValue(budget.CostCodeID.Value, out var found))
					{
						var record = new PMCostCode
						{
							CostCodeID = found.CostCodeID,
							CostCodeCD = found.CostCodeCD,
							NoteID = found.NoteID,
							IsDefault = false,
							Description = budget.Description,
							IsProjectOverride = true
						};

						list[budget.CostCodeID.Value] = record;
					}
				}
			}

			return list.Values;
		}

		public override void SubstituteKeyFieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			PMCostCode costCode = null;
			if (e.NewValue != null)
			{
				if (e.NewValue.GetType() == typeof(string))
				{
					costCode = PMCostCode.UK.Find(sender.Graph, (string) e.NewValue);
					if (costCode != null)
					{
						e.NewValue = costCode.CostCodeID;
						e.Cancel = true;
					}
				}
				else if (e.NewValue.GetType() == typeof(int))
				{
					costCode = PMCostCode.PK.Find(sender.Graph, (int?)e.NewValue);
				}
				if (costCode == null)
				{
					var fieldName = PXUIFieldAttribute.GetDisplayName(sender, _FieldName);
					string fieldValue = FormatValueByMask(sender, e.Row, _FieldName, (string) e.NewValue);
					throw new PXSetPropertyException(PXMessages.LocalizeFormat(ErrorMessages.ValueDoesntExist,
						fieldName, fieldValue));
				}
			}
		}

		public override void SubstituteKeyFieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			object value = e.ReturnValue;
			e.ReturnValue = null;
			base.FieldSelecting(sender, e);

			PMCostCode costCode = PMCostCode.PK.Find(sender.Graph, (int?)value);
			if (costCode != null)
			{
				e.ReturnValue = costCode.CostCodeCD;
			}
			else
			{
				if (e.Row != null)
					e.ReturnValue = null;
			}
		}

		protected virtual int? GetIDByType(Type fieldType)
		{
			if (fieldType == null)
				return null;

			var cache = _Graph.Caches[_CacheType];
			object current = PXView.Currents?.Length > 0
				? PXView.Currents[0]
				: cache.Current;

			return (int?)cache.GetValue(current, fieldType.Name);
		}

		protected virtual int? GetTaskID() => GetIDByType(TaskID);

		protected virtual int? GetAccountGroupID() => GetIDByType(AccountGroup);

		protected virtual int? GetAccountID() => GetIDByType(AccountID);

		public static PXResultset<PMBudgetedCostCode> GetProjectSpecificRecords(PXGraph graph,
			int? taskID, int? accountGroupID, string budgetType, int? costCodeID)
			=> GetProjectSpecificRecords(graph, taskID, null, accountGroupID, budgetType, costCodeID);

		public static PXResultset<PMBudgetedCostCode> GetProjectSpecificRecords(PXGraph graph,
			int? taskID, int? accountID, int? accountGroupID, string budgetType)
			=> GetProjectSpecificRecords(graph, taskID, accountID, accountGroupID, budgetType, null);

		public static PXResultset<PMBudgetedCostCode> GetProjectSpecificRecords(PXGraph graph,
			int? taskID, int? accountID, int? accountGroupID, string budgetType, int? costCodeID)
		{
			if (taskID == null)
				return new PXResultset<PMBudgetedCostCode>();

			if (accountID != null)
				return new PXSelectJoin<PMBudgetedCostCode,
					InnerJoin<PMAccountGroup,
						On<PMAccountGroup.groupID, Equal<PMBudgetedCostCode.accountGroupID>>,
					InnerJoin<Account,
						On<Account.accountGroupID, Equal<PMAccountGroup.groupID>>>>,
					Where<
						PMBudgetedCostCode.projectTaskID, Equal<Required<PMBudgetedCostCode.projectTaskID>>,
						And<Account.accountID, Equal<Required<Account.accountID>>,
						And<Where<
							Required<PMBudgetedCostCode.costCodeID>, IsNull,
							Or<PMBudgetedCostCode.costCodeID, Equal<Required<PMBudgetedCostCode.costCodeID>>>>>>>>
					(graph).Select(taskID, accountID, costCodeID, costCodeID);

			if (accountGroupID != null)
				return new PXSelect<PMBudgetedCostCode,
					Where<
						PMBudgetedCostCode.projectTaskID, Equal<Required<PMBudgetedCostCode.projectTaskID>>,
						And<PMBudgetedCostCode.accountGroupID, Equal<Required<PMBudgetedCostCode.accountGroupID>>,
						And<Where<
							Required<PMBudgetedCostCode.costCodeID>, IsNull,
							Or<PMBudgetedCostCode.costCodeID, Equal<Required<PMBudgetedCostCode.costCodeID>>>>>>>>
					(graph).Select(taskID, accountGroupID, costCodeID, costCodeID);

			if (!string.IsNullOrEmpty(budgetType))
				return new PXSelect<PMBudgetedCostCode,
					Where<
						PMBudgetedCostCode.projectTaskID, Equal<Required<PMBudgetedCostCode.projectTaskID>>,
						And<PMBudgetedCostCode.type, Equal<Required<PMBudgetedCostCode.type>>,
						And<Where<
							Required<PMBudgetedCostCode.costCodeID>, IsNull,
							Or<PMBudgetedCostCode.costCodeID, Equal<Required<PMBudgetedCostCode.costCodeID>>>>>>>>
					(graph).Select(taskID, budgetType, costCodeID, costCodeID);

			return new PXSelect<PMBudgetedCostCode,
				Where<
					PMBudgetedCostCode.projectTaskID, Equal<Required<PMBudgetedCostCode.projectTaskID>>,
					And<Where<
						Required<PMBudgetedCostCode.costCodeID>, IsNull,
						Or<PMBudgetedCostCode.costCodeID, Equal<Required<PMBudgetedCostCode.costCodeID>>>>>>>
					(graph).Select(taskID, costCodeID, costCodeID);
		}

		protected virtual Dictionary<int?, PMBudgetedCostCode> GetProjectSpecificRecords()
		{
			var resultset = GetProjectSpecificRecords(_Graph, GetTaskID(), GetAccountID(),
				GetAccountGroupID(), BudgetType);

			var records = new Dictionary<int?, PMBudgetedCostCode>(resultset.Count);

			foreach (PMBudgetedCostCode record in resultset)
			{
				if (!records.ContainsKey(record.CostCodeID.Value))
					records.Add(record.CostCodeID.Value, record);
			}

			return records;
		}

		public bool IsProjectSpecific(int costCode)
			=> GetTaskID() == null
			|| (GetAccountGroupID() == null && GetAccountID() == null)
			|| GetProjectSpecificRecords().ContainsKey(costCode);

		public static string FormatValueByMask(PXCache cache, object row, string fieldName, string value)
		{
			var state = cache.GetStateExt(row, fieldName) as PXSegmentedState;
			return state != null
				? Mask.Format(state.InputMask, value)
				: value;
		}

		public static string FormatValueByMask<TField>(PXCache cache, object row, string value)
			where TField : IBqlField
			=> FormatValueByMask(cache, row, typeof(TField).Name, value);
	}
}
