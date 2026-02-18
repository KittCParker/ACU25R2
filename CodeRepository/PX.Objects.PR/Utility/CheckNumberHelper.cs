using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CA;
using PX.Objects.CS;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace PX.Objects.PR.Utility
{
	public class CheckNumberHelper
	{
		public static ValidationResult TryValidateNextCheckNumber(PXGraph graph, string paymentMethodID, int? cashAccountID, string filterNextCheckNbr, int rowSelected = 1)
		{
			try
			{
				ValidateNextCheckNumber(graph, paymentMethodID, cashAccountID, filterNextCheckNbr, rowSelected);
				return new ValidationResult { Success = true };
			}
			catch (PXException e)
			{
				return new ValidationResult { Success = false, Message = e.Message };
			}
		}

		public static void ValidateNextCheckNumber(PXGraph graph, string paymentMethodID, int? cashAccountID, string filterNextCheckNbr, int rowSelected = 1)
		{
			if (string.IsNullOrEmpty(paymentMethodID) || cashAccountID == null)
			{
				return;
			}

			var paymentMethodAccountResults = (PXResult<PaymentMethodAccount, CashAccount>)PXSelectReadonly2<PaymentMethodAccount,
					InnerJoin<CashAccount, On<PaymentMethodAccount.cashAccountID, Equal<CashAccount.cashAccountID>>>,
					Where<PaymentMethodAccount.cashAccountID, Equal<Required<PaymentMethodAccount.cashAccountID>>,
						And<PaymentMethodAccount.paymentMethodID, Equal<Required<PaymentMethodAccount.paymentMethodID>>>>>.Select(graph, cashAccountID, paymentMethodID);

			PaymentMethodAccount paymentMethodAccount = paymentMethodAccountResults;

			string lastNextCheckNumber = string.IsNullOrEmpty(filterNextCheckNbr) ? paymentMethodAccount.APLastRefNbr : filterNextCheckNbr;

			VerifyNextCheckNbrValidity(graph, paymentMethodID, cashAccountID, lastNextCheckNumber, rowSelected);
		}

		public static void VerifyNextCheckNbrValidity(PXGraph graph, string paymentMethodID, int? cashAccountID, string lastNextCheckNbr, int rowSelected = 1)
		{
			if (string.IsNullOrEmpty(lastNextCheckNbr))
			{
				throw new PXException(Messages.RequiredCheckNumber);
			}

			if (!AutoNumberAttribute.CheckIfNumberEndsDigit(lastNextCheckNbr))
			{
				throw new PXException(Messages.NextCheckNumberMustEndWithNumber);
			}

			// Check for number overflow and throw an exception if incrementation fails
			if (!AutoNumberAttribute.TryToGetNextNumber(lastNextCheckNbr, rowSelected, out _))
			{
				throw new PXException(Messages.NextCheckNumberCannotBeIncremented);
			}

			VerifyNextNumberDuplication(graph, paymentMethodID, cashAccountID, lastNextCheckNbr, rowSelected);
		}

		public static void VerifyNextNumberDuplication(PXGraph graph, string paymentMethodID, int? cashAccountID, string startingCheckNbr, int rowSelected)
		{
			for (int i = 0; i < rowSelected; i++)
			{
				string selectedCheckNbr = IncrementString(startingCheckNbr, i);

				var result = SelectFrom<PRPayment>
				.Where<PRPayment.cashAccountID.IsEqual<P.AsInt>
					.And<PRPayment.paymentMethodID.IsEqual<P.AsString>
					.And<PRPayment.extRefNbr.IsEqual<P.AsString>
					.And<PRPayment.paymentBatchNbr.IsNotNull>>>>.View
				.Select(graph, cashAccountID, paymentMethodID, selectedCheckNbr);

				if (result.Any())
				{
					throw new PXException(Messages.ConflictWithExistingCheckNumber, selectedCheckNbr);
				}
			}
		}

		public static string IncrementString(string input, int incrementBy)
		{
			if (string.IsNullOrWhiteSpace(input))
			{
				throw new ArgumentException(Messages.InputCannotBeNull);
			}

			// Find the last sequence of digits in the string
			Match match = Regex.Match(input, @"\d+$");

			if (!match.Success)
			{
				throw new ArgumentException(Messages.InputMustContainNumber);
			}

			// Extract numeric part
			string numberPart = match.Value;
			int numberLength = numberPart.Length;

			// Try to parse it as an integer and increment
			if (!int.TryParse(numberPart, out int number))
			{
				throw new ArgumentException(Messages.NumericPartCannotBeParsedAsInt);
			}

			number += incrementBy;

			// Rebuild the incremented number with leading zeros if necessary
			string incrementedNumberPart = number.ToString().PadLeft(numberLength, '0');

			// Replace the old number with the incremented one
			string result = input.Substring(0, match.Index) + incrementedNumberPart;

			return result;
		}
	}
}
