using PX.Data;

namespace PX.Objects.PR
{
	public class TaxFormType : PXStringListAttribute
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { T4, Releve1 },
				new string[] { Messages.T4Form, Messages.RL1Form })
			{ }
		}

		public class t4 : PX.Data.BQL.BqlString.Constant<t4>
		{
			public t4() : base(T4) { }
		}

		public class releve1 : PX.Data.BQL.BqlString.Constant<releve1>
		{
			public releve1() : base(Releve1) { }
		}

		public const string T4 = "T4";
		public const string Releve1 = "RL1";
	}
}
