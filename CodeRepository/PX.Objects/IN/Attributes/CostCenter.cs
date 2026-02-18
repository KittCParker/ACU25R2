namespace PX.Objects.IN
{
	public class CostCenter
	{
		public const int FreeStock = 0;

		public class freeStock : Data.BQL.BqlInt.Constant<freeStock>
		{
			public freeStock() : base(FreeStock) {; }
		}
	}
}
