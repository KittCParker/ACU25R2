using PX.Data;
using PX.Data.BQL.Fluent;
using System;

namespace PX.Objects.FS
{
	/// <exclude/>
	#region PXProjection
	[Serializable]
	[PXProjection(typeof(SelectFrom<FSGeoZone>))]
	#endregion

	[PXCacheName(TX.TableName.AppointmentGeoZone)]
	public class SchedulerEmployeeGeoZone : PXBqlTable, PX.Data.IBqlTable
	{
		#region GeoZoneID
		public abstract class geoZoneID : PX.Data.BQL.BqlInt.Field<geoZoneID> { }

		[PXDBInt(BqlField = typeof(FSGeoZone.geoZoneID))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_GEOZONE_ID, Enabled = false)]
		public virtual int? GeoZoneID { get; set; }
		#endregion
		#region GeoZoneCD
		public abstract class geoZoneCD : PX.Data.BQL.BqlString.Field<geoZoneCD> { }

		[PXDBString(BqlField = typeof(FSGeoZone.geoZoneCD))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_GEOZONE_ID, Visibility = PXUIVisibility.SelectorVisible)]
		[PXSelector(typeof(FSGeoZone.geoZoneCD), DescriptionField = typeof(FSGeoZone.descr))]
		[NormalizeWhiteSpace]
		public virtual string GeoZoneCD { get; set; }
		#endregion
		#region Descr
		public abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }

		[PXDBString(BqlField = typeof(FSGeoZone.descr))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_GEOZONE_DESC, Enabled = false)]
		public virtual string Descr { get; set; }
		#endregion
	}
}
