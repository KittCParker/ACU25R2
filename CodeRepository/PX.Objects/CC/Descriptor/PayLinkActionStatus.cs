using PX.Data;

namespace PX.Objects.CC
{
	public static class PayLinkActionStatus
	{
		public const string Open = "O";
		public const string Success = "S";
		public const string Error = "E";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base()
			{

			}
		}

		public class error : PX.Data.BQL.BqlString.Constant<error>
		{
			public error() : base(Error) { }
		}
	}
}
