#nullable enable

using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.ProjectAccounting.Descriptor;

namespace PX.Objects.CN.ProjectAccounting.PM.DAC
{
	public static class SubstantiatedBillingMode
	{
		public const string DateOnly = "D";

		public class dateOnly : BqlString.Constant<dateOnly>
		{
			public dateOnly() : base(DateOnly) {}
		}

		public const string ProFormaOnly = "P";

		public class proFormaOnly : BqlString.Constant<proFormaOnly>
		{
			public proFormaOnly() : base(ProFormaOnly) {}
		}

		public const string ProFormaAndDate = "B";

		public class proFormaAndDate : BqlString.Constant<proFormaAndDate>
		{
			public proFormaAndDate() : base(ProFormaAndDate) {}
		}

		public static string[] StringListValues => new[]
		{
			DateOnly,
			ProFormaOnly,
			ProFormaAndDate
		};

		public static string[] StringListLabels => new[]
		{
			ProjectAccountingLabels.SubstantiatedBillingDateOnly,
			ProjectAccountingLabels.SubstantiatedBillingProFormaOnly,
			ProjectAccountingLabels.SubstantiatedBillingProFormaAndDate
		};

		public class StringListAttribute : PXStringListAttribute
		{
			public StringListAttribute()
				: base(StringListValues, StringListLabels)
			{
			}
		}
	}
}
