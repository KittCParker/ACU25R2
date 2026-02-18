using PX.Data;

namespace PX.Objects.AP.PaymentProcessor
{
    public class UserStatus
    {
		public const string Onboarded = "O";
		public const string OnboardRequired = "R";
		public const string Deactivated = "D";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetStatuses)
			{

			}

			public static (string, string)[] GetStatuses => new[] {
				(Onboarded, Messages.Onboarded), (OnboardRequired, Messages.OnboardRequired), (Deactivated, Messages.Deactivated)
			};
		}

		public class onboarded : PX.Data.BQL.BqlString.Constant<onboarded>
		{
			public onboarded() : base(Onboarded) {; }
		}

		public class onboardRequired : PX.Data.BQL.BqlString.Constant<onboardRequired>
		{
			public onboardRequired() : base(OnboardRequired) {; }
		}

		public class deactivated : PX.Data.BQL.BqlString.Constant<deactivated>
		{
			public deactivated() : base(Deactivated) {; }
		}
	}
}
