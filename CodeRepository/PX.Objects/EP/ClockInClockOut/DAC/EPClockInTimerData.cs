using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.EP;
using System;

namespace PX.Objects.EP.ClockInClockOut
{
	/// <summary>
	/// Represents the clock-in and clock-out timer data.
	/// </summary>
	[PXCacheName("Timer")]
	[PXInternalUseOnly]
	public class EPClockInTimerData : PXBqlTable, IBqlTable
	{
		#region TimerDataID
		public abstract class timerDataID : BqlInt.Field<timerDataID> { }

		/// <summary>
		/// The unique identifier of the clock-in and clock-out timer record.
		/// </summary>
		[PXDBIdentity(IsKey = true)]
		public virtual int? TimerDataID { get; set; }
		#endregion

		#region EmployeeID
		public abstract class employeeID : BqlInt.Field<employeeID> { }

		/// <summary>
		/// The identifier of the <see cref="EPEmployee">employee</see> associated with the timer record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="EPEmployee.bAccountID"/> field.
		/// </value>
		[PXDBInt]
		public virtual int? EmployeeID { get; set; }
		#endregion

		#region TimeLogTypeID
		public abstract class timeLogTypeID : BqlString.Field<timeLogTypeID> { }

		/// <summary>
		/// The identifier of the <see cref="EPTimeLogType">time log type</see> associated with the timer record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="EPTimeLogType.TimeLogTypeID"/> field.
		/// </value>
		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXDefault(typeof(Search<EPSetupClockIn.defTimeLogTypeID>), PersistingCheck = PXPersistingCheck.Nothing)]
		[TimeLogTypeList]
		[PXUIField(DisplayName = "Type")]
		public virtual string TimeLogTypeID { get; set; }
		#endregion

		#region Summary
		public abstract class summary : BqlString.Field<summary> { }

		/// <summary>
		/// The summary of the timer record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the description of the entity specified in <see cref="RelatedEntityID"/>.
		/// </value>
		[PXDBString(255)]
		[PXUIField(DisplayName = "Summary")]
		public virtual string Summary { get; set; }
		#endregion

		#region DocumentNbr
		public abstract class documentNbr : BqlString.Field<documentNbr> { }

		/// <summary>
		/// The document number of the timer record.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the unique key values of the entity specified in <see cref="RelatedEntityID"/>.
		/// </value>
		[PXDBString(255)]
		[PXUIField(DisplayName = "Document Nbr.")]
		public virtual string DocumentNbr { get; set; }
		#endregion

		#region RelatedEntityType
		public abstract class relatedEntityType : BqlString.Field<relatedEntityType> { }

		/// <summary>
		/// Contains the type of the related entity that is specified in <see cref="RelatedEntityID"/>.
		/// </summary>
		[PXDBString(255)]
		[PXEntityTypeList]
		public virtual string RelatedEntityType { get; set; }
		#endregion

		#region RelatedEntityID
		public abstract class relatedEntityID : BqlGuid.Field<relatedEntityID> { }

		/// <summary>
		/// Contains the <see cref="INotable.NoteID"/> value of the timer-related entity.
		/// </summary>
		[PXDBGuid]
		public virtual Guid? RelatedEntityID { get; set; }
		#endregion

		#region StartDate
		public abstract class startDate : BqlDateTime.Field<startDate> { }

		/// <summary>
		/// The start date and time of the timer record.
		/// </summary>
		[PXDBDateAndTime(UseTimeZone = false)]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? StartDate { get; set; }
		#endregion

		#region TimeSpent
		public abstract class timeSpent : BqlInt.Field<timeSpent> { }

		/// <summary>
		/// The time spent when the timer was running.
		/// </summary>
		/// <value>
		/// The value of this field is in seconds.
		/// </value>
		[PXDBInt]
		[PXUIField(DisplayName = "Time Spent")]
		public virtual int? TimeSpent { get; set; }
		#endregion

		#region Unbound Fields

		#region Status
		public abstract class status : BqlString.Field<status> { }

		/// <summary>
		/// The status of the timer record.
		/// </summary>
		/// <value>
		/// The field can have one of the values listed in <see cref="EPTimerStatus"/>.
		/// </value>
		[PXString(1, IsFixed = true)]
		[EPTimerStatus.List]
		[ClockInTimerStatus(typeof(timerDataID), typeof(startDate))]
		[PXUIField(DisplayName = "Status")]
		public virtual string Status { get; set; }
		#endregion

		#region EntityName
		public abstract class entityName : BqlString.Field<entityName> { }

		/// <summary>
		/// The user-friendly name of the timer-related entity.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the entity type specified in <see cref="RelatedEntityID"/>.
		/// </value>
		[PXString]
		[DisplayEntityName(typeof(relatedEntityType))]
		[PXUIField(DisplayName = "Entity Name")]
		public virtual string EntityName { get; set; }
		#endregion

		#region StartDateUTC
		public abstract class startDateUTC : BqlDateTime.Field<startDateUTC> { }

		/// <summary>
		/// The start date of the timer. 
		/// </summary>
		/// <value>
		/// The value of this field is compatible with JavaScript and TypeScript UTC date/time string format.
		/// </value>
		[PXString]
		public virtual string StartDateUTC { get { return StartDate != null ? StartDate.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffZ") : null; } }
		#endregion

		#region TimerDisplay
		public abstract class timerDisplay : BqlString.Field<timerDisplay> { }

		/// <summary>
		/// The placeholder field to show the elapsed time of the timer in the UI.
		/// </summary>
		/// <value>
		/// The value of this field is set in the UI only.
		/// </value>
		[PXString]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIVisible(typeof(Where<status, NotEqual<EPTimerStatus.stopped>, And<startDate.IsNotNull>>))]
		public virtual string TimerDisplay { get { return string.Empty; } }
		#endregion

		#region IsClockIn
		public abstract class isClockIn : BqlBool.Field<isClockIn> { }

		/// <summary>
		/// A Boolean value that indicates (if set to True) that the Clock-In button should be displayed.
		/// </summary>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsClockIn
		{
			[PXDependsOnFields(typeof(status))]
			get => Status == EPTimerStatus.Stopped;
		}
		#endregion

		#region IsPause
		public abstract class isPause : BqlBool.Field<isPause> { }

		/// <summary>
		/// A Boolean value that indicates (if set to True) that the Pause button should be displayed.
		/// </summary>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsPause
		{
			[PXDependsOnFields(typeof(status))]
			get => Status == EPTimerStatus.Running;
		}
		#endregion

		#region IsStart
		public abstract class isStart : BqlBool.Field<isStart> { }

		/// <summary>
		/// A Boolean value that indicates (if set to True) that the Start button should be displayed.
		/// </summary>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsStart
		{
			[PXDependsOnFields(typeof(status))]
			get => Status == EPTimerStatus.Paused;
		}
		#endregion

		#region IsStop
		public abstract class isStop : BqlBool.Field<isStop> { }

		/// <summary>
		/// A Boolean value that indicates (if set to True) that the Stop button should be displayed.
		/// </summary>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsStop
		{
			[PXDependsOnFields(typeof(status))]
			get => Status == EPTimerStatus.Paused || Status == EPTimerStatus.Running;
		}
		#endregion

		#endregion Unbound Fields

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
