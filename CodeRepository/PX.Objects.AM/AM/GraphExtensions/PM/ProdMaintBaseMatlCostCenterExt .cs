using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Collections.Generic;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Material cost center defaulting extension
	/// </summary>
	/// <typeparam name="TGraph"></typeparam>
	public abstract class ProdMaintBaseMatlCostCenterExt<TGraph> : ProjectCostCenterBase<TGraph>,
															   ICostCenterSupport<AMProdMatl>
	where TGraph : ProdMaintBase<TGraph>, new()
	{
		public int SortOrder => 200;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(AMProdMatl.siteID);
			yield return typeof(AMProdMatl.projectID);
			yield return typeof(AMProdMatl.taskID);
			yield return typeof(AMProdMatl.inventorySource);
		}

		public bool IsSpecificCostCenter(AMProdMatl matl)
		{
			if (!matl.UpdateProject.GetValueOrDefault() || matl.InventorySource == InventorySourceType.FreeStock) return false;
			return IsSpecificCostCenter(matl.SiteID, matl.ProjectID, matl.TaskID);
		}

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="matl"></param>
		/// <returns></returns>
		public virtual int GetCostCenterID(AMProdMatl matl)
		{
			return (int)FindOrCreateCostCenter(matl.SiteID, matl.ProjectID, matl.TaskID).CostCenterID;
		}

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="matl"></param>
		/// <returns></returns>
		public virtual INCostCenter GetCostCenter(AMProdMatl matl)
		{
			return FindOrCreateCostCenter(matl.SiteID, matl.ProjectID, matl.TaskID);
		}
	}
}
