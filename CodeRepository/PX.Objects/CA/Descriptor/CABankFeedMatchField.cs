using PX.Data;

namespace PX.Objects.CA
{
	public static class CABankFeedMatchField
	{
		public enum SetOfValues
		{
			CorporateCard,
			ExpenseReceipts,
			ExpenseFileReceipts
		}

		public enum ValueOrLabel
		{
			Value,
			Label
		}


		private readonly static (string, string)[] defaultCorporateCardFilters = new[] {
			(Empty, EmptyLabel),
			(AccountOwner, Messages.AccountOwner),
			(Name, Messages.Name)
		};

		private readonly static (string, string)[] defaultExpenseReceiptsFilters = new[] {
			(Category, Messages.Category),
			(Name, Messages.Name),
		};

		public const string Empty = "N";
		public const string AccountOwner = "O";
		public const string Category = "C";
		public const string Name = "A";
		public const string CheckNumber = "C";
		public const string Memo = "M";
		public const string PartnerAccountId = "P";
		public const string UserDesc = "U";
		public const string CardNumber = "R";
		public const string PayerName = "Y";
		public const string EmptyLabel = " ";

		public static (string,string)[] AllowedList(SetOfValues setOfValues)
		{
			(string, string)[] ret = new (string, string)[0];
			if (setOfValues == SetOfValues.CorporateCard)
			{
				ret = defaultCorporateCardFilters;
			}
			else if (setOfValues == SetOfValues.ExpenseReceipts)
			{
				ret = defaultExpenseReceiptsFilters;
			}

			return ret;
		}

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute(SetOfValues setOfValues)
				: base(AllowedList(setOfValues))
			{

			}
		}
	}
}
