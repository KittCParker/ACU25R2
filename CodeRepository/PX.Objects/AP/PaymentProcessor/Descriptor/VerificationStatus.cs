using System.Linq;
using PX.Data;

using PaymentProcessorVerificationStatus = PX.PaymentProcessor.Data.VerificationStatus;

namespace PX.Objects.AP.PaymentProcessor
{
    public class VerificationStatus
    {
		public const string Unverified = "U";
		public const string Nominated = "N";
		public const string Verified = "V";
		public const string Undefined = "D";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetStatuses)
			{

			}

			public static (string, string)[] GetStatuses => new[] {
				(Unverified, Messages.Unverified),
				(Nominated, Messages.Nominated),
				(Verified, Messages.Verified),
				(Undefined, Messages.Undefined),
			};
		}

		private static (PaymentProcessorVerificationStatus userVerificationStatus, string statusAsString)[] statusMapping = {
			(PaymentProcessorVerificationStatus.Unverified, VerificationStatus.Unverified),
			(PaymentProcessorVerificationStatus.Nominated, VerificationStatus.Nominated),
			(PaymentProcessorVerificationStatus.Verified, VerificationStatus.Verified),
			(PaymentProcessorVerificationStatus.Undefined, VerificationStatus.Undefined)
		};

		public static string GetStatusAsString(PaymentProcessorVerificationStatus status)
		{
			var strStatus = statusMapping.Where(i => i.userVerificationStatus == status)
				.Select(i => i.statusAsString).FirstOrDefault();
			if (strStatus == null)
			{
				strStatus = Undefined;
			}
			return strStatus;
		}

		public class undefined : PX.Data.BQL.BqlString.Constant<undefined>
		{
			public undefined() : base(Undefined) { }
		}
	}
}
