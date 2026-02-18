using PX.Data;

namespace PX.Objects.CA
{
	public class CABankFeedType
	{
		public const string Plaid = "P";
		public const string MX = "M";
		public const string TestPlaid = "T";
		public const string File = "F";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetTypes)
			{

			}

			public static (string, string)[] GetTypes => new[] {
				(Plaid, Messages.Plaid), (MX, Messages.MX),
				(File, Messages.File), (TestPlaid, Messages.TestPlaid)
			};
		}

		public class mx : PX.Data.BQL.BqlString.Constant<mx>
		{
			public mx() : base(MX) { }
		}

		public class plaid : PX.Data.BQL.BqlString.Constant<plaid>
		{
			public plaid() : base(Plaid) { }
		}

		public class testPlaid : PX.Data.BQL.BqlString.Constant<testPlaid>
		{
			public testPlaid() : base(Plaid) { }
		}

		public class file : PX.Data.BQL.BqlString.Constant<testPlaid>
		{
			public file() : base(File) { }
		}
	}
}
