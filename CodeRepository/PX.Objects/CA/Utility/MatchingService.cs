using PX.Data;
using PX.Objects.AP;
using PX.Objects.CA.BankStatementHelpers;
using PX.Objects.CA.BankStatementProtoHelpers;
using PX.Objects.GL;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PX.Objects.CA.Utility
{
	public class MatchingService : IMatchingService
	{
		public virtual IEnumerable<PXResult<CATranExt, Light.BAccount>> FindDetailMatches<T>(T graph, CABankTran aDetail, IMatchSettings aSettings, CATranExt[] aBestMatches, decimal aRelevanceTreshold)
			where T : PXGraph, ICABankTransactionsDataProvider
		{
			var matchList = new List<PXResult<CATranExt, Light.BAccount>>();
			bool hasBaccount = aDetail.PayeeBAccountID.HasValue;
			bool hasLocation = aDetail.PayeeLocationID.HasValue;
			if (!aDetail.TranEntryDate.HasValue && !aDetail.TranDate.HasValue) return matchList;
			Pair<DateTime, DateTime> tranDateRange = GetDateRangeForMatch(aDetail, aSettings);
			CashAccount cashAcct = graph.GetCashAccount(aDetail.CashAccountID);
			CASetup setup = PXSelect<CASetup>.Select(graph);
			string curyID = cashAcct.CuryID;
			CATranExt bestMatch = null;
			int bestMatchesNumber = aBestMatches != null ? aBestMatches.Length : 0;

			if (cashAcct.MatchToBatch == true && cashAcct.ClearingAccount != true)
			{
				bestMatch = MatchToBatch(graph, aDetail, aSettings, aRelevanceTreshold, aBestMatches, matchList, tranDateRange, curyID, bestMatch, bestMatchesNumber, setup.AllowMatchingToUnreleasedBatch ?? false);
			}
			bool bestMatchOnly = aBestMatches != null;
			foreach (PXResult<CATranExt, Light.BAccount, CATran2, CABankTranMatch2, CABatchDetailOrigDocAggregate> iRes in graph.SearchForMatchingTransactions(aDetail, aSettings, tranDateRange, curyID, bestMatchOnly))
			{
				CATranExt iTran = iRes;
				CABatchDetail batchDetail = iRes;
				if (cashAcct.MatchToBatch == true && batchDetail != null && batchDetail.BatchNbr != null)//exclude transaction included to the batch
				{
					if (!graph.SkipSearchForMatchesInCABatch(iTran, batchDetail.BatchNbr))
					{
						PXResultset<CABatchDetailOrigDocAggregate> matches = graph.SearchForMatchesInCABatches(aDetail.TranType, batchDetail.BatchNbr);
						if (matches == null || matches.Count < 1)//if there is no already matched transaction in that batch
						{
							continue;
						}
					}
				}
				Light.BAccount iPayee = iRes;
				iTran.ReferenceName = iPayee.AcctName;
				//Check updated in cache
				bool matched = false;

				CABankTranMatch match = (CABankTranMatch2)iRes;//existing match to CATran
				match = CheckMatchInCache(graph.Caches[typeof(CABankTranMatch)], iTran, match);
				if (match == null || match.TranID == null)
				{
					match = (CABankTranMatch)iRes;//existing match to batch
					match = CheckBatchMatchInCache(graph.Caches[typeof(CABankTranMatch)], batchDetail, match);
				}
				if (match != null && match.TranID != null)
				{
					if (match.TranID != aDetail.TranID)
					{
						continue;
					}
					matched = true;
				}
				iTran.MatchRelevance = EvaluateMatching(aDetail, iTran, aSettings);
				iTran.IsMatched = matched;
				if (iTran.IsMatched == false && iTran.MatchRelevance < aRelevanceTreshold)
					continue;

				if (bestMatchesNumber > 0)
				{
					for (int i = 0; i < bestMatchesNumber; i++)
					{
						if ((aBestMatches[i] == null || aBestMatches[i].MatchRelevance < iTran.MatchRelevance))
						{
							for (int j = bestMatchesNumber - 1; j > i; j--)
							{
								aBestMatches[j] = aBestMatches[j - 1];
							}
							aBestMatches[i] = iTran;
							break;
						}
					}
				}
				else
				{
					if (bestMatch == null || bestMatch.MatchRelevance < iTran.MatchRelevance)
					{
						bestMatch = iTran;
					}
				}

				iTran.IsBestMatch = false;
				iTran.Status = graph.GetStatus(iTran);
				matchList.Add(new PXResult<CATranExt, Light.BAccount>(iTran, iPayee));
			}
			if (aDetail.DocumentMatched == true)
			{ //adding matched transactions if they fell out of filters
				foreach (PXResult<CABankTranMatch, CATranExt, Light.BAccount> matches in PXSelectJoin<CABankTranMatch,
					LeftJoin<CATranExt, On<CABankTranMatch.cATranID, Equal<CATranExt.tranID>>,
					LeftJoin<Light.BAccount, On<Light.BAccount.bAccountID, Equal<CATranExt.referenceID>>>>,
					Where<CABankTranMatch.tranID, Equal<Required<CABankTranMatch.tranID>>>>.Select(graph, aDetail.TranID))
				{
					CATranExt matchedTran = matches;
					CABankTranMatch match = matches;
					Light.BAccount bAccount = matches;
					if (matchedTran != null && matchedTran.TranID != null)
					{
						if (matchList.Find((PXResult<CATranExt, Light.BAccount> result) => { CATranExt tran = result; return tran.TranID == matchedTran.TranID; }) == null)
						{
							matchedTran.MatchRelevance = EvaluateMatching(aDetail, matchedTran, aSettings);
							matchedTran.IsMatched = true;
							matchedTran.Status = graph.GetStatus(matchedTran);
							matchList.Add(new PXResult<CATranExt, Light.BAccount>(matchedTran, bAccount));
						}
					}
					else if (match.DocModule == BatchModule.AP && match.DocType == CATranType.CABatch)
					{
						CABatch batch = PXSelect<CABatch, Where<CABatch.batchNbr, Equal<Required<CABatch.batchNbr>>>>.Select(graph, match.DocRefNbr);
						if (batch != null && batch.BatchNbr != null)
						{
							if (matchList.Find((PXResult<CATranExt, Light.BAccount> result) =>
							{
								CATranExt tran = result;
								return tran.OrigModule == BatchModule.AP && tran.OrigRefNbr == batch.BatchNbr && tran.OrigTranType == CATranType.CABatch;
							}) == null)
							{
								matchedTran = new CATranExt();
								batch.CopyTo(matchedTran);
								matchedTran.MatchRelevance = EvaluateMatching(aDetail, matchedTran, aSettings);
								matchedTran.IsMatched = true;
								matchedTran.Status = graph.GetStatus(matchedTran);
								matchList.Add(new PXResult<CATranExt, Light.BAccount>(matchedTran, bAccount));
							}
						}
					}
				}
			}
			if (bestMatchesNumber > 0)
				bestMatch = aBestMatches[0];
			if (bestMatch != null)
			{
				bestMatch.IsBestMatch = true;
			}
			aDetail.CountMatches = matchList.Count;
			return matchList;
		}

		public virtual CATranExt MatchToBatch<T>(T graph, CABankTran aDetail, IMatchSettings aSettings, decimal aRelevanceTreshold, CATranExt[] aBestMatches, List<PXResult<CATranExt, Light.BAccount>> matchList, Pair<DateTime, DateTime> tranDateRange, string curyID, CATranExt bestMatch, int bestMatchesNumber, bool allowUnreleased)
	where T : PXGraph, ICABankTransactionsDataProvider
		{
			List<CABatchWithBaccount> batches = new List<CABatchWithBaccount>();
			bool matchFound = false;
			bool referenceNotEqual = false;
			foreach (PXResult<CABatch, CABatchDetail, Light.APPayment, Light.BAccount, CABankTranMatch> iRes in graph.SearchForMatchingCABatches(aDetail, aSettings, tranDateRange, curyID, allowUnreleased))
			{
				CABankTranMatch existingMatch = iRes;
				CABatch batch = iRes;
				Light.APPayment payment = iRes;
				Light.BAccount bAccount = iRes;
				if (batches.Count == 0 || batches[batches.Count - 1].Batch.BatchNbr != batch.BatchNbr)
				{
					if (batches.Count > 0)
					{
						if (referenceNotEqual)
						{
							batches[batches.Count - 1].BaccountID = null;
						}
						if (matchFound)
						{
							batches.RemoveAt(batches.Count - 1);
						}
					}
					matchFound = false;
					referenceNotEqual = false;
					batches.Add(new CABatchWithBaccount() { Batch = batch, BaccountID = payment.VendorID, BAccount = bAccount });

				}
				if (existingMatch != null && existingMatch.TranID.HasValue)
				{
					matchFound = true;
				}
				if (batches.Count == 0 || batches[batches.Count - 1].BaccountID != payment.VendorID)
				{
					referenceNotEqual = true;
				}
			}
			if (batches.Count > 0)
			{
				if (referenceNotEqual)
				{
					batches[batches.Count - 1].BaccountID = null;
				}
				if (matchFound)
				{
					batches.RemoveAt(batches.Count - 1);
				}
			}
			foreach (CABatchWithBaccount batch in batches)
			{
				CATranExt iTran = new CATranExt();
				batch.Batch.CopyTo(iTran);
				iTran.ReferenceID = batch.BaccountID;

				if (graph.SkipSearchForMatchesInCABatch(iTran, batch.Batch.BatchNbr))
				{
					continue;
				}

				//Check updated in cache
				bool matched = false;
				var matchedRows = graph.SearchForTranMatchForCABatch(batch.Batch.BatchNbr);
				if (matchedRows.Count != 0)
				{
					CABankTranMatch match = matchedRows;
					if (match.TranID != aDetail.TranID)
					{
						continue;
					}
					matched = true;
				}
				iTran.MatchRelevance = EvaluateMatching(aDetail, iTran, aSettings);
				iTran.IsMatched = matched;
				if (iTran.IsMatched == false && iTran.MatchRelevance < aRelevanceTreshold)
					continue;

				if (bestMatchesNumber > 0)
				{
					for (int i = 0; i < bestMatchesNumber; i++)
					{
						if ((aBestMatches[i] == null || aBestMatches[i].MatchRelevance < iTran.MatchRelevance))
						{
							for (int j = bestMatchesNumber - 1; j > i; j--)
							{
								aBestMatches[j] = aBestMatches[j - 1];
							}
							aBestMatches[i] = iTran;
							break;
						}
					}
				}
				else
				{
					if (bestMatch == null || bestMatch.MatchRelevance < iTran.MatchRelevance)
					{
						bestMatch = iTran;
					}
				}

				iTran.IsBestMatch = false;
				matchList.Add(new PXResult<CATranExt, Light.BAccount>(iTran, batch.BAccount));
			}
			return bestMatch;
		}

		private CABankTranMatch CheckMatchInCache(PXCache cache, CATranExt catran, CABankTranMatch match)
		{
			if (match != null && match.TranID != null)
			{
				var status = cache.GetStatus(match);
				if (status == PXEntryStatus.Deleted || (status == PXEntryStatus.Updated && ((CABankTranMatch)cache.Locate(match)).CATranID != catran.TranID))
					match = null;
			}
			if (match == null || match.TranID == null)
			{
				foreach (CABankTranMatch insertedMatch in cache.Inserted)
				{
					if (insertedMatch.CATranID == catran.TranID)
					{
						return insertedMatch;
					}
				}
				foreach (CABankTranMatch insertedMatch in cache.Updated)
				{
					if (insertedMatch.CATranID == catran.TranID)
					{
						return insertedMatch;
					}
				}
			}
			return match;
		}

		private CABankTranMatch CheckBatchMatchInCache(PXCache cache, CABatchDetail detail, CABankTranMatch match)
		{
			if (match != null && match.TranID != null)
			{
				var status = cache.GetStatus(match);
				if (status == PXEntryStatus.Deleted)
					match = null;
				else if (status == PXEntryStatus.Updated)
				{
					CABankTranMatch updatedMatch = (CABankTranMatch)cache.Locate(match);
					if (updatedMatch.DocRefNbr != match.DocRefNbr || updatedMatch.DocType != match.DocType || updatedMatch.DocModule != match.DocModule)
						match = null;
				}
			}
			if ((match == null || match.TranID == null) && detail != null && detail.BatchNbr != null)
			{
				foreach (CABankTranMatch insertedMatch in cache.Inserted)
				{
					if (insertedMatch.DocRefNbr == detail.BatchNbr && insertedMatch.DocType == CATranType.CABatch && insertedMatch.DocModule == BatchModule.AP)
					{
						return insertedMatch;
					}
				}
				foreach (CABankTranMatch insertedMatch in cache.Updated)
				{
					if (insertedMatch.DocRefNbr == detail.BatchNbr && insertedMatch.DocType == CATranType.CABatch && insertedMatch.DocModule == BatchModule.AP)
					{
						return insertedMatch;
					}
				}
			}
			return match;
		}

		public virtual bool CheckRuleMatches(CABankTran transaction, CABankTranRule rule)
		{
			if (rule.BankDrCr != transaction.DrCr)
				return false;

			bool match = true;

			decimal tranAmout = Math.Abs(transaction.CuryTranAmt ?? 0.0m);
			switch (rule.AmountMatchingMode)
			{
				case MatchingMode.Equal:
					match &= tranAmout == rule.CuryTranAmt;
					break;
				case MatchingMode.Between:
					match &= rule.CuryTranAmt <= tranAmout && tranAmout <= rule.MaxCuryTranAmt;
					break;
			}

			if (rule.BankTranCashAccountID != null && match)
			{
				match &= transaction.CashAccountID == rule.BankTranCashAccountID;
			}

			if (rule.TranCuryID != null && match)
			{
				match &= (transaction.CuryID ?? "").Trim() == rule.TranCuryID.Trim();
			}

			if (String.IsNullOrWhiteSpace(rule.TranCode) == false && match)
			{
				match &= String.Equals(transaction.TranCode ?? "", rule.TranCode, StringComparison.CurrentCultureIgnoreCase);
			}

			if (String.IsNullOrEmpty(rule.BankTranDescription) == false && match)
			{
				match &= rule.Regex.IsMatch(transaction.TranDesc ?? "");
			}

			if (String.IsNullOrEmpty(rule.PayeeName) == false && match)
			{
				match &= GetRegexPayeeName(rule).IsMatch(transaction.PayeeName ?? "");
			}
			return match;
		}

		private Regex GetRegexPayeeName(CABankTranRule rule)
		{
			var escaped = Regex.Escape(rule.PayeeName ?? "");
			var PatternPayeeName = rule.UsePayeeNameWildcards == true ?
								"^" + escaped.Replace("\\*", ".*").Replace("\\?", ".") + "$"
								: escaped;
			return new Regex(PatternPayeeName,
				rule.MatchDescriptionCase == true ? new RegexOptions() : RegexOptions.IgnoreCase);
		}

		#region Compare Date
		public virtual decimal CompareDate(CABankTran aDetail, DateTime? tranDate, Double meanValue, Double sigma)
		{
			if (tranDate == null) return 0m;

			TimeSpan diff1 = (aDetail.TranDate.Value - tranDate.Value);
			TimeSpan diff2 = aDetail.TranEntryDate.HasValue ? (aDetail.TranEntryDate.Value - tranDate.Value) : diff1;
			TimeSpan diff = diff1.Duration() < diff2.Duration() ? diff1 : diff2;
			Double sigma2 = (sigma * sigma);
			if (sigma2 < 1.0)
			{
				sigma2 = 0.25; //Corresponds to 0.5 day
			}
			decimal res = (decimal)Math.Exp(-(Math.Pow(diff.TotalDays - meanValue, 2.0) / (2 * sigma2))); //Normal Distribution 
			return res > 0 ? res : 0.0m;
		}

		public virtual decimal CompareDate(CABankTran aDetail, CATran aTran, Double meanValue, Double sigma)
		{
			return CompareDate(aDetail, aTran.TranDate, meanValue, sigma);
		}

		public virtual decimal CompareDate(CABankTran aDetail, CABankTranInvoiceMatch aTran, double meanValue, double sigma)
		{
			DateTime? comparedDate = (aTran?.DiscDate >= aDetail.TranDate.Value) ? aTran?.DiscDate : aTran?.DueDate;
			return CompareDate(aDetail, comparedDate, meanValue, sigma);
		}

		public virtual decimal CompareDate(CABankTran aDetail, CABankTranExpenseDetailMatch aTran, double meanValue, double sigma)
		{
			return CompareDate(aDetail, aTran.DocDate, meanValue, sigma);
		}
		#endregion

		#region Compare RefNbr
		public virtual decimal CompareRefNbr(CABankTran aDetail, string extRefNbr, bool looseCompare, IMatchSettings matchSettings)
		{
			if (looseCompare)
				return EvaluateMatching(aDetail.ExtRefNbr, extRefNbr, false, matchSettings.EmptyRefNbrMatching ?? true);
			else
				return EvaluateTideMatching(aDetail.ExtRefNbr, extRefNbr, false, matchSettings.EmptyRefNbrMatching ?? true);
		}

		public virtual decimal CompareRefNbr(CABankTran aDetail, CATran aTran, bool looseCompare, IMatchSettings matchSettings)
		{
			return CompareRefNbr(aDetail, aTran.ExtRefNbr, looseCompare, matchSettings);
		}

		public virtual decimal CompareRefNbr(CABankTran aDetail, CABankTranInvoiceMatch aTran, bool looseCompare)
		{
			decimal relevance1 = Decimal.Zero;
			decimal relevance2 = Decimal.Zero;
			if (looseCompare)
			{
				relevance1 = String.IsNullOrEmpty(aDetail.InvoiceInfo) && String.IsNullOrEmpty(aTran.ExtRefNbr) ? Decimal.Zero : EvaluateMatching(aDetail.InvoiceInfo, aTran.ExtRefNbr, false);
				relevance2 = String.IsNullOrEmpty(aDetail.InvoiceInfo) && String.IsNullOrEmpty(aTran.OrigRefNbr) ? Decimal.Zero : EvaluateMatching(aDetail.InvoiceInfo, aTran.OrigRefNbr, false);
			}
			else
			{
				relevance1 = String.IsNullOrEmpty(aDetail.InvoiceInfo) && String.IsNullOrEmpty(aTran.ExtRefNbr) ? Decimal.Zero : EvaluateTideMatching(aDetail.InvoiceInfo, aTran.ExtRefNbr, false);
				relevance2 = String.IsNullOrEmpty(aDetail.InvoiceInfo) && String.IsNullOrEmpty(aTran.OrigRefNbr) ? Decimal.Zero : EvaluateTideMatching(aDetail.InvoiceInfo, aTran.OrigRefNbr, false);
			}
			return (relevance1 > relevance2 ? relevance1 : relevance2);
		}

		public virtual decimal CompareRefNbr(CABankTran aDetail, CABankTranExpenseDetailMatch aTran, bool looseCompare, IMatchSettings matchSettings)
		{
			return CompareRefNbr(aDetail, aTran.ExtRefNbr, looseCompare, matchSettings);
		}
		#endregion

		#region Compare Payee
		public virtual decimal ComparePayee(CABankTran aDetail, CATran aTran)
		{
			return EvaluateMatching(aDetail.PayeeName, aTran.ReferenceName, false);
		}

		public virtual decimal ComparePayee(CABankTran aDetail, CABankTranInvoiceMatch aTran)
		{
			return EvaluateMatching(aDetail.PayeeName, aTran.ReferenceName, false);
		}
		#endregion

		#region Compare Receipt amount
		public virtual decimal CompareExpenseReceiptAmount(CABankTran aDetail, decimal expenseAmount, decimal diffTreshold)
		{
			return CompareExpenseReceiptAmount(-aDetail.CuryTranAmt.GetValueOrDefault(), expenseAmount, diffTreshold);
		}

		public virtual decimal CompareExpenseReceiptAmount(CABankTran bankTran, CABankTranExpenseDetailMatch receipt, IMatchSettings settings)
		{
			return CompareExpenseReceiptAmount(bankTran, receipt.CuryDocAmt.GetValueOrDefault(), settings.CuryDiffThreshold.GetValueOrDefault());
		}

		public virtual decimal CompareExpenseReceiptAmount(decimal tranAmount, decimal expenseAmount, decimal diffTreshold)
		{
			double diff = Convert.ToDouble(tranAmount - expenseAmount);

			double sigma = Convert.ToDouble(diffTreshold * tranAmount) / 100;

			if (sigma == 0)
				return 0m;

			decimal res = (decimal)Math.Exp(-(diff * diff / (2 * sigma * sigma))); //Normal Distribution 

			return res > 0 ? res : 0.0m;
		}
		#endregion

		#region Evaluation
		public virtual decimal EvaluateMatching(string aStr1, string aStr2, bool aCaseSensitive, bool matchEmpty = true)
		{
			decimal result = Decimal.Zero;
			if (String.IsNullOrEmpty(aStr1) || String.IsNullOrEmpty(aStr2))
			{
				return MatchEmptyStrings(aStr1, aStr2, matchEmpty);
			}
			string str1 = aStr1.Trim();
			string str2 = aStr2.Trim();
			int length = str1.Length > str2.Length ? str1.Length : str2.Length;
			if (length == 0) return Decimal.One;
			Decimal charWeight = Decimal.One / (decimal)length;
			Decimal total = Decimal.Zero;
			for (int i = 0; i < length; i++)
			{
				if (i < str1.Length && i < str2.Length)
				{
					bool match = (aCaseSensitive) ? (str2[i].CompareTo(str1[i]) == 0) : (Char.ToLower(str2[i]).CompareTo(Char.ToLower(str1[i])) == 0);
					if (match)
						result += charWeight;
				}
				total += charWeight;
			}
			//Compencate rounding
			if (result > Decimal.Zero && total != Decimal.One)
			{
				result += (Decimal.One - total);
			}
			return result;
		}

		public virtual decimal EvaluateMatching(CABankTran aDetail, CATran aTran, IMatchSettings aSettings)
		{
			decimal relevance = Decimal.Zero;
			decimal[] weights = { 0.1m, 0.7m, 0.2m };
			double sigma = 50.0;
			double meanValue = -7.0;
			if (aSettings != null)
			{
				if (aSettings.DateCompareWeight.HasValue && aSettings.RefNbrCompareWeight.HasValue && aSettings.PayeeCompareWeight.HasValue)
				{
					Decimal totalWeight = (aSettings.DateCompareWeight.Value + aSettings.RefNbrCompareWeight.Value + aSettings.PayeeCompareWeight.Value);
					if (totalWeight != Decimal.Zero)
					{
						weights[0] = aSettings.DateCompareWeight.Value / totalWeight;
						weights[1] = aSettings.RefNbrCompareWeight.Value / totalWeight;
						weights[2] = aSettings.PayeeCompareWeight.Value / totalWeight;
					}
				}
				if (aSettings.DateMeanOffset.HasValue)
					meanValue = (double)aSettings.DateMeanOffset.Value;
				if (aSettings.DateSigma.HasValue)
					sigma = (double)aSettings.DateSigma.Value;
			}
			bool looseCompare = false;
			relevance += CompareDate(aDetail, aTran, meanValue, sigma) * weights[0];
			relevance += CompareRefNbr(aDetail, aTran, looseCompare, aSettings) * weights[1];
			relevance += ComparePayee(aDetail, aTran) * weights[2];
			return relevance;
		}

		public virtual decimal EvaluateMatching(CABankTran aDetail, CABankTranInvoiceMatch aTran, IMatchSettings aSettings)
		{
			decimal relevance = Decimal.Zero;
			decimal[] weights = { 0.1m, 0.7m, 0.2m };
			double sigma = 50.0;
			double meanValue = -7.0;
			if (aSettings != null)
			{
				if (aSettings.InvoiceDateCompareWeight.HasValue && aSettings.InvoiceRefNbrCompareWeight.HasValue && aSettings.InvoicePayeeCompareWeight.HasValue)
				{
					Decimal totalWeight = (aSettings.InvoiceDateCompareWeight.Value +
										aSettings.InvoiceRefNbrCompareWeight.Value + aSettings.InvoicePayeeCompareWeight.Value);
					if (totalWeight != Decimal.Zero)
					{
						weights[0] = aSettings.InvoiceDateCompareWeight.Value / totalWeight;
						weights[1] = aSettings.InvoiceRefNbrCompareWeight.Value / totalWeight;
						weights[2] = aSettings.InvoicePayeeCompareWeight.Value / totalWeight;
					}
				}
				if (aSettings.AveragePaymentDelay.HasValue)
					meanValue = (double)aSettings.AveragePaymentDelay.Value;
				if (aSettings.InvoiceDateSigma.HasValue)
					sigma = (double)aSettings.InvoiceDateSigma.Value;
			}
			bool looseCompare = false;
			relevance += CompareDate(aDetail, aTran, meanValue, sigma) * weights[0];
			relevance += CompareRefNbr(aDetail, aTran, looseCompare) * weights[1];
			relevance += ComparePayee(aDetail, aTran) * weights[2];
			return relevance;
		}

		public virtual decimal EvaluateMatching(CABankTran aDetail, CABankTranExpenseDetailMatch expenseMath, IMatchSettings aSettings)
		{
			decimal relevance = Decimal.Zero;
			decimal[] weights = { 0.2m, 0.7m, 0.1m };
			double dateSigma = 50.0;
			double dateMeanValue = -7.0;
			if (aSettings != null)
			{
				if (aSettings.DateCompareWeight.HasValue && aSettings.RefNbrCompareWeight.HasValue && aSettings.AmountWeight.HasValue)
				{
					Decimal totalWeight = (aSettings.DateCompareWeight.Value + aSettings.RefNbrCompareWeight.Value + aSettings.AmountWeight.Value);
					if (totalWeight != Decimal.Zero)
					{
						weights[0] = aSettings.DateCompareWeight.Value / totalWeight;
						weights[1] = aSettings.RefNbrCompareWeight.Value / totalWeight;
						weights[2] = aSettings.AmountWeight.Value / totalWeight;
					}
				}

				if (aSettings.DateMeanOffset.HasValue)
					dateMeanValue = (double)aSettings.DateMeanOffset.Value;
				if (aSettings.DateSigma.HasValue)
					dateSigma = (double)aSettings.DateSigma.Value;
			}
			bool looseCompare = false;

			relevance += CompareDate(aDetail, expenseMath, dateMeanValue, dateSigma) * weights[0];
			relevance += CompareRefNbr(aDetail, expenseMath, looseCompare, aSettings) * weights[1];
			relevance += CompareExpenseReceiptAmount(aDetail, expenseMath, aSettings) * weights[2];

			return relevance;
		}

		public virtual decimal EvaluateTideMatching(string aStr1, string aStr2, bool aCaseSensitive, bool matchEmpty = true)
		{
			decimal result = Decimal.One;
			const int maxDiffCount = 3;
			decimal[] distr = { Decimal.One, 0.5m, 0.25m, 0.05m };
			if (String.IsNullOrEmpty(aStr1) || String.IsNullOrEmpty(aStr2))
			{
				return MatchEmptyStrings(aStr1, aStr2, matchEmpty);
			}

			string str1 = aStr1.Trim();
			string str2 = aStr2.Trim();

			long strAsInt1, strAsInt2;
			if (Int64.TryParse(str1, out strAsInt1) && Int64.TryParse(str2, out strAsInt2))
			{
				return (strAsInt1 == strAsInt2 ? Decimal.One : Decimal.Zero);
			}

			int length = Math.Max(str1.Length, str2.Length);
			if (length == 0) return Decimal.One;
			int diff = Math.Abs(str1.Length - str2.Length);
			if (diff > maxDiffCount) return Decimal.Zero;
			int differentCount = 0;
			for (int i = 0; i < length; i++)
			{
				if (i < str1.Length && i < str2.Length)
				{
					bool match = (aCaseSensitive) ? (str2[i].CompareTo(str1[i]) == 0) : (Char.ToLower(str2[i]).CompareTo(Char.ToLower(str1[i])) == 0);
					if (!match)
						differentCount++;
				}
				else
				{
					differentCount++;
				}
				if (differentCount > maxDiffCount) return Decimal.Zero;
			}
			//Compencate rounding

			result = distr[differentCount];
			return result;
		}

		public virtual decimal MatchEmptyStrings(string aStr1, string aStr2, bool matchEmpty = true)
		{
			return (String.IsNullOrEmpty(aStr1) && String.IsNullOrEmpty(aStr2) && matchEmpty) ? Decimal.One : Decimal.Zero;
		}
		#endregion

		#region Match range
		public virtual Pair<DateTime, DateTime> GetDateRangeForMatch(CABankTran aDetail, IMatchSettings aSettings)
		{
			DateTime tranDateStart = aDetail.TranEntryDate ?? aDetail.TranDate.Value;
			DateTime tranDateEnd = aDetail.TranEntryDate ?? aDetail.TranDate.Value;
			bool isReceipt = (aDetail.DrCr == CADrCr.CADebit);
			tranDateStart = tranDateStart.AddDays(-(isReceipt ? (aSettings.ReceiptTranDaysBefore ?? 0) : (aSettings.DisbursementTranDaysBefore ?? 0)));
			tranDateEnd = tranDateEnd.AddDays((isReceipt ? (aSettings.ReceiptTranDaysAfter ?? 0) : (aSettings.DisbursementTranDaysAfter ?? 0)));
			if (tranDateEnd < tranDateStart)
			{
				DateTime swap = tranDateStart;
				tranDateStart = tranDateEnd;
				tranDateEnd = swap;
			}
			return new Pair<DateTime, DateTime>(tranDateStart, tranDateEnd);
		}

		/// <summary>
		/// Return dates for invoice matching:
		///	 1. first = Start of Due Date;
		///	 2. second = End of Due Date;
		///  3. third = Last Discout Date;
		/// </summary>
		/// <param name="aDetail"></param>
		/// <param name="aSettings"></param>
		/// <returns></returns>
		public virtual Triplet<DateTime, DateTime, DateTime> GetInvoiceDateRangeForMatch(CABankTran aDetail, IMatchSettings aSettings)
		{
			DateTime invDueDateStart = aDetail.TranEntryDate ?? aDetail.TranDate.Value;
			DateTime invDueDateEnd = aDetail.TranEntryDate ?? aDetail.TranDate.Value;
			DateTime invLastDiscountDate = aDetail.TranEntryDate ?? aDetail.TranDate.Value;

			invDueDateStart = invDueDateStart.AddDays(-aSettings.DaysAfterInvoiceDueDate ?? 0);
			invDueDateEnd = invDueDateEnd.AddDays(aSettings.DaysBeforeInvoiceDueDate ?? 0);
			invLastDiscountDate = invLastDiscountDate.AddDays(aSettings.DaysBeforeInvoiceDiscountDate ?? 0);
			if (invDueDateEnd < invDueDateStart)
			{
				DateTime swap = invDueDateStart;
				invDueDateStart = invDueDateEnd;
				invDueDateEnd = swap;
			}
			return new Triplet<DateTime, DateTime, DateTime>(invDueDateStart, invDueDateEnd, invLastDiscountDate);
		}
		#endregion
	}

	internal class CABatchWithBaccount
	{
		public CABatch Batch { get; set; }
		public Int32? BaccountID { get; set; }
		public Light.BAccount BAccount { get; set; }
	}
}
