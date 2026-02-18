using PX.Data;
using PX.Objects.AP;
using PX.Objects.CA.BankStatementHelpers;
using PX.Objects.CA.BankStatementProtoHelpers;
using System;
using System.Collections.Generic;

namespace PX.Objects.CA.Utility
{
	public interface IMatchingService
	{
		IEnumerable<PXResult<CATranExt, Light.BAccount>> FindDetailMatches<T>(T graph, CABankTran aDetail, IMatchSettings aSettings, CATranExt[] aBestMatches, decimal aRelevanceTreshold) where T : PXGraph, ICABankTransactionsDataProvider;

		#region Compare Date
		decimal CompareDate(CABankTran aDetail, DateTime? tranDate, Double meanValue, Double sigma);
		decimal CompareDate(CABankTran aDetail, CATran aTran, Double meanValue, Double sigma);
		decimal CompareDate(CABankTran aDetail, CABankTranInvoiceMatch aTran, double meanValue, double sigma);
		decimal CompareDate(CABankTran aDetail, CABankTranExpenseDetailMatch aTran, double meanValue, double sigma);
		#endregion

		#region Compare RefNbr
		decimal CompareRefNbr(CABankTran aDetail, string extRefNbr, bool looseCompare, IMatchSettings matchSettings);
		decimal CompareRefNbr(CABankTran aDetail, CATran aTran, bool looseCompare, IMatchSettings matchSettings);
		decimal CompareRefNbr(CABankTran aDetail, CABankTranInvoiceMatch aTran, bool looseCompare);
		decimal CompareRefNbr(CABankTran aDetail, CABankTranExpenseDetailMatch aTran, bool looseCompare, IMatchSettings matchSettings);
		#endregion

		#region Compare Payee
		decimal ComparePayee(CABankTran aDetail, CATran aTran);
		decimal ComparePayee(CABankTran aDetail, CABankTranInvoiceMatch aTran);
		#endregion

		#region Compare Receipt amount
		decimal CompareExpenseReceiptAmount(CABankTran aDetail, decimal expenseAmount, decimal diffTreshold);
		decimal CompareExpenseReceiptAmount(CABankTran bankTran, CABankTranExpenseDetailMatch receipt, IMatchSettings settings);
		decimal CompareExpenseReceiptAmount(decimal tranAmount, decimal expenseAmount, decimal diffTreshold);
		#endregion

		#region Evaluation
		decimal EvaluateMatching(string aStr1, string aStr2, bool aCaseSensitive, bool matchEmpty = true);
		decimal EvaluateMatching(CABankTran aDetail, CATran aTran, IMatchSettings aSettings);
		decimal EvaluateMatching(CABankTran aDetail, CABankTranInvoiceMatch aTran, IMatchSettings aSettings);
		decimal EvaluateMatching(CABankTran aDetail, CABankTranExpenseDetailMatch expenseMath, IMatchSettings aSettings);
		decimal EvaluateTideMatching(string aStr1, string aStr2, bool aCaseSensitive, bool matchEmpty = true);
		decimal MatchEmptyStrings(string aStr1, string aStr2, bool matchEmpty = true);
		#endregion

		#region Match range
		Pair<DateTime, DateTime> GetDateRangeForMatch(CABankTran aDetail, IMatchSettings aSettings);
		Triplet<DateTime, DateTime, DateTime> GetInvoiceDateRangeForMatch(CABankTran aDetail, IMatchSettings aSettings);
		#endregion

		bool CheckRuleMatches(CABankTran transaction, CABankTranRule rule);
	}
}
