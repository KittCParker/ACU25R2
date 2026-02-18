using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.EP;
using System;

namespace PX.Objects.FS
{
	/// <exclude/>
	[Serializable]
	[PXProjection(typeof(Select2<EPEmployee,
		InnerJoin<PX.SM.Users, On<PX.SM.Users.pKID.IsEqual<EPEmployee.userID>>,
		InnerJoin<PX.FS.FSGPSTrackingRequest, On<PX.FS.FSGPSTrackingRequest.userName.IsEqual<PX.SM.Users.username>>,
		InnerJoin<PX.FS.FSGPSTrackingHistory, On<PX.FS.FSGPSTrackingHistory.trackingID.IsEqual<PX.FS.FSGPSTrackingRequest.trackingID>>>>>>))]
	[PXCacheName(TX.TableName.SchedulerTrackingHistory)]
	public class SchedulerTrackingHistory : PXBqlTable, IBqlTable
	{
		#region BAccountID
		public abstract class bAccountID : PX.Data.BQL.BqlInt.Field<bAccountID> { }

		[PXDBInt(BqlField = typeof(EPEmployee.bAccountID))]
		public virtual int? BAccountID { get; set; }
		#endregion

		#region FullName
		public abstract class fullName : PX.Data.BQL.BqlString.Field<fullName> { }

		[PXDBString(BqlField = typeof(PX.SM.Users.fullName))]
		public virtual string FullName { get; set; }
		#endregion

		#region ExecutionDate
		public abstract class executionDate : PX.Data.BQL.BqlDateTime.Field<executionDate> { }

		[PXDBDate(BqlField = typeof(PX.FS.FSGPSTrackingHistory.executionDate))]
		public virtual DateTime? ExecutionDate { get; set; }
		#endregion

		#region Latitude
		public abstract class latitude : PX.Data.BQL.BqlDecimal.Field<latitude> { }

		[PXDBDecimal(BqlField = typeof(PX.FS.FSGPSTrackingHistory.latitude))]
		public virtual decimal? Latitude { get; set; }
		#endregion

		#region Longitude
		public abstract class longitude : PX.Data.BQL.BqlDecimal.Field<longitude> { }

		[PXDBDecimal(BqlField = typeof(PX.FS.FSGPSTrackingHistory.longitude))]
		public virtual decimal? Longitude { get; set; }
		#endregion

		#region Altitude

		public abstract class altitude : PX.Data.BQL.BqlDecimal.Field<altitude> { }

		[PXDBDecimal(BqlField = typeof(PX.FS.FSGPSTrackingHistory.altitude))]
		public virtual decimal? Altitude { get; set; }
		#endregion

		#region TrackLocation
		public abstract class trackLocation : PX.Data.BQL.BqlBool.Field<trackLocation> { }

		[PXBool]
		public virtual bool? TrackLocation { get; set; }
		#endregion

		#region Interval
		public abstract class interval : PX.Data.BQL.BqlInt.Field<interval> { }

		[PXInt]
		public virtual int? Interval { get; set; }
		#endregion
	}
}
