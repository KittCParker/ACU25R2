using PX.Data;

namespace PX.Objects.CA
{
	public class CABankFeedFileAmountFormat
	{
		public const string SameColumn = "S";
		public const string DifferentColumns = "D";
		public const string DependsOnParameter = "P";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetTypes)
			{

			}

			public static (string, string)[] GetTypes => new[] {
				(SameColumn, Messages.AmountInSameColumn),
				(DifferentColumns, Messages.AmountInDifferentColumns),
				(DependsOnParameter, Messages.AmountDependsOnParameter)
			};
		}
	}
}
