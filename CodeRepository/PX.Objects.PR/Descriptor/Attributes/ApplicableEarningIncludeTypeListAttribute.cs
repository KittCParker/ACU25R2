using PX.Data;

namespace PX.Objects.PR
{
	public class ApplicableEarningIncludeType
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
					new string[] { SelectedEarningTypes, AllEarningTypesExceptSelected },
					new string[] { Messages.SelectedEarningTypes, Messages.AllEarningTypesExceptSelected })
			{ }
		}

		public class selectedEarningTypes : PX.Data.BQL.BqlString.Constant<selectedEarningTypes>
		{
			public selectedEarningTypes() : base(SelectedEarningTypes) { }
		}

		public class allEarningTypesExceptSelected : PX.Data.BQL.BqlString.Constant<allEarningTypesExceptSelected>
		{
			public allEarningTypesExceptSelected() : base(AllEarningTypesExceptSelected) { }
		}

		public const string SelectedEarningTypes = "S";
		public const string AllEarningTypesExceptSelected = "A";
	}
}
