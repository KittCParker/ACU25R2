using PX.Data;

namespace PX.Objects.CA
{
	public class CABankFeedStatementPeriod
	{
		public const string Month = "M";
		public const string Week = "W";
		public const string Day = "D";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base((Month, Messages.Month), (Week, Messages.Week),
				(Day, Messages.Day))
			{

			}
		}
	}
}
