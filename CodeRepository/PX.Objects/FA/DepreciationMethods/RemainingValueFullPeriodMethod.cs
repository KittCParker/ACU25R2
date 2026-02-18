using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.FA.DepreciationMethods.Parameters;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.FA.DepreciationMethods
{
	public class RemainingValueFullPeriodMethod : DepreciationMethodBase
	{
		private Dictionary<string, FABookHistory> existingCalculatedHistory;

		protected override string[] ApplicableAveragingConventions { get; } = { FAAveragingConvention.FullPeriod };

		protected override string CalculationMethod => FADepreciationMethod.depreciationMethod.RemainingValue;

		protected override void ApplyDispose(SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> schedules)
		{
		}

		protected override void ApplySuspend(SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> schedules)
		{
		}

		protected override SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> Calculate()
		{
			SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> depreciationSchedule = new SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>>();
			FAAddition firstAddition = CalculationParameters.Additions.First();
			Dictionary<string, RemainingValueAdditionParameters> additionParametersSet = CalculationParameters.Additions.ToDictionary(a => a.PeriodID, b => CalculateAdditionParameters(CalculationParameters, b));
			additionParametersSet.TryGetValue(firstAddition.PeriodID, out RemainingValueAdditionParameters firstAdditionParameters);

			string lastDeprPeriodWithSuspend = IncomingParameters.PeriodDepreciationUtils
				.AddPeriodsCountToPeriod(firstAdditionParameters.DepreciateToPeriodID, IncomingParameters.SuspendedPeriodsIDs.Count);
			List<string> periods = GetAdditionPeriods(firstAdditionParameters.DepreciateFromPeriodID, lastDeprPeriodWithSuspend);
			FABookBalance bookBal = CalculationParameters.BookBalance;

			if (bookBal.CurrDeprPeriod != null && string.CompareOrdinal(firstAdditionParameters.PlacedInPeriod, bookBal.CurrDeprPeriod) < 0 && existingCalculatedHistory == null)
			{
				existingCalculatedHistory = GetExistingHistory(bookBal, firstAdditionParameters.PlacedInPeriod, bookBal.CurrDeprPeriod);
			}

			SortedDictionary<string, FADepreciationScheduleItem> depreciationAdditionSchedule = new SortedDictionary<string, FADepreciationScheduleItem>();
			depreciationSchedule[firstAddition.PeriodID] = depreciationAdditionSchedule;

			int remainingPeriodCount = periods.Count - IncomingParameters.SuspendedPeriodsIDs.Count;
			decimal depreciatedAmount = 0m;
			decimal depreciationBasis = 0;

			foreach (string period in periods)
			{
				if (additionParametersSet.TryGetValue(period, out RemainingValueAdditionParameters additionParameters))
				{
					depreciationBasis += additionParameters.DepreciationBasis;
				}

				if (string.CompareOrdinal(period, CalculationParameters.MaxDepreciateToPeriodID) > 0) break;

				decimal periodDepreciationAmount = 0m;

				if (string.CompareOrdinal(period, firstAdditionParameters.DepreciateFromPeriodID) >= 0)
				{
					if (bookBal.CurrDeprPeriod != null && string.CompareOrdinal(period, bookBal.CurrDeprPeriod) < 0
					&& existingCalculatedHistory.TryGetValue(period, out FABookHistory historyItem))
					{
						if (Is179Calculation(bookBal, depreciationBasis))
						{
							periodDepreciationAmount = historyItem.PtdTax179Taken.Value;
						}
						else if (IsBonusCalculation(bookBal, depreciationBasis))
						{
							periodDepreciationAmount = historyItem.PtdBonusTaken.Value;
						}
						else if (depreciationBasis != 0)
						{
							periodDepreciationAmount = historyItem.PtdDepreciated.Value + historyItem.PtdAdjusted.Value;
							if (period == firstAdditionParameters.DepreciateFromPeriodID)
							{
								periodDepreciationAmount -= firstAddition.Section179Amount + firstAddition.BonusAmount;
							}
						}
					}
					else
					{
						if (string.Equals(period, bookBal.CurrDeprPeriod) && existingCalculatedHistory != null
							&& !Is179Calculation(bookBal, depreciationBasis) && !IsBonusCalculation(bookBal, depreciationBasis)
							&& existingCalculatedHistory.TryGetValue(period, out FABookHistory currDeprPeriodHistory))
						{
							decimal firstPeridodSuspentionCorrection = 0m;

							if (currDeprPeriodHistory.YtdDepreciated.Value == 0 && IncomingParameters.SuspendedPeriodsIDs.Contains(firstAdditionParameters.DepreciateFromPeriodID))
							{
								firstPeridodSuspentionCorrection = firstAddition.Section179Amount + firstAddition.BonusAmount;
							}

							depreciatedAmount += firstPeridodSuspentionCorrection;

							decimal currDeprPeriodAdjustment = currDeprPeriodHistory.PtdAdjusted.Value;
							decimal currDeprPeriodCalculated = (depreciationBasis - depreciatedAmount - currDeprPeriodAdjustment) / remainingPeriodCount;
							periodDepreciationAmount = currDeprPeriodCalculated + currDeprPeriodAdjustment + firstPeridodSuspentionCorrection;

							depreciatedAmount -= firstPeridodSuspentionCorrection;
						}
						else
						{
							periodDepreciationAmount = (depreciationBasis - depreciatedAmount) / remainingPeriodCount;
						}
					}
				}

				if (!IncomingParameters.SuspendedPeriodsIDs.Contains(period))
				{
					remainingPeriodCount--;
				}

				depreciatedAmount += periodDepreciationAmount;

				if (depreciationAdditionSchedule.TryGetValue(period, out FADepreciationScheduleItem scheduleItem))
				{
					scheduleItem.DepreciationAmount += periodDepreciationAmount;
				}
				else
				{
					depreciationAdditionSchedule[period] = new FADepreciationScheduleItem
					{
						FinPeriodID = period,
						DepreciationAmount = periodDepreciationAmount
					};
				}
			}

			return depreciationSchedule;
		}

		private static bool IsBonusCalculation(FABookBalance bookBal, decimal depreciationBasis)
		{
			return bookBal.BonusAmount.Value != 0m && bookBal.BonusAmount.Value == depreciationBasis;
		}

		private static bool Is179Calculation(FABookBalance bookBal, decimal depreciationBasis)
		{
			return bookBal.Tax179Amount.Value != 0m && bookBal.Tax179Amount.Value == depreciationBasis;
		}

		public static DateTime AddUsefulLifeToDate(DateTime date, decimal usefulLife)
		{
			return DeprCalcParameters.GetDatePlusYears(date, usefulLife);
		}

		public virtual Dictionary<string, FABookHistory> GetExistingHistory(FABookBalance bookBalance, string minPeriodID, string maxPeriodID)
		{
			BqlCommand existingCalculatedQuery = SelectFrom<FABookHistory>
				.Where<FABookHistory.assetID.IsEqual<@P.AsInt>
					.And<FABookHistory.bookID.IsEqual<@P.AsInt>>
					.And<FABookHistory.finPeriodID.IsGreaterEqual<@P.AsString>>
					.And<FABookHistory.finPeriodID.IsLessEqual<@P.AsString>>>
				.View
				.ReadOnly
				.GetCommand();
			PXView existingCalculatedView = existingCalculatedQuery.CreateView(IncomingParameters.Graph);

			Dictionary<string, FABookHistory> existingCalculated;

			using (new PXFieldScope(
				existingCalculatedView,
				new List<Type>
				{
					typeof(FABookHistory.assetID),
					typeof(FABookHistory.bookID),
					typeof(FABookHistory.finPeriodID),
					typeof(FABookHistory.ptdDepreciated),
					typeof(FABookHistory.ptdTax179Taken),
					typeof(FABookHistory.ptdBonusTaken),
					typeof(FABookHistory.ytdDepreciated),
					typeof(FABookHistory.ptdAdjusted),
				}))
			{
				existingCalculated = existingCalculatedView
					.SelectMulti(
						bookBalance.AssetID,
						bookBalance.BookID,
						minPeriodID,
						maxPeriodID)
					.RowCast<FABookHistory>()
					.ToDictionary(
						h => h.FinPeriodID,
						h => h);
			}
			return existingCalculated;
		}

		private RemainingValueAdditionParameters CalculateAdditionParameters(
			CalculationParameters calculationData,
			FAAddition addition)
		{
			FABookBalance bookBalance = calculationData.BookBalance;

			CheckParametersContracts();
			int assetID = calculationData.AssetID;
			int bookID = calculationData.BookID;

			RemainingValueAdditionParameters parameters = new RemainingValueAdditionParameters
			{
				DepreciationBasis = addition.DepreciationBasis,
				PlacedInServiceDate = (DateTime)bookBalance.DeprFromDate
			};

			addition.CalculatedAdditionParameters = parameters;

			FABookPeriod additionPeriod = IncomingParameters.RepositoryHelper.FindFABookPeriodOfDate(addition.Date,
				bookID,
				assetID);
			parameters.DepreciateFromDate = (DateTime)additionPeriod?.StartDate.Value;
			parameters.DepreciateFromPeriodID = additionPeriod.FinPeriodID;

			FABookPeriod placedInPeriod = IncomingParameters.RepositoryHelper.FindFABookPeriodOfDate(parameters.PlacedInServiceDate,
				bookID,
				assetID);
			parameters.PlacedInPeriod = placedInPeriod.FinPeriodID;

			DateTime depreciateToDate = AddUsefulLifeToDate(placedInPeriod.StartDate.Value, bookBalance.UsefulLife.Value);
			parameters.DepreciateToPeriodID = IncomingParameters.RepositoryHelper.GetFABookPeriodIDOfDate(depreciateToDate, bookID, assetID);

			return parameters;
		}

		#region Parameters Contracts
		protected void CheckParametersContracts()
		{
			FABookBalance bookBalance = CalculationParameters.BookBalance;

			if (bookBalance == null)
			{
				throw new ArgumentNullException(nameof(CalculationParameters.BookBalance));
			}
			if (bookBalance.DeprFromDate == null)
			{
				throw new ArgumentNullException(nameof(bookBalance.DeprFromDate));
			}
			if (bookBalance.BusinessUse == null)
			{
				throw new ArgumentNullException(nameof(bookBalance.BusinessUse));
			}
			if (bookBalance.SalvageAmount == null)
			{
				throw new ArgumentNullException(nameof(bookBalance.SalvageAmount));
			}
			if (bookBalance.Tax179Amount == null)
			{
				throw new ArgumentNullException(nameof(bookBalance.Tax179Amount));
			}
			if (bookBalance.BonusAmount == null)
			{
				throw new ArgumentNullException(nameof(bookBalance.BonusAmount));
			}
		}
		#endregion
	}
}
