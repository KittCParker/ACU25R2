using PX.Data;
using static PX.Objects.CA.CashAccountMaint;
using System.Web.Caching;

namespace PX.Objects.CA
{
	public class PaymentMethodAccountHelper
	{
		public static void VerifyQuickBatchGenerationOnRowPersisting(PXCache sender, PaymentMethodAccount row)
		{
			if (CheckIfErrorExists<PaymentMethodAccount.aPQuickBatchGeneration>(sender, row, PXErrorLevel.Error))
			{
				return;
			}

			if (row.APQuickBatchGeneration == true && row.APAutoNextNbr != true)
			{
				sender.RaiseExceptionHandling<PaymentMethodAccount.aPQuickBatchGeneration>(row, row.APQuickBatchGeneration, new PXSetPropertyException(Messages.APSuggestNextNumberCannotBeClearedIfQuickBatchGenerationIsSelected));
				return;
			}

			var aPLastRefNbr = row.APLastRefNbr;
			if (row.APQuickBatchGeneration == true && string.IsNullOrEmpty(aPLastRefNbr))
			{
				sender.RaiseExceptionHandling<PaymentMethodAccount.aPQuickBatchGeneration>(row, row.APQuickBatchGeneration, new PXSetPropertyException(Messages.APLastReferenceNumberCannotBeEmptyIfQuickBatchGenerationSelected));
				return;
			}

			if (row.APQuickBatchGeneration == true && !CS.AutoNumberAttribute.TryToGetNextNumber(aPLastRefNbr, 1, out aPLastRefNbr))
			{
				if (CS.AutoNumberAttribute.CheckIfNumberEndsDigit(row.APLastRefNbr))
				{
					sender.RaiseExceptionHandling<PaymentMethodAccount.aPQuickBatchGeneration>(row, row.APQuickBatchGeneration, new PXSetPropertyException(Messages.APLastReferenceNumberCannotBeIncremented));
				}
				else
				{
					sender.RaiseExceptionHandling<PaymentMethodAccount.aPQuickBatchGeneration>(row, row.APQuickBatchGeneration, new PXSetPropertyException(Messages.APLastReferenceNumberMustEndWithNumber));
				}
				return;
			}
		}

		public static void APQuickBatchGenerationFieldVerifying(PXCache cache, PXFieldVerifyingEventArgs e)
		{
			if ((e.NewValue as bool?) != true)
			{
				return;
			}

			var row = (PaymentMethodAccount)e.Row;

			try
			{
				VerifyAPLastReferenceNumber<PaymentMethodAccount.aPQuickBatchGeneration>(row?.APAutoNextNbr, row?.APLastRefNbr, null);
			}
			catch(PXSetPropertyException ex)
			{
				cache.RaiseExceptionHandling<PaymentMethodAccount.aPQuickBatchGeneration>(e.Row, e.NewValue, ex);
			}
		}

		public static bool TryToVerifyAPLastReferenceNumber<TField>(bool? suggestNextNbr, string aPLastRefNbr, string cashAccountCD, out PXException error)
			where TField : IBqlField
		{
			try
			{
				VerifyAPLastReferenceNumber<TField>(suggestNextNbr, aPLastRefNbr, cashAccountCD);
				error = null;
				return true;
			}
			catch(PXSetPropertyException ex)
			{
				error = ex;
				return false;
			}
		}

		public static void VerifyAPLastReferenceNumber<TField>(bool? suggestNextNbr, string aPLastRefNbr, string cashAccountCD)
			where TField : IBqlField
		{
			var outAPLastRefNbr = aPLastRefNbr;

			var accountSet = !string.IsNullOrEmpty(cashAccountCD);

			if (suggestNextNbr != true)
			{
				throw new PXSetPropertyException<TField>(accountSet ? PXLocalizer.LocalizeFormat(Messages.APSuggestNextNumberShouldBeSelectedForCashAccount, cashAccountCD) : Messages.APSuggestNextNumberCannotBeClearedIfQuickBatchGenerationIsSelected);
			}
			if (string.IsNullOrEmpty(aPLastRefNbr))
			{
				throw new PXSetPropertyException<TField>(accountSet ? PXLocalizer.LocalizeFormat(CA.Messages.SpecifyAPLastReferenceNumber, cashAccountCD) : Messages.APLastReferenceNumberCannotBeEmptyIfQuickBatchGenerationSelected);
			}
			else if (!CS.AutoNumberAttribute.TryToGetNextNumber(aPLastRefNbr, 1, out outAPLastRefNbr))
			{
				if (CS.AutoNumberAttribute.CheckIfNumberEndsDigit(aPLastRefNbr))
				{
					throw new PXSetPropertyException<TField>(accountSet ? PXLocalizer.LocalizeFormat(CA.Messages.APLastReferenceNumberCannotBeIncrementedForCashAccount, cashAccountCD) : Messages.APLastReferenceNumberCannotBeIncremented);
				}
				else
				{
					throw new PXSetPropertyException<TField>(accountSet ? PXLocalizer.LocalizeFormat(CA.Messages.APLastReferenceNumberMustEndWithNumberForCashAccount, cashAccountCD) : Messages.APLastReferenceNumberMustEndWithNumber);
				}
			}
		}

		public static bool TryToVerifyAPLastReferenceNumber(PXGraph graph, string paymentMethodID, int? cashAccountID, out string errorMessage, int count = 1, string filterLastRefNbr = "")
		{
			try
			{
				VerifyAPLastReferenceNumber(graph, paymentMethodID, cashAccountID, count, filterLastRefNbr, true);
				errorMessage = string.Empty;
				return true;
			}
			catch(PXException e)
			{
				errorMessage = e.Message;
				return false;
			}
		}

		public static void VerifyAPLastReferenceNumber(PXGraph graph, string paymentMethodID, int? cashAccountID, int count = 1, string filterLastRefNbr = "", bool skipSuggestNextNbrCheck = false)
		{
			if(string.IsNullOrEmpty(paymentMethodID) || cashAccountID == null)
			{
				return;
			}

			var paymentMethodAccountResults = (PXResult<PaymentMethodAccount, CashAccount>)PXSelectReadonly2<PaymentMethodAccount,
					InnerJoin<CashAccount, On<PaymentMethodAccount.cashAccountID, Equal<CashAccount.cashAccountID>>>,
					Where<PaymentMethodAccount.cashAccountID, Equal<Required<PaymentMethodAccount.cashAccountID>>,
						And<PaymentMethodAccount.paymentMethodID, Equal<Required<PaymentMethodAccount.paymentMethodID>>>>>.Select(graph, cashAccountID, paymentMethodID);

			PaymentMethodAccount paymentMethodAccount = paymentMethodAccountResults;
			CashAccount cashAccount = paymentMethodAccountResults;

			bool? suggestNextNbr = paymentMethodAccount?.APAutoNextNbr;
			if (skipSuggestNextNbrCheck)
			{
				suggestNextNbr = true;
			}

			VerifyAPLastRefNbr(suggestNextNbr, string.IsNullOrEmpty(filterLastRefNbr) ? paymentMethodAccount.APLastRefNbr : filterLastRefNbr, cashAccount.CashAccountCD, count);
		}

		public static void VerifyAPLastReferenceNumberSettings(PXGraph graph, string paymentMethodID, int? cashAccountID, int count, string filterLastRefNbr)
		{
			var paymentMethodAccountResults = (PXResult<PaymentMethodAccount, CashAccount>)PXSelectReadonly2<PaymentMethodAccount,
					InnerJoin<CashAccount, On<PaymentMethodAccount.cashAccountID, Equal<CashAccount.cashAccountID>>>,
					Where<PaymentMethodAccount.cashAccountID, Equal<Required<PaymentMethodAccount.cashAccountID>>,
						And<PaymentMethodAccount.paymentMethodID, Equal<Required<PaymentMethodAccount.paymentMethodID>>>>>.Select(graph, cashAccountID, paymentMethodID);

			PaymentMethodAccount paymentMethodAccount = paymentMethodAccountResults;
			CashAccount cashAccount = paymentMethodAccountResults;

			string nextRefNbr = null;
			if (paymentMethodAccount.APAutoNextNbr != true)
			{
				nextRefNbr = filterLastRefNbr;
			}
			else
			{
				nextRefNbr = paymentMethodAccount.APLastRefNbr;
			}

			VerifyAPLastRefNbr(true, nextRefNbr, cashAccount.CashAccountCD, count);
		}

		public static void VerifyAPLastRefNbr(bool? suggestNextNbr, string aPLastRefNbr, string cashAccountCD, int count = 1)
		{
			var outAPLastRefNbr = aPLastRefNbr;

			if(suggestNextNbr != true)
			{
				throw new PXException(Messages.APSuggestNextNumberShouldBeSelectedForCashAccount, cashAccountCD);
			}
			if (string.IsNullOrEmpty(aPLastRefNbr))
			{
				throw new PXException(CA.Messages.SpecifyAPLastReferenceNumber, cashAccountCD);
			}
			else if (!CS.AutoNumberAttribute.TryToGetNextNumber(aPLastRefNbr, count, out outAPLastRefNbr))
			{
				if (CS.AutoNumberAttribute.CheckIfNumberEndsDigit(aPLastRefNbr))
				{
					throw new PXException(CA.Messages.APLastReferenceNumberCannotBeIncrementedForCashAccount, cashAccountCD);
				}
				else
				{
					throw new PXException(CA.Messages.APLastReferenceNumberMustEndWithNumberForCashAccount, cashAccountCD);
				}
			}
		}

		public static bool CheckIfErrorExists<TField>(PXCache cache, PaymentMethodAccount paymentMethodAccount, PXErrorLevel expectedErrorLevel)
			where TField : IBqlField
		{
			var errorSet = PXUIFieldAttribute.GetErrorWithLevel<TField>(cache, paymentMethodAccount);
			return errorSet.errorLevel > expectedErrorLevel;
		}

		public static void VerifyAPAutoNextNbr(PXCache cache, PaymentMethodAccount paymentMethodAccount, PaymentMethod paymentMethod)
		{
			if(CheckIfErrorExists<PaymentMethodAccount.aPAutoNextNbr>(cache, paymentMethodAccount, PXErrorLevel.Warning))
			{
				return;
			}

			PXException exception = null;

			if (paymentMethodAccount.APAutoNextNbr != true && paymentMethod?.APAdditionalProcessing == CA.PaymentMethod.aPAdditionalProcessing.CreateBatchPayment)
			{
				exception = new PXSetPropertyException<PaymentMethodAccount.aPAutoNextNbr>(Messages.APSuggestNextNumberShouldBeSelected, PXErrorLevel.Warning);
			}
			var error = PXUIFieldAttribute.GetError<PaymentMethodAccount.aPAutoNextNbr>(cache, paymentMethodAccount);
			
			if (exception != null)
				cache.RaiseExceptionHandling<PaymentMethodAccount.aPAutoNextNbr>(paymentMethodAccount, paymentMethodAccount.APAutoNextNbr, exception);
			else if(error == PXLocalizer.Localize(Messages.APSuggestNextNumberShouldBeSelected))
				cache.RaiseExceptionHandling<PaymentMethodAccount.aPAutoNextNbr>(paymentMethodAccount, paymentMethodAccount.APAutoNextNbr, null);
		}
	}
}
