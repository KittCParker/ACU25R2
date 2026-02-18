using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using System.Collections.Generic;

namespace PX.Objects.FS
{
	public class AppointmentEntryProjectCostCenter : ProjectCostCenterBase<AppointmentEntry>, IN.ICostCenterSupport<FSAppointmentDet>
	{
		public int SortOrder => 200;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		}

		public virtual IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(FSAppointmentDet.siteID);
			yield return typeof(FSAppointmentDet.projectID);
			yield return typeof(FSAppointmentDet.projectTaskID);
		}

		public bool IsSpecificCostCenter(FSAppointmentDet line)
		{
			return IsSpecificCostCenter(line.SiteID, line.ProjectID, line.ProjectTaskID);
		}

		public virtual int GetCostCenterID(FSAppointmentDet tran)
		{
			return (int)FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.ProjectTaskID).CostCenterID;
		}

		public virtual INCostCenter GetCostCenter(FSAppointmentDet tran)
		{
			return FindOrCreateCostCenter(tran.SiteID, tran.ProjectID, tran.ProjectTaskID);
		}
	}
}
