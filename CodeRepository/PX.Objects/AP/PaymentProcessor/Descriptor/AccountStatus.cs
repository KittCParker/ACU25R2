#nullable enable
using System.Linq;

using PX.Data;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor
{
	public class AccountStatus
	{
		public const string Pending = "P";
		public const string Active = "A";
		public const string Invalid = "I";
		public const string Expired = "E";
		public const string Disabled = "D";
		public const string Blocked = "B";
		public const string Unknown = "U"; // Used for unknown status

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetStatuses)
			{

			}

			public static (string, string)[] GetStatuses => new[] {
				(Pending, Messages.Pending),
				(Active, Messages.Active),
				(Invalid, Messages.Invalid),
				(Expired, Messages.Expired),
				(Disabled, Messages.Disabled),
				(Blocked, Messages.Blocked),
				(Unknown, Messages.Unknown)
			};
		}

		private static (BankAccountStatus bankAccountStatus, string statusAsString)[] statusMapping = {
			(BankAccountStatus.Pending, Pending),
			(BankAccountStatus.Active, Active),
			(BankAccountStatus.Invalid, Invalid),
			(BankAccountStatus.Expired, Expired),
			(BankAccountStatus.Disabled, Disabled),
			(BankAccountStatus.Blocked, Blocked),
			(BankAccountStatus.Undefined, Unknown)
		};

		public static string GetStatusAsString(BankAccountStatus status)
		{
			var strStatus = statusMapping.Where(i => i.bankAccountStatus == status)
				.Select(i => i.statusAsString).FirstOrDefault();
			if (strStatus == null)
			{
				strStatus = Unknown;
			}
			return strStatus;
		}

		public class pending : PX.Data.BQL.BqlString.Constant<pending>
		{
			public pending() : base(Pending) {; }
		}

		public class active : PX.Data.BQL.BqlString.Constant<active>
		{
			public active() : base(Active) {; }
		}

		public class invalid : PX.Data.BQL.BqlString.Constant<invalid>
		{
			public invalid() : base(Invalid) {; }
		}

		public class expired : PX.Data.BQL.BqlString.Constant<expired>
		{
			public expired() : base(Expired) {; }
		}

		public class disabled : PX.Data.BQL.BqlString.Constant<disabled>
		{
			public disabled() : base(Disabled) {; }
		}

		public class blocked : PX.Data.BQL.BqlString.Constant<blocked>
		{
			public blocked() : base(Blocked) {; }
		}
	}
}
