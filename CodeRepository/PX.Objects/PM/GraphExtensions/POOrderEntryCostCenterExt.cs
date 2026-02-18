using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using System;
using System.Collections.Generic;

namespace PX.Objects.PM
{
    public class POOrderEntryCostCenterExt : ProjectCostCenterBase<POOrderEntry>, IN.ICostCenterSupport<POLine>
	{		
		public virtual int SortOrder => 200;

		public static new bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(POLine.isSpecialOrder);
			yield return typeof(POLine.siteID);
			yield return typeof(POLine.projectID);
			yield return typeof(POLine.taskID);
		}

		public bool IsSpecificCostCenter(POLine line) => line.IsSpecialOrder != true && IsSpecificCostCenter(line.SiteID, line.ProjectID, line.TaskID);

		public virtual int GetCostCenterID(POLine tran)
		{
			return (int)FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID).CostCenterID;
		}

		public virtual INCostCenter GetCostCenter(POLine tran)
		{
			return FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID);
		}
	}
}
