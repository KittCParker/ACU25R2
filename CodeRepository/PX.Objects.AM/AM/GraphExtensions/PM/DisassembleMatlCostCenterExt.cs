using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Collections.Generic;

namespace PX.Objects.AM
{
	public abstract class DisassembleMatlCostCenterExt : ProjectCostCenterBase<DisassemblyEntry>,
														   ICostCenterSupport<AMDisassembleTran>
	{
		public int SortOrder => 200;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual void _(Events.FieldUpdated<AMDisassembleBatch, AMDisassembleBatch.prodOrdID> e)
		{
			if (e.Row == null) return;
			e.Cache.SetDefaultExt<AMDisassembleBatch.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldUpdated<AMDisassembleBatch, AMDisassembleBatch.locationID> e)
		{
			if (e.Row == null) return;

			var project = PMProject.PK.Find(Base, e.Row.ProjectID);
			if (project?.AccountingMode != ProjectAccountingModes.Linked)
				return;

			e.Cache.SetDefaultExt<AMDisassembleBatch.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldDefaulting<AMDisassembleBatch, AMDisassembleBatch.inventorySource> e)
		{
			if (e.Row == null) return;

			e.NewValue = GetDefaultInventorySource(e.Row.ProjectID, e.Row.LocationID, e.Row.OrderType, e.Row.ProdOrdID);
		}

		public virtual void _(Events.FieldUpdated<AMDisassembleTran, AMDisassembleTran.prodOrdID> e)
		{
			if (e.Row == null) return;
			e.Cache.SetDefaultExt<AMMTran.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldUpdated<AMDisassembleTran, AMDisassembleTran.locationID> e)
		{
			if (e.Row == null) return;

			var project = PMProject.PK.Find(Base, e.Row.ProjectID);
			if (project?.AccountingMode != ProjectAccountingModes.Linked)
				return;

			e.Cache.SetDefaultExt<AMDisassembleTran.inventorySource>(e.Row);
		}

		public virtual void _(Events.FieldDefaulting<AMDisassembleTran, AMDisassembleTran.inventorySource> e)
		{
			if (e.Row == null) return;

			e.NewValue = GetDefaultInventorySource(e.Row.ProjectID, e.Row.LocationID, e.Row.OrderType, e.Row.ProdOrdID);
		}

		protected virtual string GetDefaultInventorySource(int? projectID, int? locationID, string orderType, string prodOrdID)
		{
			var project = PMProject.PK.Find(Base, projectID);
			if (project == null || project.NonProject == true)
				return null;

			var prodItem = AMProdItem.PK.Find(Base, orderType, prodOrdID);
			if (prodItem == null) return null;

			if (prodItem.UpdateProject != true)
				return InventorySourceType.FreeStock;

			if (project.AccountingMode == ProjectAccountingModes.Linked)
			{
				return IsProjectLocation(locationID)
					? InventorySourceType.ProjectStock
					: InventorySourceType.FreeStock;
			}

			return InventorySourceType.ProjectStock;
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(AMDisassembleTran.siteID);
			yield return typeof(AMDisassembleTran.projectID);
			yield return typeof(AMDisassembleTran.taskID);
			yield return typeof(AMDisassembleTran.inventorySource);
		}

		public bool IsSpecificCostCenter(AMDisassembleTran line)
			=> line.InventorySource != InventorySourceType.FreeStock
			&& IsSpecificCostCenter(line.SiteID, line.ProjectID, line.TaskID);

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="line"></param>
		/// <returns></returns>
		public virtual int GetCostCenterID(AMDisassembleTran line)
		{
			return (int)FindOrCreateCostCenter(line.SiteID, line.ProjectID, line.TaskID).CostCenterID;
		}

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="line"></param>
		/// <returns></returns>
		public virtual INCostCenter GetCostCenter(AMDisassembleTran line)
		{
			return FindOrCreateCostCenter(line.SiteID, line.ProjectID, line.TaskID);
		}
	}
}
