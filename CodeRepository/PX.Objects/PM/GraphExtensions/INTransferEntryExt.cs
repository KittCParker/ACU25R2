using System;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;

namespace PX.Objects.PM
{
	public class INTransferEntryExt : ProjectCostCenterSupport<INTransferEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "From Inventory Source")]
		protected virtual void _(Events.CacheAttached<INTran.inventorySource> e) { }

		protected virtual void _(Events.RowSelected<INRegister> e)
		{
			if (e.Row != null)
			{
				PXUIFieldAttribute.SetVisible<INTran.toProjectID>(Base.transactions.Cache, null, e.Row.TransferType == INTransferType.OneStep);
				PXUIFieldAttribute.SetVisible<INTran.toTaskID>(Base.transactions.Cache, null, e.Row.TransferType == INTransferType.OneStep);
				PXUIFieldAttribute.SetVisible<INTran.toCostLayerType>(Base.transactions.Cache, null, false);
			}
		}

		protected virtual void _(Events.RowSelected<INTran> e)
		{
			if (e.Row == null)
				return;

			e.Cache.Adjust<CostLayerType.ListAttribute>(e.Row)
				.For<INTran.toCostLayerType>(
					a => a.AllowProjects = e.Row.CostLayerType.IsIn(CostLayerType.Normal, CostLayerType.Project));

			e.Cache.GetAttributes<INTran.toCostLayerType>(e.Row).OfType<CostLayerType.ListAttribute>()
				.FirstOrDefault()?.SetValues(e.Cache, e.Row);
		}

		/// Overrides <seealso cref="INRegisterEntryBase.IsProjectTaskEnabled(INTran)"/>
		[PXOverride]
		public (bool? Project, bool? Task) IsProjectTaskEnabled(INTran row,
			Func<INTran, (bool? Project, bool? Task)> base_IsProjectTaskEnabled)
		{
			var result = base_IsProjectTaskEnabled(row);

			LinkedInfo info = GetLinkedInfo(row.LocationID);
			return ((result.Project ?? true) && !info.IsLinked, (result.Task ?? true) && !info.IsTaskRestricted);
		}

		/// Overrides <seealso cref="INRegisterEntryBase.IsToProjectTaskEnabled(INTran)"/>
		[PXOverride]
		public (bool? ToProject, bool? ToTask) IsToProjectTaskEnabled(INTran row,
			Func<INTran, (bool? ToProject, bool? ToTask)> base_IsToProjectTaskEnabled)
		{
			var result = base_IsToProjectTaskEnabled(row);

			LinkedInfo toInfo = GetLinkedInfo(row.ToLocationID);
			return ((result.ToProject ?? true) && !toInfo.IsLinked, (result.ToTask ?? true) && !toInfo.IsTaskRestricted);
		}

		protected override void _(Events.FieldDefaulting<INTran, INTran.projectID> e)
		{
			base._(e);
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (row.LocationID != null)
			{
				INLocation location = INLocation.PK.Find(Base, row.LocationID);
				if (location.ProjectID != null)
				{
					e.NewValue = location.ProjectID;
				}
			}
		}

		protected override void _(Events.FieldVerifying<INTran, INTran.projectID> e)
		{
			if (e.NewValue != null && e.NewValue is int? && e.ExternalCall == true)
			{
				base._(e);
				PMProject project = PMProject.PK.Find(Base, (int?)e.NewValue);
				if (project != null && project.NonProject != true && project.AccountingMode == ProjectAccountingModes.Linked)
				{
					if (e.Row.LocationID != null)
					{
						INLocation location = INLocation.PK.Find(Base, e.Row.LocationID);
						if (location != null)
						{
							if (location.ProjectID != project.ContractID &&
								(location.ProjectID != null || PXAccess.FeatureInstalled<FeaturesSet.materialManagement>()))
							{
								var ex = new PXSetPropertyException(Messages.LinkedProjectNotValid, PXErrorLevel.Error, project.ContractCD, location.LocationCD);
								ex.ErrorValue = project.ContractCD;

								throw ex;
							}
						}
					}
				}
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTran, INTran.taskID> e)
		{
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (row.LocationID != null)
			{
				INLocation location = INLocation.PK.Find(Base, row.LocationID);
				if (location.TaskID != null)
				{
					e.NewValue = location.TaskID;
				}
				else if (location.ProjectID != null)
				{
					PMTask firstTask = PXSelect<PMTask, 
						Where<PMTask.projectID, Equal<Required<PMTask.projectID>>,
						And<PMTask.isActive, Equal<True>>>>.SelectWindowed(Base, 0, 1, location.ProjectID);
					if (firstTask != null)
					{
						e.NewValue = firstTask.TaskID;
					}
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<INTran, INTran.locationID> e)
		{
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (Base.CurrentDocument.Current != null)
			{
				if (IsProjectLocation((int?)e.NewValue))
					e.Cache.SetValue<INTran.inventorySource>(e.Row, InventorySourceType.ProjectStock);
				e.Cache.SetDefaultExt<INTran.projectID>(e.Row); //will set pending value for TaskID to null if project is changed. This is the desired behavior for all other screens.
				if (e.Cache.GetValuePending<INTran.taskID>(e.Row) == null) //To redefault the TaskID in currecnt screen - set the Pending value from NULL to NOTSET
					e.Cache.SetValuePending<INTran.taskID>(e.Row, PXCache.NotSetValue);
				e.Cache.SetDefaultExt<INTran.taskID>(e.Row);
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTran, INTran.toProjectID> e)
		{
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (IsTransferSalesOrderBasedProjectTrackingTran(row))
			{
				e.NewValue = row.ProjectID;
				e.Cancel = true;
				return;
			}

			if (row.ToLocationID != null && e.Row.ToInventorySource != InventorySourceType.FreeStock)
			{
				INLocation location = INLocation.PK.Find(Base, row.ToLocationID);
				if (location.ProjectID != null)
				{
					e.NewValue = location.ProjectID;
				}
			}
		}

		protected override void _(Events.FieldVerifying<INTran, INTran.toProjectID> e)
		{
			if (e.NewValue != null && e.NewValue is int?)
			{
				base._(e);
				PMProject project = PMProject.PK.Find(Base, (int?)e.NewValue);
				if (project != null && project.NonProject != true && project.AccountingMode == ProjectAccountingModes.Linked)
				{
					if (e.Row.ToLocationID != null)
					{
						INLocation location = INLocation.PK.Find(Base, e.Row.ToLocationID);
						if (location != null)
						{
							if (location.ProjectID != project.ContractID &&
								(location.ProjectID != null || PXAccess.FeatureInstalled<FeaturesSet.materialManagement>()))
							{
								var ex = new PXSetPropertyException(Messages.LinkedProjectNotValid, PXErrorLevel.Error, project.ContractCD, location.LocationCD);
								ex.ErrorValue = project.ContractCD;

								throw ex;
							}
						}
					}
				}
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTran, INTran.toTaskID> e)
		{
			INTran row = e.Row as INTran;
			if (row == null) return;

			if (IsTransferSalesOrderBasedProjectTrackingTran(row))
			{
				e.NewValue = row.TaskID;
				e.Cancel = true;
				return;
			}

			if (row.ToLocationID != null)
			{
				INLocation location = INLocation.PK.Find(Base, row.ToLocationID);
				if (location.TaskID != null)
				{
					e.NewValue = location.TaskID;
				}
				else if (location.ProjectID != null)
				{
					PMTask firstTask = PXSelect<PMTask,
						Where<PMTask.projectID, Equal<Required<PMTask.projectID>>,
						And<PMTask.isActive, Equal<True>>>>.SelectWindowed(Base, 0, 1, location.ProjectID);
					if (firstTask != null)
					{
						e.NewValue = firstTask.TaskID;
					}
				}
			}
		}


		public override string GetDestinationInventorySource(INTran tran)
		{
			if (IsTransferSalesOrderBasedProjectTrackingTran(tran))
			{
				return ProjectDefaultAttribute.IsNonProject(tran.ProjectID)
					? InventorySourceType.FreeStock
					: InventorySourceType.ProjectStock;
			}
			return base.GetDestinationInventorySource(tran);
		}

		protected virtual void _(Events.FieldDefaulting<INTran, INTran.toCostCodeID> e)
		{
			if (IsTransferSalesOrderBasedProjectTrackingTran(e.Row))
			{
				e.NewValue = e.Row.CostCodeID;
				e.Cancel = true;
			}
		}

		protected virtual void _(Events.FieldUpdated<INTran, INTran.toLocationID> e)
		{
			var row = e.Row;
			if (row == null) return;

			if (Base.CurrentDocument.Current != null && !Base.IsImportFromExcel)
			{
				if (IsProjectLocation((int?)e.NewValue))
					e.Cache.SetValue<INTran.toInventorySource>(e.Row, InventorySourceType.ProjectStock);
				e.Cache.SetDefaultExt<INTran.toProjectID>(e.Row); //will set pending value for TaskID to null if project is changed. This is the desired behavior for all other screens.
				if (e.Cache.GetValuePending<INTran.toTaskID>(e.Row) == null) //To redefault the TaskID in currecnt screen - set the Pending value from NULL to NOTSET
					e.Cache.SetValuePending<INTran.toTaskID>(e.Row, PXCache.NotSetValue);
				e.Cache.SetDefaultExt<INTran.toTaskID>(e.Row);
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTranSplit, INTranSplit.projectID> e)
		{
			INTran parent = PXParentAttribute.SelectParent(e.Cache, e.Row, typeof(INTran)) as INTran;
			if (parent != null)
			{
				e.NewValue = parent.ProjectID;
			}
		}

		protected virtual void _(Events.FieldDefaulting<INTranSplit, INTranSplit.taskID> e)
		{
			INTran parent = PXParentAttribute.SelectParent(e.Cache, e.Row, typeof(INTran)) as INTran;
			if (parent != null)
			{
				e.NewValue = parent.TaskID;
			}
		}

		private LinkedInfo GetLinkedInfo(int? locationID)
		{
			LinkedInfo result = new LinkedInfo();
			if (locationID != null)
			{
				INLocation location = INLocation.PK.Find(Base, locationID);
				if (location != null && location.ProjectID != null)
				{
					PMProject project = PMProject.PK.Find(Base, location.ProjectID);
					if (project != null)
					{
						result.IsLinked = project.AccountingMode == ProjectAccountingModes.Linked;
						result.IsTaskRestricted = location.TaskID != null;
					}
				}
			}

			return result;
		}

		protected virtual bool IsTransferSalesOrderBasedProjectTrackingTran(INTran tran)
			=> tran?.InventoryID != null
			&& tran.SOOrderType == SOOrderTypeConstants.TransferOrder
			&& tran.SOOrderNbr != null
			&& GetAccountingMode(tran.ProjectID) != ProjectAccountingModes.Linked;

		private struct LinkedInfo
		{
			public bool IsLinked;
			public bool IsTaskRestricted;
		}
	}
}
