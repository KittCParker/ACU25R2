using System;
using PX.Data;

namespace PX.Objects.FS
{
    [System.SerializableAttribute]
	[PXHidden]
	public class SchedulerInitData : PXBqlTable, PX.Data.IBqlTable
    {
		#region MapKey
		public abstract class mapAPIKey : PX.Data.BQL.BqlString.Field<mapAPIKey> { }

        [PXString]
        public virtual string MapAPIKey { get; set; }
		#endregion

		#region GPSRefreshTrackingTime
		public abstract class gPSRefreshTrackingTime : PX.Data.BQL.BqlString.Field<gPSRefreshTrackingTime> { }

		[PXInt]
		public virtual int? GPSRefreshTrackingTime { get; set; }
		#endregion

		#region EnableGPSTracking
		public abstract class enableGPSTracking : PX.Data.BQL.BqlBool.Field<enableGPSTracking> { }

		[PXBool]
		public virtual bool? EnableGPSTracking { get; set; }
		#endregion
	}
}
