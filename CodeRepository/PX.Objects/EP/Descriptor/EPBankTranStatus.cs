using PX.Data;

namespace PX.Objects.EP
{
	public class EPBankTranStatus
	{
		public const string Posted = "R";
		public const string Pending = "P";
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base((Posted, Messages.PostedBankTran), (Pending, Messages.PendingBankTran))
			{

			}
		}

		public class pending : PX.Data.BQL.BqlString.Constant<pending>
		{
			public pending() : base(Pending) { }
		}
	}
}
