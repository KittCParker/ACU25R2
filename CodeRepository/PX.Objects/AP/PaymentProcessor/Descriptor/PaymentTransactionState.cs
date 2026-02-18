using PX.Data;

namespace PX.Objects.AP.PaymentProcessor.Descriptor
{
	public class PaymentTransactionState
	{
		public const string Open = "O";
		public const string Successful = "S";
		public const string Error = "E";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetStates)
			{

			}

			public static (string, string)[] GetStates => new[] {
				(Open, Messages.Open), (Successful, Messages.Successful), (Error, Messages.Error)
			};
		}

		public class open : PX.Data.BQL.BqlString.Constant<open>
		{
			public open() : base(Open) {; }
		}

		public class successful : PX.Data.BQL.BqlString.Constant<successful>
		{
			public successful() : base(Successful) {; }
		}

		public class error : PX.Data.BQL.BqlString.Constant<error>
		{
			public error() : base(Error) {; }
		}
	}

}
