using PX.Data;

namespace PX.Objects.PR
{
	public class TaxFormBatchStatus
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { AllPublished, SomePublished, NonePublished },
				new string[] { Messages.AllPublished, Messages.SomePublished, Messages.NonePublished })
			{ }
		}

		public class allPublished : PX.Data.BQL.BqlString.Constant<allPublished>
		{
			public allPublished() : base(AllPublished)
			{
			}
		}

		public class somePublished : PX.Data.BQL.BqlString.Constant<somePublished>
		{
			public somePublished() : base(SomePublished)
			{
			}
		}

		public class nonePublished : PX.Data.BQL.BqlString.Constant<nonePublished>
		{
			public nonePublished() : base(NonePublished)
			{
			}
		}

		public const string AllPublished = "APB";
		public const string SomePublished = "SPB";
		public const string NonePublished = "NPB";
	}
}
