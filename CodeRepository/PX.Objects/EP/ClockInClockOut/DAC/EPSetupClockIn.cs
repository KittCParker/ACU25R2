using PX.Common;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.EP.ClockInClockOut
{
	/// <summary>
	/// Extends <see cref="EPSetup"/> to add the clock-in and clock-out functionality.
	/// </summary>
	[PXInternalUseOnly]
	public sealed class EPSetupClockIn : PXCacheExtension<EPSetup>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();
		}

		#region DefTimeLogTypeID
		public abstract class defTimeLogTypeID : PX.Data.BQL.BqlString.Field<defTimeLogTypeID> { }

		public sealed class TimeLogTypeWork : PX.Data.BQL.BqlString.Constant<TimeLogTypeWork>
		{
			public TimeLogTypeWork() : base("WORK") { }
		}
		/// <summary>
		/// The default time log type for the clock-in and clock-out functionality.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the time log type in <see cref="EPTimeLogType.timeLogTypeID"/>.
		/// </value>
		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXUIField(DisplayName = "Default Time Log Type")]
		[PXDefault(typeof(Search<EPTimeLogType.timeLogTypeID, Where<EPTimeLogType.timeLogTypeID, Equal<TimeLogTypeWork>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXSelector(typeof(EPTimeLogType.timeLogTypeID), DescriptionField = typeof(EPTimeLogType.description))]
		public string DefTimeLogTypeID
		{
			get;
			set;
		}
		#endregion
	}
}
