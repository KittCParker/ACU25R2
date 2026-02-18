using PX.Common;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.EP.ClockInClockOut
{
	/// <summary>
	/// Extends <see cref="EPEmployee"/> to add the clock-in and clock-out functionality.
	/// </summary>
	[PXInternalUseOnly]
	public sealed class EPEmployeeClockIn : PXCacheExtension<EPEmployee>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();
		}

		#region ActiveClockInTimerID
		public abstract class activeClockInTimerID : PX.Data.BQL.BqlInt.Field<activeClockInTimerID> { }

		/// <summary>
		/// The unique identifier of the current timer associated with this employee. 
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the timer identifier specified in <see cref="EPClockInTimerData.timerDataID"/>.
		/// </value>
		[PXDBInt]
		public int? ActiveClockInTimerID { get; set; }
		#endregion
	}
}
