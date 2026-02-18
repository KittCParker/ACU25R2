using System;
using PX.Data;
using PX.Objects.IN;


namespace PX.Objects.PM
{
	public class ProjectCostCenterBase<T> : PXGraphExtension<T>
		where T : PXGraph
	{
		public string GetCostLayerType(INTran tran)
		{
			return GetCostLayerType(tran.ProjectID);
		}

		public string GetInventorySource(INTran tran)
			=> GetInventorySource(tran.ProjectID, tran.TaskID, tran.SiteID, tran.LocationID);

		public virtual string GetDestinationInventorySource(INTran tran)
			=> GetInventorySource(tran.ToProjectID, tran.ToTaskID, tran.ToSiteID, tran.ToLocationID);

		protected virtual string GetInventorySource(int? projectID,  int? taskID, int? siteID, int? locationID)
		{
			var accountingMode = GetAccountingMode(projectID);
			if (accountingMode == ProjectAccountingModes.Linked)
			{
				if (locationID != null && !IsProjectLocation(locationID))
					return InventorySourceType.FreeStock;
				return InventorySourceType.ProjectStock;
			}

			return IsSpecificCostCenter(siteID, projectID, taskID)
				? InventorySourceType.ProjectStock
				: InventorySourceType.FreeStock;
		}

		protected virtual bool IsProjectLocation(int? locationId)
			=> INLocation.PK.Find(Base, locationId)?.ProjectID != null;

		protected virtual string BuildCostCenterCD(int? siteID, int? projectID, int? taskID)
		{
			var project = PMProject.PK.Find(Base, projectID);
			var task = PMTask.PK.Find(Base, projectID, taskID);

			if (project != null && task != null)
			{
				return string.Format("{0}/{1}", project.ContractCD.Trim(), task.TaskCD.Trim());
			}

			return null;
		}

		protected virtual INCostCenter FindOrCreateCostCenter(int? siteID, int? projectID, int? taskID)
		{
			int targetProjectID = projectID ?? ProjectDefaultAttribute.NonProject().GetValueOrDefault();

			var freeStock = new INCostCenter { CostCenterID = CostCenter.FreeStock };

			if (ProjectDefaultAttribute.IsNonProject(targetProjectID))
			{
				return freeStock;
			}

			var select = new PXSelect<INCostCenter,
				Where<INCostCenter.siteID, Equal<Required<INCostCenter.siteID>>,
				And<INCostCenter.projectID, Equal<Required<INCostCenter.projectID>>,
				And<INCostCenter.taskID, Equal<Required<INCostCenter.taskID>>>>>>(Base);

			INCostCenter existing = select.Select(siteID, targetProjectID, taskID);
			if (existing != null)
			{
				return existing;
			}

			if (GetAccountingMode(projectID) == ProjectAccountingModes.Linked)
				return freeStock;

			return InsertNewCostSite(siteID, targetProjectID, taskID);
		}

		protected virtual INCostCenter InsertNewCostSite(int? siteID, int? projectID, int? taskID)
		{
			var costSite = new INCostCenter
			{
				CostLayerType = GetCostLayerType(projectID),
				SiteID = siteID,
				ProjectID = projectID,
				TaskID = taskID,
				CostCenterCD = BuildCostCenterCD(siteID, projectID, taskID)
			};

			costSite = (INCostCenter)Base.Caches<INCostCenter>().Insert(costSite);
			if (costSite != null)
			{
				return costSite;
			}

			throw new InvalidOperationException("Failed to insert new INCostCenter");
		}

		protected string GetCostLayerType(int? projectID)
		{
			return GetAccountingMode(projectID) == ProjectAccountingModes.ProjectSpecific ? CostLayerType.Project : CostLayerType.Normal;
		}

		protected string GetAccountingMode(int? projectID)
		{
			var project = PMProject.PK.Find(Base, projectID);
			if (project != null && project.NonProject != true)
			{
				return project.AccountingMode;
			}

			return ProjectAccountingModes.Valuated;
		}

		protected virtual bool IsSpecificCostCenter(int? siteID, int? projectID, int? taskID)
		{
			return siteID != null && taskID != null && !ProjectDefaultAttribute.IsNonProject(projectID) && GetAccountingMode(projectID) != ProjectAccountingModes.Linked ;
		}
	}
}
