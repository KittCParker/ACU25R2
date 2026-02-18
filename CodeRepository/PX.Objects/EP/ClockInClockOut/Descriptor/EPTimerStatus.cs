using PX.Data.BQL;
using PX.Data;
using PX.Common;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public class EPTimerStatus
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
					new[] { Unavailable, Stopped, Paused, Running },
					new[] { Unavailable, Stopped, Paused, Running })
			{ }
		}

		public const string Unavailable = "U";
		public const string Stopped = "S";
		public const string Paused = "P";
		public const string Running = "R";

		public class unavailable : BqlString.Constant<unavailable>
		{
			public unavailable() : base(Unavailable) { }
		}

		public class stopped : BqlString.Constant<stopped>
		{
			public stopped() : base(Stopped) { }
		}

		public class paused : BqlString.Constant<paused>
		{
			public paused() : base(Paused) { }
		}

		public class running : BqlString.Constant<running>
		{
			public running() : base(Running) { }
		}
	}
}
