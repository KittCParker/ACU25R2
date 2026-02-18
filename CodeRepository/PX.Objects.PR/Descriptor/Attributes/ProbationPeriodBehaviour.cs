using PX.Data;

namespace PX.Objects.PR
{
	public class ProbationPeriodBehaviour
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { AccruedAndAvailable, AccruedButNotAvailable, NotAccrued },
				new string[] { Messages.AccruedAndAvailable, Messages.AccruedButNotAvailable, Messages.NotAccrued })
			{ }
		}

		public class accruedAndAvailable : PX.Data.BQL.BqlString.Constant<accruedAndAvailable>
		{
			public accruedAndAvailable() : base(AccruedAndAvailable) { }
		}

		public class accruedButNotAvailable : PX.Data.BQL.BqlString.Constant<accruedButNotAvailable>
		{
			public accruedButNotAvailable() : base(AccruedButNotAvailable) { }
		}

		public class notAccrued : PX.Data.BQL.BqlString.Constant<notAccrued>
		{
			public notAccrued() : base(NotAccrued) { }
		}

		public const string AccruedAndAvailable = "AAA";
		public const string AccruedButNotAvailable = "ANA";
		public const string NotAccrued = "NAC";
	}
}
