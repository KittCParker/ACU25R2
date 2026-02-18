using PX.Data;

namespace PX.Objects.PR
{
	public class BandingRuleRoundingMethod
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { RoundUp, RoundDown },
				new string[] { Messages.RoundUp, Messages.RoundDown })
			{ }
		}

		public class roundUp : PX.Data.BQL.BqlString.Constant<roundUp>
		{
			public roundUp() : base(RoundUp) { }
		}

		public class roundDown : PX.Data.BQL.BqlString.Constant<roundDown>
		{
			public roundDown() : base(RoundDown) { }
		}

		public const string RoundUp = "U";
		public const string RoundDown = "D";
	}
}
