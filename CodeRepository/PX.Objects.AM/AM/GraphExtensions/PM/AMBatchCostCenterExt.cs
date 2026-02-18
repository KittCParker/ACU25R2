using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Collections.Generic;

namespace PX.Objects.AM
{
	/// <summary>
	/// MFG Batch cost center updating extension
	/// </summary>
	public class AMBatchCostCenterExt : ProjectCostCenterBase<AMBatchEntryBase>, ICostCenterSupport<AMMTran>
	{
		public int SortOrder => 200;


		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual void _(Events.FieldUpdated<AMMTran, AMMTran.prodOrdID> e)
		{
			if (e.Row == null) return;
			e.Cache.SetDefaultExt<AMMTran.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldUpdated<AMMTran, AMMTran.locationID> e)
		{
			if (e.Row == null) return;

			var project = PMProject.PK.Find(Base, e.Row.ProjectID);
			if (project?.AccountingMode != ProjectAccountingModes.Linked)
				return;

			e.Cache.SetDefaultExt<AMMTran.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldDefaulting<AMMTran, AMMTran.inventorySource> e)
		{
			if (e.Row == null) return;

			var project = PMProject.PK.Find(Base, e.Row.ProjectID);
			if (project == null || project.NonProject == true) return;

			if (project.AccountingMode == ProjectAccountingModes.Linked)
			{
				e.NewValue = IsProjectLocation(e.Row.LocationID)
					? InventorySourceType.ProjectStock
					: InventorySourceType.FreeStock;
				return;
			}
			else
			{
				var prodItem = AMProdItem.PK.Find(Base, e.Row.OrderType, e.Row.ProdOrdID);
				if (prodItem?.UpdateProject != true)
				{
					e.NewValue = InventorySourceType.FreeStock;
					return;
				}
			}

			var inventoryItem = InventoryItem.PK.Find(Base, e.Row.InventoryID);

			var inventorySource = InventorySourceType.ProjectStock;
			if (inventoryItem != null)
				inventorySource = inventoryItem.DefaultInventorySourceForProjects;

			e.NewValue = inventorySource;
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(AMMTran.siteID);
			yield return typeof(AMMTran.projectID);
			yield return typeof(AMMTran.taskID);
			yield return typeof(AMMTran.inventorySource);
		}

		public bool IsSpecificCostCenter(AMMTran line)
			=> line.InventorySource != InventorySourceType.FreeStock
			&& IsSpecificCostCenter(line.SiteID, line.ProjectID, line.TaskID);

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="tran"></param>
		/// <returns></returns>
		public virtual int GetCostCenterID(AMMTran tran)
		{
			return (int)FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID).CostCenterID;
		}

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="tran"></param>
		/// <returns></returns>
		public virtual INCostCenter GetCostCenter(AMMTran tran)
		{
			return FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID);
		}
	}
}
