using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.EP;
using System;

namespace PX.Objects.EP.ClockInClockOut
{
	/// <summary>
	/// Represents the clock-in and clock-out time log.
	/// </summary>
	[PXCacheName(Messages.TimeLogCacheName)]
	[PXInternalUseOnly]
	public class EPTimeLog : PXBqlTable, IBqlTable
	{
		#region TimeLogID
		public abstract class timeLogID : BqlInt.Field<timeLogID> { }

		[PXDBIdentity(IsKey = true)]
		public virtual int? TimeLogID { get; set; }
		#endregion

		#region EmployeeID
		public abstract class employeeID : BqlInt.Field<employeeID> { }

		/// <summary>
		/// The identifier of the <see cref="EPEmployee">employee</see> who uses the time logging.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="CR.BAccount.BAccountID" /> field.
		/// </value>
		[PXDBInt]
		[PXDefault(typeof(Search<EPEmployee.bAccountID, Where<EPEmployee.userID, Equal<Current<AccessInfo.userID>>>>))]
		[PXUIField(DisplayName = "Employee")]
		[PXSubordinateAndWingmenSelector(typeof(EPDelegationOf.timeEntries))]
		[PXFieldDescription]
		public virtual int? EmployeeID { get; set; }
		#endregion

		#region RelatedEntityType
		public abstract class relatedEntityType : BqlString.Field<relatedEntityType> { }

		/// <summary>
		/// Contains the type of the related entity that is specified in <see cref="EPTimeLog.RelatedEntityID"/>.
		/// </summary>
		[PXDBString(255)]
		[PXEntityTypeList]
		[PXUIField(DisplayName = "Record Type", Enabled = false, IsReadOnly = true)]
		public virtual string RelatedEntityType { get; set; }
		#endregion

		#region RelatedEntityID
		public abstract class relatedEntityID : BqlGuid.Field<relatedEntityID> { }

		/// <summary>
		/// Contains the <see cref="INotable.NoteID"/> value of the time log-related entity.
		/// </summary>
		[PXDBGuid]
		public virtual Guid? RelatedEntityID { get; set; }
		#endregion

		#region TimeLogTypeID
		public abstract class timeLogTypeID : BqlString.Field<timeLogTypeID> { }

		/// <summary>
		/// The identifier of the <see cref="EPTimeLogType">time log type</see> associated with the time log record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="EPTimeLogType.TimeLogTypeID"/> field.
		/// </value>
		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXSelector(typeof(EPTimeLogType.timeLogTypeID), DescriptionField = typeof(EPTimeLogType.description), ValidateValue = false)]
		[PXUIField(DisplayName = "Type")]
		public virtual string TimeLogTypeID { get; set; }
		#endregion

		#region DocumentNbr
		public abstract class documentNbr : BqlString.Field<documentNbr> { }

		/// <summary>
		/// The document number of the time log record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the unique key values of the entity specified in <see cref="RelatedEntityID"/>.
		/// </value>
		[PXDBString(255)]
		[PXUIField(DisplayName = "Record ID", Enabled = false, IsReadOnly = true)]
		public virtual string DocumentNbr { get; set; }
		#endregion

		#region Summary
		public abstract class summary : BqlInt.Field<summary> { }

		/// <summary>
		/// The summary of the time log record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the description of the entity specified in <see cref="RelatedEntityID"/>.
		/// </value>
		[PXDBString(255)]
		[PXUIField(DisplayName = "Description")]
		public virtual string Summary { get; set; }
		#endregion

		#region ReportedInTimeZoneID
		public abstract class reportedInTimeZoneID : BqlString.Field<reportedInTimeZoneID> { }

		/// <summary>
		/// The timezone of the time log record.
		/// </summary>
		[PXUIField(DisplayName = "Reported in Time Zone", Enabled = false, Visible = false)]
		[PXDBString(32)]
		[PXTimeZone]
		public virtual string ReportedInTimeZoneID { get; set; }
		#endregion

		#region StartDate
		public abstract class startDate : BqlDateTime.Field<startDate> { }

		/// <summary>
		/// The start date and time of the time log record.
		/// </summary>
		[PXDBDateAndTime(DisplayNameDate = "Start Date", DisplayNameTime = "Start Time", UseTimeZone = true)]
		[PXFormula(typeof(ReportedDateToLocalDate<startDateReported, reportedInTimeZoneID>))]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? StartDate { get; set; }
		#endregion

		#region EndDate
		public abstract class endDate : BqlDateTime.Field<endDate> { }

		/// <summary>
		/// The end date and time of the time log record.
		/// </summary>
		[PXDBDateAndTime(DisplayNameDate = "End Date", DisplayNameTime = "End Time", UseTimeZone = true)]
		[PXFormula(typeof(ReportedDateToLocalDate<endDateReported, reportedInTimeZoneID>))]
		[PXUIField(DisplayName = "End Date")]
		public virtual DateTime? EndDate { get; set; }
		#endregion

		#region StartDateReported
		public abstract class startDateReported : BqlDateTime.Field<startDateReported> { }
		/// <summary>
		/// The start date and time, which are displayed and modified depending on the time zone in <see cref="ReportedInTimeZoneID"/>.
		/// </summary>
		[PXDBDateAndTime(DisplayNameDate = "Start Date", DisplayNameTime = "Start Time", UseTimeZone = false)]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? StartDateReported { get; set; }
		#endregion

		#region EndDateReported
		public abstract class endDateReported : BqlDateTime.Field<endDateReported> { }
		/// <summary>
		/// The end date and time, which are displayed and modified depending on the time zone in <see cref="ReportedInTimeZoneID"/>.
		/// </summary>
		[PXDBDateAndTime(DisplayNameDate = "End Date", DisplayNameTime = "End Time", UseTimeZone = false)]
		[PXUIField(DisplayName = "End Date")]
		public virtual DateTime? EndDateReported { get; set; }
		#endregion

		#region TimeSpent
		public abstract class timeSpent : BqlInt.Field<timeSpent> { }

		/// <summary>
		/// The time spent of the time log record.
		/// </summary>
		/// <value>
		/// The interval in minutes between <see cref="StartDate"/> and <see cref="EndDate"/>.
		/// </value>
		[PXDBInt]
		[PXTimeList]
		[PXUIField(DisplayName = "Time Spent")]
		public virtual int? TimeSpent { get; set; }
		#endregion

		#region IsLocked
		public abstract class isLocked : BqlBool.Field<isLocked> { }

		/// <summary>
		/// The field is equal to True if at least one <see cref="CR.PMTimeActivity"/> has been created from this record.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		public virtual bool? IsLocked { get; set; }
		#endregion

		#region Audit Fields

		#region tstamp
		[PXDBTimestamp]
		public virtual byte[] tstamp { get; set; }
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		#endregion

		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID
		[PXDBCreatedByScreenID]
		[PXUIField(DisplayName = "Created At", Enabled = false, IsReadOnly = true)]
		public virtual string CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true)]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region LastModifiedByID
		[PXDBLastModifiedByID]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedByID, Enabled = false, IsReadOnly = true)]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
		#endregion

		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		[PXUIField(DisplayName = "Last Modified At", Enabled = false, IsReadOnly = true)]
		public virtual string LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		#endregion

		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion

		#endregion
	}
}
