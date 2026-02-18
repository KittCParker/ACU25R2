using PX.Common;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.EP.ClockInClockOut
{
	/// <summary>
	/// Extends <see cref="PMTimeActivity"/> to add the clock-in and clock-out functionality.
	/// </summary>
	[PXInternalUseOnly]
	public sealed class PMTimeActivityClockIn : PXCacheExtension<PMTimeActivity>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();
		}

		#region TimeLogID
		public abstract class timeLogID : PX.Data.BQL.BqlInt.Field<timeLogID> { }
		/// <summary>
		/// The time log associated with this time activity. 
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the time log in <see cref="EPTimeLog.timeLogID"/>.
		/// </value>
		[PXDBInt]
		public int? TimeLogID { get; set; }
		#endregion

		#region IsCreatedFromTimeLog
		public abstract class isCreatedFromTimeLog : PX.Data.BQL.BqlBool.Field<isCreatedFromTimeLog> { }
		/// <summary>
		/// Read-only field that is equal to <c>true</c> in case the record
		/// was created based on <see cref="EPTimeLog">entity</see>.
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Time Log", Enabled = false, Visible = false)]
		public bool? IsCreatedFromTimeLog
		{
			[PXDependsOnFields(typeof(timeLogID))]
			get => TimeLogID != null;
			set { }
		}
		#endregion
	}
}
