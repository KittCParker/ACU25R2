using PX.Data;
using PX.Data.BQL.Fluent;
using System;

namespace PX.Objects.FS
{
	/// <exclude/>
	#region PXProjection
	[Serializable]
	[PXProjection(typeof(SelectFrom<FSLicenseType>))]
	#endregion

	[PXCacheName(TX.TableName.EmployeeLicenseType)]
	public class SchedulerEmployeeLicenseType : PXBqlTable, IBqlTable
	{
		#region LicenseTypeID
		public abstract class licenseTypeID : PX.Data.BQL.BqlInt.Field<licenseTypeID> { }

		[PXDBInt(BqlField = typeof(FSLicenseType.licenseTypeID))]
		[PXSelector(typeof(FSLicenseType.licenseTypeID), SubstituteKey = typeof(FSLicenseType.licenseTypeCD))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_LICENSE_TYPE_ID)]
		public virtual int? LicenseTypeID { get; set; }
		#endregion
		#region LicenseTypeCD
		public abstract class licenseTypeCD : PX.Data.BQL.BqlString.Field<licenseTypeCD> { }

		[PXDBString(BqlField = typeof(FSLicenseType.licenseTypeCD))]
		public virtual string LicenseTypeCD { get; set; }
		#endregion
		#region Descr
		public abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }

		[PXDBString(BqlField = typeof(FSLicenseType.descr))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_LICENSE_TYPE_DESC, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string Descr { get; set; }
		#endregion
	}
}
