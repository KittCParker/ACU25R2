using PX.Data;

namespace PX.Objects.PR
{
	public class SettingLevel
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { Global, Company, Branch, Employee, Fein },
				new string[] { Messages.Global_Value, Messages.Company_Value, Messages.Branch_Value, Messages.Employee_Value, Messages.FEIN_Value })
			{ }
		}

		public class global : PX.Data.BQL.BqlString.Constant<global>
		{
			public global() : base(Global) { }
		}

		public class company : PX.Data.BQL.BqlString.Constant<company>
		{
			public company() : base(Company) { }
		}

		public class branch : PX.Data.BQL.BqlString.Constant<branch>
		{
			public branch() : base(Branch) { }
		}

		public class employee : PX.Data.BQL.BqlString.Constant<employee>
		{
			public employee() : base(Employee) { }
		}

		public class fein : PX.Data.BQL.BqlString.Constant<fein>
		{
			public fein() : base(Fein) { }
		}

		public const string Global = "T";
		public const string Company = "C";
		public const string Branch = "B";
		public const string Employee = "E";
		public const string Fein = "F";
	}
}
