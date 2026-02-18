using PX.Data;

namespace PX.Objects.PR
{
	public class TransferDateType
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { AnniversaryDate, SpecificDate },
				new string[] { Messages.AnniversaryDate, Messages.SpecificDate })
			{ }
		}

		public class anniversary : PX.Data.BQL.BqlString.Constant<anniversary>
		{
			public anniversary() : base(AnniversaryDate) { }
		}

		public class specificDate : PX.Data.BQL.BqlString.Constant<specificDate>
		{
			public specificDate() : base(SpecificDate) { }
		}

		public const string AnniversaryDate = "A";
		public const string SpecificDate = "S";
	}
}
