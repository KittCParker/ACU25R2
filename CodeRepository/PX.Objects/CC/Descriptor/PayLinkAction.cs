using PX.Data;

namespace PX.Objects.CC
{
	public static class PayLinkAction
	{
		public const string Insert = "I";
		public const string Update = "U";
		public const string Read = "R";
		public const string Close = "C";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base()
			{

			}
		}

		public class read : PX.Data.BQL.BqlString.Constant<read>
		{
			public read() : base(Read) { }
		}
	}
}
