using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Collections.Generic;

namespace PX.Objects.FS
{
	public class ServiceOrderEntryProjectCostCenter : ProjectCostCenterBase<ServiceOrderEntry>, IN.ICostCenterSupport<FSSODet>
	{
		public int SortOrder => 200;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(FSSODet.siteID);
			yield return typeof(FSSODet.projectID);
			yield return typeof(FSSODet.projectTaskID);
		}

		public bool IsSpecificCostCenter(FSSODet line)
		{
			return IsSpecificCostCenter(line.SiteID, line.ProjectID, line.ProjectTaskID);
		}

		public virtual int GetCostCenterID(FSSODet tran)
		{
			return (int)FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.ProjectTaskID).CostCenterID;
		}

		public virtual INCostCenter GetCostCenter(FSSODet tran)
		{
			return FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.ProjectTaskID);
		}
	}
}
