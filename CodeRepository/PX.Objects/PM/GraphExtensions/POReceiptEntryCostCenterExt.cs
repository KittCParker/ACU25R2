using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using System;
using System.Collections.Generic;

namespace PX.Objects.PM
{
    public class POReceiptEntryCostCenterExt : ProjectCostCenterBase<POReceiptEntry>, IN.ICostCenterSupport<POReceiptLine>
	{		
		public virtual int SortOrder => 200;

		public static new bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(POReceiptLine.isSpecialOrder);
			yield return typeof(POReceiptLine.siteID);
			yield return typeof(POReceiptLine.projectID);
			yield return typeof(POReceiptLine.taskID);
		}

		public bool IsSpecificCostCenter(POReceiptLine line) => line.IsSpecialOrder != true && IsSpecificCostCenter(line.SiteID, line.ProjectID, line.TaskID);

		public virtual int GetCostCenterID(POReceiptLine tran)
		{
			return (int)FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID).CostCenterID;
		}

		public virtual INCostCenter GetCostCenter(POReceiptLine tran)
		{
			return FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.TaskID);
		}
	}
}
