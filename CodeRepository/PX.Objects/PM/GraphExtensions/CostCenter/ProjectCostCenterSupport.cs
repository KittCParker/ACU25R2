using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.PM
{
	public class ProjectCostCenterSupport<T> : ProjectCostCenterBase<T>, IINTranCostCenterSupport
		where T : INRegisterEntryBase
	{
		public bool IsSupported(string inventorySource)
			=> inventorySource == InventorySourceType.ProjectStock
			|| inventorySource == InventorySourceType.FreeStock;

		public bool IsSupported(INTran tran) => tran.IsSpecialOrder != true;

		public virtual int SortOrder => 200;

		public bool IsShipmentPosting { get; set; }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<
			INTran.inventorySource.FromCurrent.IsNotEqual<InventorySourceType.freeStock>
			.Or<PMProject.nonProject.IsEqual<True>>>),
			Messages.FreeStockCannotBeUsedForProject,
			SuppressVerify = true)]
		[PXRestrictor(typeof(Where<
			INTran.inventorySource.FromCurrent.IsNotEqual<InventorySourceType.projectStock>
			.Or<PMProject.nonProject.IsNotEqual<True>>>),
			Messages.ProjectStockCannotBeUsed)]
		protected virtual void _(Events.CacheAttached<INTran.projectID> e)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<
				INTran.toInventorySource.FromCurrent.IsNotEqual<InventorySourceType.freeStock>
				.Or<PMProject.nonProject.IsEqual<True>>>),
			Messages.FreeStockCannotBeUsedForProject,
			SuppressVerify = true)]
		[PXRestrictor(typeof(Where<
				INTran.toInventorySource.FromCurrent.IsNotEqual<InventorySourceType.projectStock>
				.Or<PMProject.nonProject.IsNotEqual<True>>>),
			Messages.ProjectStockCannotBeUsed)]
		protected virtual void _(Events.CacheAttached<INTran.toProjectID> e)
		{
		}

		protected virtual void _(Events.FieldDefaulting<INTran, INTran.projectID> e)
		{
			if (e.Row?.InventorySource == InventorySourceType.ProjectStock && !IsProjectLocation(e.Row?.LocationID))
			{
				e.NewValue = null;
				e.Cancel = true;
			}
		}

		protected virtual void _(Events.FieldVerifying<INTran, INTran.projectID> e)
		{
			if (e.Row == null || e.NewValue == null || !e.ExternalCall) return;
			ValidateFreeStockForProject((int?)e.NewValue, e.Row.InventorySource, e.Row);
		}

		protected virtual void _(Events.FieldVerifying<INTran, INTran.toProjectID> e)
		{
			if (e.Row == null || e.NewValue == null || !e.ExternalCall) return;
			ValidateFreeStockForProject((int?)e.NewValue, e.Row.ToInventorySource, e.Row);
		}

		protected virtual void ValidateFreeStockForProject(int? projectID, string inventorySource, INTran row)
		{
			var project = PMProject.PK.Find(Base, projectID);
			if (project == null) return;

			var isNonProject = project.NonProject == true;
			if (isNonProject || inventorySource != InventorySourceType.FreeStock) return;

			throw new PXSetPropertyException(row, Messages.FreeStockCannotBeUsedForProject, PXErrorLevel.Error)
			{
				ErrorValue = project.ContractCD
			};
		}

		protected virtual void _(Events.FieldVerifying<INTranSplit, INTranSplit.locationID> e)
		{
			if (e.Row != null)
			{
				INTran tran = (INTran)PXParentAttribute.SelectParent(Base.INTranSplitDataMember.Cache, e.Row, typeof(INTran));
				if (tran != null &&
					e.NewValue != null &&
					tran.LocationID != (int?)e.NewValue &&
					GetAccountingMode(tran.ProjectID) == ProjectAccountingModes.ProjectSpecific &&
					!IsShipmentPosting)
				{
					PMProject project = PMProject.PK.Find(Base, tran.ProjectID);
					INLocation location = INLocation.PK.Find(Base, (int?)e.NewValue);

					PXSetPropertyException ex = new PXSetPropertyException(Messages.MixedLocationsAreNotAllowed, project.ContractCD.Trim(), e.Row.LineNbr?.ToString());
					if (location != null)
						// Acuminator disable once PX1047 RowChangesInEventHandlersForbiddenForArgs [False positive - The instance passed e.Row is not modified]
						ex.ErrorValue = location.LocationCD;

					throw ex;
				}
			}
		}
		
		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(INTran.isSpecialOrder);
			yield return typeof(INTran.siteID);
			yield return typeof(INTran.locationID);
			yield return typeof(INTran.projectID);
			yield return typeof(INTran.taskID);
		}

		public virtual bool IsSpecificCostCenter(INTran tran)
			=> tran.IsSpecialOrder != true
			&& tran.InventorySource != InventorySourceType.FreeStock
			&& IsSpecificCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID);

		public virtual IEnumerable<Type> GetDestinationFieldsDependOn()
		{
			yield return typeof(INTran.isSpecialOrder);
			yield return typeof(INTran.toSiteID);
			yield return typeof(INTran.toLocationID);
			yield return typeof(INTran.toProjectID);
			yield return typeof(INTran.toTaskID);
		}

		public virtual bool IsDestinationSpecificCostCenter(INTran tran)
			=> tran.ToInventorySource != InventorySourceType.FreeStock
			&& IsSpecificCostCenter(tran.ToSiteID, tran.ToProjectID, tran.ToTaskID);

		public virtual int GetCostCenterID(INTran tran)
		{
			return (int)FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID).CostCenterID;
		}

		public virtual INCostCenter GetCostCenter(INTran tran)
		{
			return FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID);
		}

		public virtual INCostCenter GetDestinationCostCenter(INTran tran)
		{
			return FindOrCreateCostCenter(tran.ToSiteID, tran.ToProjectID, tran.ToTaskID);
		}

		public virtual void OnInventorySourceChanged(INTran tran, string newInventorySource, bool isExternalCall)
		{
			Base.Caches<INTran>().SetValueExt<INTran.taskID>(tran, null);
			Base.Caches<INTran>().SetValueExt<INTran.costCodeID>(tran, null);
			
			if (!isExternalCall) return;

			object projectID = tran.ProjectID;
			try
			{
				Base.Caches<INTran>().RaiseFieldVerifying<INTran.projectID>(tran, ref projectID);
			}
			catch (PXSetPropertyException)
			{
				Base.Caches<INTran>().SetValueExt<INTran.projectID>(tran, null);
			}
		}

		public virtual void OnDestinationInventorySourceChanged(INTran tran, string newInventorySource, bool isExternalCall)
		{
			Base.Caches<INTran>().SetValueExt<INTran.toTaskID>(tran, null);
			Base.Caches<INTran>().SetValueExt<INTran.toCostCodeID>(tran, null);
			
			if (!isExternalCall) return;

			object projectID = tran.ToProjectID;
			try
			{
				Base.Caches<INTran>().RaiseFieldVerifying<INTran.toProjectID>(tran, ref projectID);
				ValidateFreeStockForProject((int?)projectID, tran.ToInventorySource, tran);
			}
			catch (PXSetPropertyException)
			{
				Base.Caches<INTran>().SetValueExt<INTran.toProjectID>(tran, null);
			}
		}

		public virtual void ValidateForPersisting(INTran tran)
		{
			ValidateProjectLayerFields(tran);

			var project = PMProject.PK.Find(Base, tran.ProjectID);
			if (project == null) return;

			var isNonProject = project.NonProject == true;
			if (tran.InventorySource == InventorySourceType.FreeStock && !isNonProject && project.AccountingMode != ProjectAccountingModes.Linked)
			{
				Base.Caches<INTran>().RaiseExceptionHandling<INTran.projectID>(tran, project?.ContractCD,
					new PXSetPropertyException(tran, Messages.FreeStockCannotBeUsedForProject, PXErrorLevel.Error));
				throw new PXRowPersistingException(nameof(INTran.projectID), tran.ProjectID, Messages.FreeStockCannotBeUsedForProject);
			}

			if (tran.InventorySource == InventorySourceType.ProjectStock && isNonProject)
			{
				Base.Caches<INTran>().RaiseExceptionHandling<INTran.projectID>(tran, project.ContractCD,
					new PXSetPropertyException(tran, Messages.ProjectStockCannotBeUsed, PXErrorLevel.Error));
				throw new PXRowPersistingException(nameof(INTran.projectID), tran.ProjectID, Messages.ProjectStockCannotBeUsed);
			}
		}

		public virtual void ValidateProjectLayerFields(INTran tran)
		{
			if (tran.CostLayerType == CostLayerType.Project &&
				(tran.TaskID == null ||
				tran.SiteID == null))
			{
				var project = PMProject.PK.Find(Base, tran.ProjectID);
				Base.Caches<INTran>().RaiseExceptionHandling<INTran.projectID>(tran, project?.ContractCD,
					new PXSetPropertyException(Messages.WarehouseLocationProjectTaskShouldBeFilled, PXErrorLevel.Error));

				throw new PXRowPersistingException(nameof(INTran.projectID),
					tran.ProjectID, Messages.WarehouseLocationProjectTaskShouldBeFilled);
			}
		}

		public virtual void ValidateDestinationForPersisting(INTran tran)
		{
			ValidateDestinationProjectLayerFields(tran);

			var project = PMProject.PK.Find(Base, tran.ToProjectID);
			if (project == null) return;

			var isNonProject = project.NonProject == true;
			if (tran.ToInventorySource == InventorySourceType.FreeStock && !isNonProject && project.AccountingMode != ProjectAccountingModes.Linked)
			{
				Base.Caches<INTran>().RaiseExceptionHandling<INTran.toProjectID>(tran, project.ContractCD,
					new PXSetPropertyException(tran, Messages.FreeStockCannotBeUsedForProject, PXErrorLevel.Error));
				throw new PXRowPersistingException(nameof(INTran.toProjectID), tran.ToProjectID, Messages.FreeStockCannotBeUsedForProject);
			}

			if (tran.ToInventorySource == InventorySourceType.ProjectStock && isNonProject)
			{
				Base.Caches<INTran>().RaiseExceptionHandling<INTran.toProjectID>(tran, project.ContractCD,
					new PXSetPropertyException(tran, Messages.ProjectStockCannotBeUsed, PXErrorLevel.Error));
				throw new PXRowPersistingException(nameof(INTran.toProjectID), tran.ToProjectID, Messages.ProjectStockCannotBeUsed);
			}
		}

		public virtual void ValidateDestinationProjectLayerFields(INTran tran)
		{
			if (tran.ToCostLayerType == CostLayerType.Project &&
				(tran.ToTaskID == null ||
				tran.ToSiteID == null))
			{
				var project = PMProject.PK.Find(Base, tran.ToProjectID);
				Base.Caches<INTran>().RaiseExceptionHandling<INTran.toProjectID>(tran, project?.ContractCD,
					new PXSetPropertyException(Messages.DestWarehouseLocationProjectTaskShouldBeFilled, PXErrorLevel.Error));

				throw new PXRowPersistingException(nameof(INTran.toProjectID),
					tran.ToProjectID, Messages.DestWarehouseLocationProjectTaskShouldBeFilled);
			}
		}
	}
}
