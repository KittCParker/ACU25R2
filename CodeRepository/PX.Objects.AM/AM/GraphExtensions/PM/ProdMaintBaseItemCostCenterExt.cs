using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Collections.Generic;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Production Order cost center defaulting extension
	/// </summary>
	/// <typeparam name="TGraph"></typeparam>
	public abstract class ProdMaintBaseItemCostCenterExt<TGraph> : ProjectCostCenterBase<TGraph>,
															   ICostCenterSupport<AMProdItem>
	where TGraph : ProdMaintBase<TGraph>, new()
	{
		public int SortOrder => 200;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(AMProdItem.siteID);
			yield return typeof(AMProdItem.projectID);
			yield return typeof(AMProdItem.taskID);
		}

		public bool IsSpecificCostCenter(AMProdItem matl)
		{
			if (!matl.UpdateProject.GetValueOrDefault()) return false;
			return IsSpecificCostCenter(matl.SiteID, matl.ProjectID, matl.TaskID);
		}

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="matl"></param>
		/// <returns></returns>
		public virtual int GetCostCenterID(AMProdItem matl)
		{
			return (int)FindOrCreateCostCenter(matl.SiteID, matl.ProjectID, matl.TaskID).CostCenterID;
		}

		/// <summary>
		/// Get the cost center for the material line
		/// </summary>
		/// <param name="matl"></param>
		/// <returns></returns>
		public virtual INCostCenter GetCostCenter(AMProdItem matl)
		{
			return FindOrCreateCostCenter(matl.SiteID, matl.ProjectID, matl.TaskID);
		}
	}
}
