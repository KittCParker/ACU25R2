using PX.Data;

namespace PX.Objects.AP.PaymentProcessor
{
    public class AccountUserStatus
    {
		public const string Pending = "P";
		public const string Nominated = "N";
		public const string Verified = "V";
		public const string Disabled = "D";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetStatuses)
			{

			}

			public static (string, string)[] GetStatuses => new[] {
				(Pending, Messages.Pending),
				(Nominated, Messages.Nominated),
				(Verified, Messages.Verified),
				(Disabled, Messages.Disabled),
			};
		}
	}
}
