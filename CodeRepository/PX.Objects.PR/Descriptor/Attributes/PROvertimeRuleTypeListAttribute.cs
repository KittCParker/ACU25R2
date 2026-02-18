using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.PR
{
	public class PROvertimeRuleType
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { Daily, Weekly, Consecutive },
				new string[] { Messages.DailyRule, Messages.WeeklyRule, Messages.ConsecutiveRule })
			{ }
		}

		public class daily : BqlString.Constant<daily>
		{
			public daily() : base(Daily) { }
		}

		public class weekly : BqlString.Constant<weekly>
		{
			public weekly() : base(Weekly) { }
		}

		public class consecutive : BqlString.Constant<consecutive>
		{
			public consecutive() : base(Consecutive) { }
		}

		public const string Daily = "DAY";
		public const string Weekly = "WEK";
		public const string Consecutive = "CON";
	}
}
