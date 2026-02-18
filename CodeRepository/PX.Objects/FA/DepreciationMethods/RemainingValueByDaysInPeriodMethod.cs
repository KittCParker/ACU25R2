using PX.Objects.FA.DepreciationMethods.Parameters;
using System;
using System.Collections.Generic;

namespace PX.Objects.FA.DepreciationMethods
{
	public class RemainingValueByDaysInPeriodMethod : DepreciationMethodBase
	{
		protected override string CalculationMethod => FADepreciationMethod.depreciationMethod.RemainingValueByPeriodLength;
		protected override string[] ApplicableAveragingConventions { get; } = { FAAveragingConvention.FullDay };

		protected override void ApplyDispose(SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> schedules)
		{
			if (IncomingParameters.Details.DisposalDate == null)
				return;

			FABookPeriod disposalPeriod = IncomingParameters.PeriodDepreciationUtils.FindFABookPeriodOfDate(IncomingParameters.Details.DisposalDate);
			if (CalculationParameters.MaxDepreciateToPeriodID != disposalPeriod.FinPeriodID)
				return;

			foreach (FAAddition addition in CalculationParameters.Additions)
			{
				SortedDictionary<string, FADepreciationScheduleItem> additionSchedule = schedules[addition.PeriodID];
				AdditionParameters additionParameters = addition.CalculatedAdditionParameters as AdditionParameters;
				FADepreciationScheduleItem disposalItem = additionSchedule[disposalPeriod.FinPeriodID];

				decimal totoalNumberOfDaysToBeDepreiciated = (additionParameters.DepreciateToDate - additionParameters.DepreciateFromDate).Days + 1;
				DateTime lastDayOfDisposalPeriod = disposalPeriod.EndDate.Value.AddDays(-1);
				decimal totalDaysInDisposalPeriod = (decimal)(disposalPeriod.EndDate - disposalPeriod.StartDate).Value.TotalDays;
				decimal daysHeldInDisposalPeriod = totalDaysInDisposalPeriod - (decimal)(lastDayOfDisposalPeriod - IncomingParameters.Details.DisposalDate.Value).TotalDays;

				disposalItem.DepreciationAmount = additionParameters.DepreciationBasis * (daysHeldInDisposalPeriod / totoalNumberOfDaysToBeDepreiciated);
			}
		}

		protected override SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> Calculate()
		{
			SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> depreciationSchedule = new SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>>();

			foreach (FAAddition addition in CalculationParameters.Additions)
			{
				SortedDictionary<string, FADepreciationScheduleItem> depreciationAdditionSchedule = new SortedDictionary<string, FADepreciationScheduleItem>();
				AdditionParameters additionParameters = CalculateAdditionParameters(CalculationParameters, addition);
				string lastDeprPeriodWithSuspend = IncomingParameters.PeriodDepreciationUtils
													.AddPeriodsCountToPeriod(additionParameters.DepreciateToPeriodID, IncomingParameters.SuspendedPeriodsIDs.Count);
				List<string> periods = GetAdditionPeriods(additionParameters.DepreciateFromPeriodID, lastDeprPeriodWithSuspend);

				decimal accumulatedDepretiation = 0;
				decimal totoalNumberOfDaysToBeDepreiciated = (additionParameters.DepreciateToDate - additionParameters.DepreciateFromDate).Days + 1;

				foreach (string period in periods)
				{
					if (string.CompareOrdinal(period, CalculationParameters.MaxDepreciateToPeriodID) > 0) break;

					FABookPeriod currentPeriod = IncomingParameters.PeriodDepreciationUtils.BookPeriods[period];

					decimal daysHeldInCurrentPeriod = GetDaysHeldInPeriod(currentPeriod);
					decimal currentPeriodDepreciationAmount = 0;

					if (addition.IsOriginal && period == additionParameters.DepreciateFromPeriodID)
					{
						daysHeldInCurrentPeriod = (decimal)(currentPeriod.EndDate.Value - additionParameters.DepreciateFromDate).TotalDays;
					}

					if (period == lastDeprPeriodWithSuspend)
					{
						currentPeriodDepreciationAmount = additionParameters.DepreciationBasis - accumulatedDepretiation;
					}
					else
					{
						currentPeriodDepreciationAmount = additionParameters.DepreciationBasis * (daysHeldInCurrentPeriod / totoalNumberOfDaysToBeDepreiciated);
					}

					if (IncomingParameters.SuspendedPeriodsIDs.Contains(period))
					{
						currentPeriodDepreciationAmount = 0;
					}

					accumulatedDepretiation += currentPeriodDepreciationAmount;

					if (depreciationAdditionSchedule.TryGetValue(period, out FADepreciationScheduleItem scheduleItem))
					{
						scheduleItem.DepreciationAmount += currentPeriodDepreciationAmount;
					}
					else
					{
						depreciationAdditionSchedule[period] = new FADepreciationScheduleItem
						{
							FinPeriodID = period,
							DepreciationAmount = currentPeriodDepreciationAmount
						};
					}
				}

				depreciationSchedule[addition.PeriodID] = depreciationAdditionSchedule;
			}

			return depreciationSchedule;
		}

		protected decimal GetDaysHeldInPeriod(FABookPeriod fABookPeriod)
		{
			return (decimal)(fABookPeriod.EndDate.Value - fABookPeriod.StartDate.Value).TotalDays;
		}

		protected override void ApplySuspend(SortedDictionary<string, SortedDictionary<string, FADepreciationScheduleItem>> schedules)
		{
		}

		private AdditionParameters CalculateAdditionParameters(
			CalculationParameters calculationData,
			FAAddition addition)
		{
			FABookBalance bookBalance = calculationData.BookBalance;

			CheckParametersContracts();
			int assetID = calculationData.AssetID;
			int bookID = calculationData.BookID;

			AdditionParameters parameters = new AdditionParameters
			{
				DepreciationBasis = addition.Amount * addition.BusinessUse - addition.Section179Amount - addition.BonusAmount - addition.SalvageAmount
			};

			addition.CalculatedAdditionParameters = parameters;

			FABookPeriod additionPeriod = IncomingParameters.RepositoryHelper.FindFABookPeriodOfDate(addition.Date, bookID, assetID);

			parameters.DepreciateFromDate = addition.IsOriginal ? bookBalance.DeprFromDate.Value : additionPeriod.StartDate.Value;
			parameters.DepreciateFromPeriodID = additionPeriod.FinPeriodID;

			parameters.DepreciateToDate = DeprCalcParameters.GetDatePlusYears(bookBalance.DeprFromDate.Value, bookBalance.UsefulLife.Value);
			parameters.DepreciateToPeriodID = IncomingParameters.RepositoryHelper.GetFABookPeriodIDOfDate(parameters.DepreciateToDate, bookID, assetID);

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
