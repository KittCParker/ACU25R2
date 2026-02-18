using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.CA
{
	public class CABankTranOperations
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
					new string[] { All, AutoMatchPaymentsOnly },
					new string[] { Messages.All, Messages.AutoMatchOnly })
			{ }
		}

		public enum MatchingType
		{
			Manual,
			AutoMatch
		}

		public enum MatchTo
		{
			Payments,
			Invoices,
			ExpenseReceipts,
			CreateDocument
		}

		public const string All = "AA";
		public const string AutoMatchPaymentsOnly = "DP";

		public class all : BqlString.Constant<all>
		{
			public all() : base(All) { }
		}

		public class autoMatchPaymentsOnly : BqlString.Constant<autoMatchPaymentsOnly>
		{
			public autoMatchPaymentsOnly() : base(AutoMatchPaymentsOnly) { }
		}

		private static class Options
		{
			public const char All = 'A';
			public const char Payments = 'P';
			public const char Invoices = 'I';
			public const char ExpenseReceipt = 'E';
			public const char CreateDocument = 'C';
			public const char Disabled = 'D';
		}

		private static readonly Dictionary<char, MatchTo[]> AllowedMatchTo = new Dictionary<char, MatchTo[]>
			{
				{ Options.All, new MatchTo[] { MatchTo.Payments, MatchTo.Invoices, MatchTo.ExpenseReceipts, MatchTo.CreateDocument } },
				{ Options.Payments, new MatchTo[] { MatchTo.Payments } },
				{ Options.Disabled, new MatchTo[] { } },
			};

		public static class Verify
		{
			private static char GetAllowedOperationForManualMatching(CABankTran transaction) => (transaction?.AllowedOperations ?? All)[0];
			private static char GetAllowedOperationForAutoMatching(CABankTran transaction) => (transaction?.AllowedOperations ?? All)[1];

			public static bool PaymentMatchingAllowed(CABankTran transaction, MatchingType matchingType)
				=> AllowedMatchTo[matchingType == MatchingType.AutoMatch ?
					GetAllowedOperationForAutoMatching(transaction) :
					GetAllowedOperationForManualMatching(transaction)].Contains(MatchTo.Payments);

			public static bool InvoiceMatchingAllowed(CABankTran transaction, MatchingType matchingType)
				=> AllowedMatchTo[matchingType == MatchingType.AutoMatch ?
					GetAllowedOperationForAutoMatching(transaction) :
					GetAllowedOperationForManualMatching(transaction)].Contains(MatchTo.Invoices);

			public static bool ExpenseReceiptMatchingAllowed(CABankTran transaction, MatchingType matchingType)
				=> AllowedMatchTo[matchingType == MatchingType.AutoMatch ?
					GetAllowedOperationForAutoMatching(transaction) :
					GetAllowedOperationForManualMatching(transaction)].Contains(MatchTo.ExpenseReceipts);

			public static bool DocumentCreationAllowed(CABankTran transaction, MatchingType matchingType)
				=> AllowedMatchTo[matchingType == MatchingType.AutoMatch ?
					GetAllowedOperationForAutoMatching(transaction) :
					GetAllowedOperationForManualMatching(transaction)].Contains(MatchTo.CreateDocument);
		}
	}
}
