using PX.Data;

namespace PX.Objects.CA
{
	public class CABankFeedRetrievalStatus
	{
		public const string None = "N";
		public const string Success = "S";
		public const string Error = "E";
		public const string LoginFailed = "L";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetStatuses)
			{

			}

			public static (string, string)[] GetStatuses => new[] {
				(None, Messages.None), (Error, Messages.Error),
				(Success, Messages.Success), (LoginFailed, Messages.LoginFailed)
			};
		}
	}
}
