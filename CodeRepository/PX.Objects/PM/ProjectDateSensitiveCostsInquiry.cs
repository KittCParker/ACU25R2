using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.PM
{
	[Serializable]
	public class ProjectDateSensitiveCostsInquiry : PXGraph<ProjectDateSensitiveCostsInquiry>
	{
		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project Start", Required = false, Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMProject.startDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project End", Required = false, Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMProject.expireDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Total Actual Amount", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMBudget.curyActualAmount> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Total Budgeted Amount", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMBudget.curyRevisedAmount> e) { }
		#endregion

		#region View Templates
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderA : BqlPlaceholder.Named<GroupingPlaceholderA> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderB : BqlPlaceholder.Named<GroupingPlaceholderB> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderC : BqlPlaceholder.Named<GroupingPlaceholderC> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderD : BqlPlaceholder.Named<GroupingPlaceholderD> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderE : BqlPlaceholder.Named<GroupingPlaceholderE> { }
		/// <exclude/>
		[PXHidden]
		public sealed class GroupingPlaceholderF : BqlPlaceholder.Named<GroupingPlaceholderF> { }

		public class BaseDraftDataQueryTemplate : SelectFrom<PMHistoryByDate>
			.InnerJoin<PMAccountGroup>.On<PMHistoryByDate.FK.AccountGroup>
			.Where<PMHistoryByDate.projectID.IsEqual<PMDateSensitiveDataRevision.projectID.FromCurrent>
				.And<PMHistoryByDate.accountGroupID.IsEqual<PMDateSensitiveDataRevision.accountGroupID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.accountGroupID.FromCurrent.IsNull.And<PMAccountGroup.type.IsEqual<PMDateSensitiveDataRevision.accountGroups.FromCurrent>>>>
				.And<PMHistoryByDate.projectTaskID.IsEqual<PMDateSensitiveDataRevision.projectTaskID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.projectTaskID.FromCurrent.IsNull>>
				.And<PMHistoryByDate.inventoryID.IsEqual<PMDateSensitiveDataRevision.inventoryID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.inventoryID.FromCurrent.IsNull>>
				.And<PMHistoryByDate.costCodeID.IsEqual<PMDateSensitiveDataRevision.costCodeID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.costCodeID.FromCurrent.IsNull>>
				.And<PMHistoryByDate.date.IsGreaterEqual<PMDateSensitiveDataRevision.startDate.FromCurrent>
					.Or<PMDateSensitiveDataRevision.startDate.FromCurrent.IsNull>>
				.And<PMHistoryByDate.date.IsLessEqual<PMDateSensitiveDataRevision.endDate.FromCurrent>
					.Or<PMDateSensitiveDataRevision.endDate.FromCurrent.IsNull>>>
			.AggregateTo<
					GroupBy<PMHistoryByDate.projectID>,
					GroupBy<GroupingPlaceholderA>,
					GroupBy<GroupingPlaceholderB>,
					GroupBy<GroupingPlaceholderC>,
					GroupBy<GroupingPlaceholderD>,
					GroupBy<GroupingPlaceholderE>,
					GroupBy<GroupingPlaceholderF>,
					Sum<PMHistoryByDate.actualQty>,
					Sum<PMHistoryByDate.curyActualAmount>,
					Sum<PMHistoryByDate.actualAmount>>
			.OrderBy<
				GroupingPlaceholderA.AsField.Asc,
				GroupingPlaceholderB.AsField.Asc,
				GroupingPlaceholderC.AsField.Asc,
				GroupingPlaceholderD.AsField.Asc,
				GroupingPlaceholderE.AsField.Asc,
				GroupingPlaceholderF.AsField.Asc>
		{ }

		public class BaseAccumulatedBeforeStartDateDataQueryTemplate : SelectFrom<PMHistoryByDate>
			.InnerJoin<PMAccountGroup>.On<PMHistoryByDate.FK.AccountGroup>
			.Where<PMHistoryByDate.projectID.IsEqual<PMDateSensitiveDataRevision.projectID.FromCurrent>
				.And<PMHistoryByDate.accountGroupID.IsEqual<PMDateSensitiveDataRevision.accountGroupID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.accountGroupID.FromCurrent.IsNull.And<PMAccountGroup.type.IsEqual<PMDateSensitiveDataRevision.accountGroups.FromCurrent>>>>
				.And<PMHistoryByDate.projectTaskID.IsEqual<PMDateSensitiveDataRevision.projectTaskID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.projectTaskID.FromCurrent.IsNull>>
				.And<PMHistoryByDate.inventoryID.IsEqual<PMDateSensitiveDataRevision.inventoryID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.inventoryID.FromCurrent.IsNull>>
				.And<PMHistoryByDate.costCodeID.IsEqual<PMDateSensitiveDataRevision.costCodeID.FromCurrent>
					.Or<PMDateSensitiveDataRevision.costCodeID.FromCurrent.IsNull>>
				.And<PMHistoryByDate.date.IsLess<PMDateSensitiveDataRevision.startDate.FromCurrent>>>
			.AggregateTo<
					GroupBy<PMHistoryByDate.projectID>,
					GroupBy<GroupingPlaceholderA>,
					GroupBy<GroupingPlaceholderB>,
					GroupBy<GroupingPlaceholderC>,
					GroupBy<GroupingPlaceholderD>,
					Sum<PMHistoryByDate.actualQty>,
					Sum<PMHistoryByDate.curyActualAmount>,
					Sum<PMHistoryByDate.actualAmount>>
			.OrderBy<
				GroupingPlaceholderA.AsField.Asc,
				GroupingPlaceholderB.AsField.Asc,
				GroupingPlaceholderC.AsField.Asc,
				GroupingPlaceholderD.AsField.Asc>

		{ }
		#endregion

		#region Views

		/// <summary>
		/// Project Financial Vision Filter.
		/// </summary>
		public PXFilter<PMDateSensitiveDataRevision> Revision;
		public PXCancel<PMDateSensitiveDataRevision> Cancel;

		/// <summary>
		/// Project Financial Vision items.
		/// </summary>
		[PXVirtualDAC]
		public SelectFrom<PMDateSensitiveDataRevisionLine>
			.OrderBy<PMDateSensitiveDataRevisionLine.curveID.Asc, PMDateSensitiveDataRevisionLine.pointNumber.Asc>.View Items;

		public virtual IEnumerable items()
		{
			var emptyResult = Array.Empty<PMDateSensitiveDataRevisionLine>();

			if (Revision.Current?.ProjectID == null)
				return emptyResult;

			if (Revision.Current.StartDate.HasValue && Revision.Current.EndDate.HasValue && Revision.Current.StartDate > Revision.Current.EndDate)
				return emptyResult;

			return CalculateItems();
		}

		public SelectFrom<PMProject>
			.Where<PMProject.contractID.IsEqual<PMDateSensitiveDataRevision.projectID.FromCurrent>>.View Project;

		public SelectFrom<PMBudget>
			.Where<PMBudget.projectID.IsEqual<PMDateSensitiveDataRevision.projectID.FromCurrent>
				.And<PMBudget.type.IsEqual<PMDateSensitiveDataRevision.accountGroups.FromCurrent>>>
			.AggregateTo<
				GroupBy<PMBudget.projectID>,
				Sum<PMBudget.curyActualAmount>,
				Sum<PMBudget.curyRevisedAmount>>.View BudgetTotals;
		#endregion

		#region Items Calculation

		public virtual IEnumerable<PMDateSensitiveDataRevisionLine> CalculateItems()
		{
			var curves = GetAccumulatedActualsBeforeStartDate();

			DateTime firstPointDate = DateTime.MinValue;

			DateTime currentHistoryPointDate = DateTime.MinValue;
			int currentHistoryPointNumber = 0;

			foreach (var historyItem in SelectDraftData())
			{
				var curveId = GetCurveID(historyItem);

				if (!curves.TryGetValue(curveId, out var curveStatus))
				{
					curveStatus = new CurveStatus();
					curves.Add(curveId, curveStatus);
				}

				var historyPointDate = GetHistoryPointDate(historyItem);

				// Current point calculation
				if (currentHistoryPointNumber == 0)
				{
					firstPointDate = historyPointDate;

					currentHistoryPointDate = firstPointDate;
					currentHistoryPointNumber = 1;

					// For each curve: interpolate points from the 'start date' till the first history date for all currently created curves (which have accumulated actuals)
					if (Revision.Current.StartDate.HasValue && Revision.Current.StartDate < currentHistoryPointDate)
					{
						firstPointDate = GetHistoryPointDate(Revision.Current.StartDate.Value);

						var preHistoryPointDate = firstPointDate;
						var preHistoryPointNumber = 0;

						while (preHistoryPointDate < currentHistoryPointDate)
						{
							preHistoryPointNumber++;

							foreach (var curve in curves.Where(x => x.Value.AccumulatedBeforeActualGroup != null))
							{
								var preHistoryPoint = CreateNewPoint(curve.Key, preHistoryPointNumber, curve.Value.AccumulatedBeforeActualGroup);

								SetPointActualAndModelValues(preHistoryPoint, curve.Value);
								SetPointDateProperties(preHistoryPoint, preHistoryPointDate);

								yield return preHistoryPoint;

								curve.Value.CurrentPointDate = preHistoryPointDate;
								curve.Value.CurrentPointNumber = preHistoryPointNumber;
								curve.Value.LastPoint = preHistoryPoint;
							}

							preHistoryPointDate = GetNextHistoryPointDate(preHistoryPointDate);
						}

						currentHistoryPointNumber += preHistoryPointNumber;
					}
				}
				else
				{
					// Move to the current history point
					while (currentHistoryPointDate < historyPointDate)
					{
						currentHistoryPointNumber++;
						currentHistoryPointDate = GetNextHistoryPointDate(currentHistoryPointDate);
					}
				}

				// Interpolate (copy) points from the last curve point till the current history point
				if (curveStatus.LastPoint != null)
				{
					var intermediateHistoryPointDate = curveStatus.LastPoint.Date.Value;

					for (var i = curveStatus.CurrentPointNumber + 1; i < currentHistoryPointNumber; i++)
					{
						var intermediatePoint = (PMDateSensitiveDataRevisionLine)Items.Cache.CreateCopy(curveStatus.LastPoint);
						intermediatePoint.PointNumber = i;

						intermediateHistoryPointDate = GetNextHistoryPointDate(intermediateHistoryPointDate);

						SetPointActualAndModelValues(intermediatePoint, curveStatus);
						SetPointDateProperties(intermediatePoint, intermediateHistoryPointDate);

						yield return intermediatePoint;
					}
				}
				// If no last point then interpolate (create 'zero') points from the first date till the current history point (if necessary)
				else if (currentHistoryPointNumber > 1)
				{
					var preHistoryPointDate = firstPointDate;

					for (var i = 1; i < currentHistoryPointNumber; i++)
					{
						var preHistoryPoint = CreateNewPoint(curveId, i, historyItem);

						SetPointActualAndModelValues(preHistoryPoint, curveStatus);
						SetPointDateProperties(preHistoryPoint, preHistoryPointDate);

						preHistoryPointDate = GetNextHistoryPointDate(preHistoryPointDate);

						yield return preHistoryPoint;
					}
				}

				// Create new point with history item and update curve status

				curveStatus.ActualQty += historyItem.ActualQty.GetValueOrDefault();
				curveStatus.CuryActualAmount += historyItem.CuryActualAmount.GetValueOrDefault();
				curveStatus.ActualAmount += historyItem.ActualAmount.GetValueOrDefault();

				var currentPoint = CreateNewPoint(curveId, currentHistoryPointNumber, historyItem);

				SetPointActualAndModelValues(currentPoint, curveStatus, historyItem);
				SetPointDateProperties(currentPoint, historyPointDate);

				yield return currentPoint;

				curveStatus.CurrentPointDate = currentHistoryPointDate;
				curveStatus.CurrentPointNumber = currentHistoryPointNumber;
				curveStatus.LastPoint = currentPoint;
			}

			if (Revision.Current.StartDate.HasValue)
			{
				if (firstPointDate == DateTime.MinValue)
					firstPointDate = GetHistoryPointDate(Revision.Current.StartDate.Value);

				if (currentHistoryPointDate == DateTime.MinValue)
					currentHistoryPointDate = firstPointDate;
			}

			// For each curve: interpolate points from the the last curve point till the last history date (currentHistoryPointDate)
			foreach (var curve in curves)
			{
				var currentCurveHistoryPointDate = curve.Value.CurrentPointDate.HasValue
					? GetNextHistoryPointDate(curve.Value.CurrentPointDate.Value)
					: firstPointDate;

				var currentCurveHistoryPointNumber = curve.Value.CurrentPointNumber > 0
					? curve.Value.CurrentPointNumber + 1
					: 1;

				var lastCurvePoint = curve.Value.LastPoint != null
					? curve.Value.LastPoint
					: CreateNewPoint(curve.Key, currentCurveHistoryPointNumber, curve.Value.AccumulatedBeforeActualGroup);

				while (currentCurveHistoryPointDate <= currentHistoryPointDate)
				{
					var intermediateCurvePoint = (PMDateSensitiveDataRevisionLine)Items.Cache.CreateCopy(lastCurvePoint);
					intermediateCurvePoint.PointNumber = currentCurveHistoryPointNumber;

					SetPointActualAndModelValues(intermediateCurvePoint, curve.Value);
					SetPointDateProperties(intermediateCurvePoint, currentCurveHistoryPointDate);

					yield return intermediateCurvePoint;

					curve.Value.CurrentPointDate = currentCurveHistoryPointDate;
					curve.Value.CurrentPointNumber = currentCurveHistoryPointNumber;
					curve.Value.LastPoint = intermediateCurvePoint;

					if (currentHistoryPointNumber < currentCurveHistoryPointNumber)
						currentHistoryPointNumber = currentCurveHistoryPointNumber;

					currentCurveHistoryPointDate = GetNextHistoryPointDate(currentCurveHistoryPointDate);
					currentCurveHistoryPointNumber++;
				}
			}

			// For each curve: interpolate points from the the last history date (currentHistoryPointDate) till the 'end date'
			if (Revision.Current.EndDate.HasValue && Revision.Current.EndDate > currentHistoryPointDate)
			{
				var afterHistoryEndPointDate = GetHistoryPointDate(Revision.Current.EndDate.Value);

				while (currentHistoryPointDate < afterHistoryEndPointDate)
				{
					currentHistoryPointDate = GetNextHistoryPointDate(currentHistoryPointDate);
					currentHistoryPointNumber++;

					foreach (var curve in curves.Where(x => x.Value.LastPoint != null))
					{
						var intermediateCurvePoint = (PMDateSensitiveDataRevisionLine)Items.Cache.CreateCopy(curve.Value.LastPoint);
						intermediateCurvePoint.PointNumber = currentHistoryPointNumber;

						SetPointActualAndModelValues(intermediateCurvePoint, curve.Value);
						SetPointDateProperties(intermediateCurvePoint, currentHistoryPointDate);

						yield return intermediateCurvePoint;

						curve.Value.CurrentPointDate = currentHistoryPointDate;
						curve.Value.CurrentPointNumber = currentHistoryPointNumber;
						curve.Value.LastPoint = intermediateCurvePoint;
					}
				}
			}
		}

		private IEnumerable<T> RunSelectCommandReadOnly<T>(BqlCommand bqlCommand)
			where T : IBqlTable
		{
			var view = new PXView(this, true, bqlCommand);

			foreach (var item in view.SelectMulti())
			{
				yield return PXResult.Unwrap<T>(item);
			}
		}

		private Type[] ExtendTypeArray(Type[] types, int length)
		{
			if (types.Length >= length)
				return types;

			var result = new List<Type>(types);

			for (int i = types.Length; i < length; i++)
				result.Add(typeof(PMHistoryByDate.groupID));

			return result.ToArray();
		}

		private IEnumerable<PMHistoryByDate> SelectDraftData()
		{
			var placeholderValues = ExtendTypeArray(GetPeriodGroupingTypes().Union(GetKeyGroupingTypes()).ToArray(), 6);

			BqlCommand bqlCommand = BqlTemplate.OfCommand<BaseDraftDataQueryTemplate>
				.Replace<GroupingPlaceholderA>(placeholderValues[0])
				.Replace<GroupingPlaceholderB>(placeholderValues[1])
				.Replace<GroupingPlaceholderC>(placeholderValues[2])
				.Replace<GroupingPlaceholderD>(placeholderValues[3])
				.Replace<GroupingPlaceholderE>(placeholderValues[4])
				.Replace<GroupingPlaceholderF>(placeholderValues[5])
			.ToCommand();

			return RunSelectCommandReadOnly<PMHistoryByDate>(bqlCommand);
		}

		private IEnumerable<PMHistoryByDate> SelectAccumulatedBeforeStartDateData()
		{
			var placeholderValues = ExtendTypeArray(GetKeyGroupingTypes(), 4);

			BqlCommand bqlCommand = BqlTemplate.OfCommand<BaseAccumulatedBeforeStartDateDataQueryTemplate>
				.Replace<GroupingPlaceholderA>(placeholderValues[0])
				.Replace<GroupingPlaceholderB>(placeholderValues[1])
				.Replace<GroupingPlaceholderC>(placeholderValues[2])
				.Replace<GroupingPlaceholderD>(placeholderValues[3])
			.ToCommand();

			return RunSelectCommandReadOnly<PMHistoryByDate>(bqlCommand);
		}

		protected virtual Type[] GetKeyGroupingTypes()
		{
			if (Revision.Current == null)
				return Array.Empty<Type>();

			var result = new List<Type>();

			if (Revision.Current.GroupByProjectTaskID == true)
			{
				result.Add(typeof(PMHistoryByDate.projectTaskID));
			}

			if (Revision.Current.GroupByAccountGroupID == true)
			{
				result.Add(typeof(PMHistoryByDate.accountGroupID));
			}

			if (Revision.Current.GroupByInventoryID == true)
			{
				result.Add(typeof(PMHistoryByDate.inventoryID));
			}

			if (Revision.Current.GroupByCostCodeID == true)
			{
				result.Add(typeof(PMHistoryByDate.costCodeID));
			}

			return result.ToArray();
		}

		protected virtual Type[] GetPeriodGroupingTypes()
		{
			return Revision.Current?.Period switch
			{
				ProjectDateSensitivePeriod.Year => new Type[] { typeof(PMHistoryByDate.year) },
				ProjectDateSensitivePeriod.Quarter => new Type[] { typeof(PMHistoryByDate.year), typeof(PMHistoryByDate.quarter) },
				ProjectDateSensitivePeriod.Month => new Type[] { typeof(PMHistoryByDate.year), typeof(PMHistoryByDate.month) },
				_ => new Type[] { typeof(PMHistoryByDate.date) }
			};
		}

		protected class CurveStatus
		{
			public DateTime? CurrentPointDate { get; set; }
			public int CurrentPointNumber { get; set; }

			public decimal ActualQty { get; set; }
			public decimal CuryActualAmount { get; set; }
			public decimal ActualAmount { get; set; }

			public PMHistoryByDate AccumulatedBeforeActualGroup { get; set; }
			public decimal? AccumulatedBeforeActualQty { get; set; }
			public decimal? AccumulatedBeforeCuryActualAmount { get; set; }
			public decimal? AccumulatedBeforeActualAmount { get; set; }

			public PMDateSensitiveDataRevisionLine LastPoint { get; set; }
		}

		private PMDateSensitiveDataRevisionLine CreateNewPoint(string curveId, int number, PMHistoryByDate historyItem)
			=> new PMDateSensitiveDataRevisionLine
			{
				ProjectID = historyItem.ProjectID,
				CurveID = curveId,
				PointNumber = number,
				ProjectTaskID = Revision.Current.GroupByProjectTaskID == true ? historyItem.ProjectTaskID : null,
				AccountGroupID = Revision.Current.GroupByAccountGroupID == true ? historyItem.AccountGroupID : null,
				InventoryID = Revision.Current.GroupByInventoryID == true ? historyItem.InventoryID : null,
				CostCodeID = Revision.Current.GroupByCostCodeID == true ? historyItem.CostCodeID : null
			};

		private void SetPointDateProperties(PMDateSensitiveDataRevisionLine row, DateTime dt)
		{
			var rowDate = dt;

			if (Revision.Current.EndDate.HasValue && rowDate > Revision.Current.EndDate)
				rowDate = Revision.Current.EndDate.Value;

			row.Date = rowDate;
			row.Year = rowDate.Year;
			row.Quarter = PMQuartetOfTheYearAttribute.GetQuarterByDate(rowDate);
			row.Month = rowDate.Month;
			row.Day = rowDate.Day;
		}

		private void SetPointActualAndModelValues(PMDateSensitiveDataRevisionLine row, CurveStatus curveStatus, PMHistoryByDate delta = null)
		{
			var totalActualQty = curveStatus.ActualQty + curveStatus.AccumulatedBeforeActualQty.GetValueOrDefault();
			var totalCuryActualAmount = curveStatus.CuryActualAmount + curveStatus.AccumulatedBeforeCuryActualAmount.GetValueOrDefault();
			var totalActualAmount = curveStatus.ActualAmount + curveStatus.AccumulatedBeforeActualAmount.GetValueOrDefault();

			row.ActualQty = totalActualQty;
			row.CuryActualAmount = totalCuryActualAmount;
			row.ActualAmount = totalActualAmount;

			row.ActualQtyDiff = delta?.ActualQty;
			row.CuryActualAmountDiff = delta?.CuryActualAmount;
			row.ActualAmountDiff = delta?.ActualAmount;
		}

		protected virtual IDictionary<string, CurveStatus> GetAccumulatedActualsBeforeStartDate()
		{
			if (Revision.Current?.StartDate == null)
				return new Dictionary<string, CurveStatus>();

			return SelectAccumulatedBeforeStartDateData().ToDictionary(x => GetCurveID(x), x => new CurveStatus
			{
				AccumulatedBeforeActualGroup = x,
				AccumulatedBeforeActualQty = x.ActualQty.GetValueOrDefault(),
				AccumulatedBeforeCuryActualAmount = x.CuryActualAmount.GetValueOrDefault(),
				AccumulatedBeforeActualAmount = x.ActualAmount.GetValueOrDefault()
			});
		}

		protected virtual string GetCurveID(PMHistoryByDate historyItem)
		{
			var ProjectTaskID = $"{(Revision.Current.GroupByProjectTaskID == true ? $"T{historyItem.ProjectTaskID}" : "")}";
			var AccountGroupID = $"{(Revision.Current.GroupByAccountGroupID == true ? $"G{historyItem.AccountGroupID}" : "")}";
			var InventoryID = $"{(Revision.Current.GroupByInventoryID == true ? $"I{historyItem.InventoryID}" : "")}";
			var CostCodeID = $"{(Revision.Current.GroupByCostCodeID == true ? $"C{historyItem.CostCodeID}" : "")}";

			return $"P{historyItem.ProjectID}{ProjectTaskID}{AccountGroupID}{InventoryID}{CostCodeID}";
		}

		protected virtual DateTime GetHistoryPointDate(DateTime dt)
		{
			return Revision.Current?.Period?.Trim() switch
			{
				ProjectDateSensitivePeriod.Year => GetDateTimeByYear(dt.Year),
				ProjectDateSensitivePeriod.Quarter => GetDateTimeByQuarter(dt.Year, PMQuartetOfTheYearAttribute.GetQuarterByDate(dt)),
				ProjectDateSensitivePeriod.Month => GetDateTimeByMonth(dt.Year, dt.Month),
				_ => dt,
			};
		}

		protected virtual DateTime GetHistoryPointDate(PMHistoryByDate historyItem)
		{
			return Revision.Current?.Period?.Trim() switch
			{
				ProjectDateSensitivePeriod.Year => GetDateTimeByYear(historyItem),
				ProjectDateSensitivePeriod.Quarter => GetDateTimeByQuarter(historyItem),
				ProjectDateSensitivePeriod.Month => GetDateTimeByMonth(historyItem),
				_ => historyItem.Date.Value,
			};
		}

		protected virtual DateTime GetNextHistoryPointDate(DateTime dt)
		{
			return Revision.Current?.Period?.Trim() switch
			{
				ProjectDateSensitivePeriod.Year => AddYear(dt),
				ProjectDateSensitivePeriod.Quarter => AddQuarter(dt),
				ProjectDateSensitivePeriod.Month => AddMonth(dt),
				_ => dt.AddDays(1),
			};
		}

		protected virtual DateTime GetPreviousPointDate(DateTime dt)
		{
			return Revision.Current?.Period?.Trim() switch
			{
				ProjectDateSensitivePeriod.Year => AddYear(dt, -1),
				ProjectDateSensitivePeriod.Quarter => AddQuarter(dt, -1),
				ProjectDateSensitivePeriod.Month => AddMonth(dt, -1),
				_ => dt.AddDays(-1),
			};
		}

		private DateTime AddYear(DateTime dt, int yearsCount = 1)
		{
			return GetDateTimeByYear(dt.Year + yearsCount);
		}

		private DateTime AddQuarter(DateTime dt, int quarterCount = 1)
		{
			return AddMonth(dt, quarterCount * 3);
		}

		private DateTime AddMonth(DateTime dt, int monthCount = 1)
		{
			var nextMonth = dt.AddMonths(monthCount);
			return GetDateTimeByMonth(nextMonth.Year, nextMonth.Month);
		}

		private DateTime GetNextWeek(DateTime endOfWeek)
		{
			var dayOfWeek = (int)CultureInfo.CurrentCulture.Calendar.GetDayOfWeek(endOfWeek);

			var nextWeek = endOfWeek.AddDays(dayOfWeek == 6 ? 7 : 6 - dayOfWeek);

			if (nextWeek.Month == endOfWeek.Month)
				return nextWeek;

			var endOfMonth = GetDateTimeByMonth(endOfWeek.Year, endOfWeek.Month);

			return (endOfWeek < endOfMonth) ? endOfMonth : nextWeek;
		}

		private DateTime GetPreviousWeek(DateTime endOfWeek)
		{
			var dayOfWeek = (int)CultureInfo.CurrentCulture.Calendar.GetDayOfWeek(endOfWeek);

			var previousWeek = endOfWeek.AddDays(- dayOfWeek - 1);

			if (previousWeek.Month == endOfWeek.Month)
				return previousWeek;

			return AddMonth(endOfWeek, -1);
		}

		private DateTime GetDateTimeByYear(PMHistoryByDate historyItem)
			=> GetDateTimeByYear(historyItem.Year.Value);

		private DateTime GetDateTimeByYear(int year)
			=> new DateTime(year + 1, 1, 1).AddDays(-1);

		private DateTime GetDateTimeByQuarter(PMHistoryByDate historyItem)
			=> GetDateTimeByQuarter(historyItem.Year.Value, historyItem.Quarter.Value);

		private DateTime GetDateTimeByQuarter(int year, int quarter)
			=> (quarter == 4 ? new DateTime(year + 1, 1, 1) : new DateTime(year, quarter * 3 + 1, 1)).AddDays(-1);

		private DateTime GetDateTimeByMonth(PMHistoryByDate historyItem)
			=> GetDateTimeByMonth(historyItem.Year.Value, historyItem.Month.Value);

		private DateTime GetDateTimeByMonth(int year, int month)
			=> (month == 12 ? new DateTime(year + 1, 1, 1) : new DateTime(year, month + 1, 1)).AddDays(-1);

		private DateTime GetDateTimeByWeek(PMHistoryByDate historyItem)
			=> GetDateTimeByWeek(historyItem.Year.Value, historyItem.Month.Value, historyItem.Week.Value);

		private DateTime GetDateTimeByWeek(int year, int month, int week)
		{
			var firstDateOfMonth = new DateTime(year, month, 1);
			var firstDayOfWeek = (int)CultureInfo.CurrentCulture.Calendar.GetDayOfWeek(firstDateOfMonth);
			var lastDayOfTheFirstWeek = firstDateOfMonth.AddDays(6 - firstDayOfWeek);

			var result = lastDayOfTheFirstWeek.AddDays((week - 1) * 7);

			if (result.Month == month)
				return result;

			return GetDateTimeByMonth(year, month);
		}

		private void GetDateRange(PMDateSensitiveDataRevisionLine record, out DateTime? dateFrom, out DateTime dateTill)
		{
			dateTill = record.Date.Value;
			dateFrom = record.PointNumber > 1
						? GetPreviousPointDate(GetHistoryPointDate(dateTill))
						: Revision.Current.StartDate;
		}

		private void GetDefaultDateRange(PMDateSensitiveDataRevisionLine record, out DateTime? dateFrom, out DateTime dateTill)
		{
			dateTill = GetHistoryPointDate(record.Date.Value);
			dateFrom = GetPreviousPointDate(dateTill).AddDays(1);
		}

		//Min + (Max - Min) * (1 / (1 + exp(-k*(x - x0)))^a)
		public static double? GetModelCurveValue(double min, double max, double k, double a, double x0, double x)
		{
			var d = Math.Pow(1 + Math.Exp(-k * (x - x0)), a);

			if (d == 0)
				return null;

			return min + (max - min) / d;
		}
		#endregion

		private PMProject GetDocumentProject(PMDateSensitiveDataRevision document) =>
			PMProject.PK.Find(this, document.ProjectID);

		private bool IsGroupByInventorySupported(PMDateSensitiveDataRevision document)
			=> BudgetLevels.BudgetLevelsWithItem.Contains(GetDocumentProject(document)?.CostBudgetLevel);

		private bool IsGroupByCostCodeSupported(PMDateSensitiveDataRevision document)
			=> BudgetLevels.BudgetLevelsWithCostCode.Contains(GetDocumentProject(document)?.CostBudgetLevel);

		protected bool IsCurrentBudgetLevelMoreDetailedOrEqual(PMDateSensitiveDataRevision document)
		{
			if (document.GroupByAccountGroupID != true)
				return false;

			if (document.GroupByProjectTaskID != true)
				return false;

			if (document.GroupByInventoryID != true && IsGroupByInventorySupported(document))
				return false;

			if (document.GroupByCostCodeID != true && IsGroupByCostCodeSupported(document))
				return false;

			return true;
		}

		#region Event Handlers
		protected virtual void _(Events.FieldUpdated<PMDateSensitiveDataRevision, PMDateSensitiveDataRevision.projectID> e)
		{
			Project.Cache.Clear();
			Project.Current = Project.Select();

			if (e.Row.ProjectID != null)
			{
				e.Cache.SetValue<PMCostProjectionByDate.groupByAccountGroupID>(e.Row, true);
				e.Cache.SetValue<PMCostProjectionByDate.groupByProjectTaskID>(e.Row, true);
				e.Cache.SetValue<PMCostProjectionByDate.groupByInventoryID>(e.Row, IsGroupByInventorySupported(e.Row));
				e.Cache.SetValue<PMCostProjectionByDate.groupByCostCodeID>(e.Row, IsGroupByCostCodeSupported(e.Row));
			}
			else
			{
				e.Cache.SetValue<PMCostProjectionByDate.groupByAccountGroupID>(e.Row, false);
				e.Cache.SetValue<PMCostProjectionByDate.groupByProjectTaskID>(e.Row, false);
				e.Cache.SetValue<PMCostProjectionByDate.groupByInventoryID>(e.Row, false);
				e.Cache.SetValue<PMCostProjectionByDate.groupByCostCodeID>(e.Row, false);
			}
		}

		protected virtual void _(Events.FieldVerifying<PMDateSensitiveDataRevision, PMDateSensitiveDataRevision.projectID> e)
		{
			if (e.NewValue != null)
			{
				CheckProjectWarning(e.NewValue as int?);
				e.Cancel = true;
			}
		}

		protected virtual void CheckProjectWarning(int? projectID)
		{
			var project = PMProject.PK.Find(this, projectID);

			if (project == null || !project.StatusCode.HasValue)
				return;

			if (StatusCodeHelper.CheckStatus(project.StatusCode, StatusCodes.DateSensitiveActualsIntroduced))
			{
				var exception = new PXSetPropertyException<PMDateSensitiveDataRevision.projectID>(Warnings.RecalculateProjectBalances, PXErrorLevel.Warning);
				Revision.Cache.RaiseExceptionHandling<PMDateSensitiveDataRevision.projectID>(
					Revision.Current,
					project.ContractCD,
					exception);
			}
		}

		protected virtual void _(Events.RowSelected<PMDateSensitiveDataRevision> e)
		{
			if (e.Row != null)
			{
				var projectDefined = e.Row.ProjectID != null;

				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.accountGroups>(Revision.Cache, e.Row, projectDefined && e.Row.AccountGroupID == null);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.period>(Revision.Cache, e.Row, projectDefined);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.startDate>(Revision.Cache, e.Row, projectDefined);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.endDate>(Revision.Cache, e.Row, projectDefined);

				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.groupByProjectTaskID>(Revision.Cache, e.Row, projectDefined);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.groupByAccountGroupID>(Revision.Cache, e.Row, projectDefined);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.groupByInventoryID>(Revision.Cache, e.Row, projectDefined);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.groupByCostCodeID>(Revision.Cache, e.Row, projectDefined);

				var groupByProjectTask = e.Row.GroupByProjectTaskID == true;
				var groupByAccountGroupID = e.Row.GroupByAccountGroupID == true;
				var groupByInventoryID = e.Row.GroupByInventoryID == true;
				var groupByCostCodeID = e.Row.GroupByCostCodeID == true;

				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.projectTaskID>(Revision.Cache, e.Row, projectDefined || groupByProjectTask);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.accountGroupID>(Revision.Cache, e.Row, projectDefined || groupByAccountGroupID);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.inventoryID>(Revision.Cache, e.Row, projectDefined || groupByInventoryID);
				PXUIFieldAttribute.SetEnabled<PMDateSensitiveDataRevision.costCodeID>(Revision.Cache, e.Row, projectDefined || groupByCostCodeID);

				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.year>(Items.Cache, null, projectDefined && e.Row.Period != ProjectDateSensitivePeriod.Day);
				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.quarter>(Items.Cache, null, projectDefined && (e.Row.Period == ProjectDateSensitivePeriod.Quarter || e.Row.Period == ProjectDateSensitivePeriod.Month));
				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.month>(Items.Cache, null, projectDefined && (e.Row.Period == ProjectDateSensitivePeriod.Month));
				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.projectTaskID>(Items.Cache, null, groupByProjectTask);
				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.accountGroupID>(Items.Cache, null, groupByAccountGroupID);
				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.inventoryID>(Items.Cache, null, groupByInventoryID);
				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.costCodeID>(Items.Cache, null, groupByCostCodeID);

				var showQty = IsCurrentBudgetLevelMoreDetailedOrEqual(e.Row);

				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.actualQty>(Items.Cache, null, showQty);
				PXUIFieldAttribute.SetVisible<PMDateSensitiveDataRevisionLine.actualQtyDiff>(Items.Cache, null, showQty);

				zoomIn.SetVisible(projectDefined);
				zoomOut.SetVisible(projectDefined);
				zoomToYear.SetVisible(projectDefined);
				zoomToQuarter.SetEnabled(projectDefined);
				zoomToMonth.SetVisible(projectDefined);
				viewTransactions.SetVisible(projectDefined);
			}
		}

		protected virtual void _(Events.RowSelected<PMDateSensitiveDataRevisionLine> e)
		{
			if (Revision.Current != null)
			{
				var isMaxZoom = Revision.Current.Period == ProjectDateSensitivePeriod.Year && Revision.Current.StartDate == null && Revision.Current.EndDate == null;
				var isMinZoom = Revision.Current.Period == ProjectDateSensitivePeriod.Day;

				zoomIn.SetEnabled(e.Row != null && !isMinZoom);
				zoomOut.SetEnabled(!isMaxZoom);
				viewTransactions.SetEnabled(e.Row != null);
				showChart.SetEnabled(e.Row != null);
				viewTransactions.SetVisible(e.Row != null);
			}
		}
		#endregion

		#region Actions

		public PXAction<PMDateSensitiveDataRevision> viewTransactions;
		[PXUIField(DisplayName = Messages.ViewTransactions, Enabled = false)]
		[PXButton]
		public virtual IEnumerable ViewTransactions(PXAdapter adapter)
		{
			if (Items.Current != null)
			{
				TransactionInquiry graph = CreateInstance<TransactionInquiry>();
				graph.Filter.Current.ProjectID = Items.Current.ProjectID;
				graph.Filter.Current.ProjectTaskID = Items.Current.ProjectTaskID ?? Revision.Current.ProjectTaskID;
				graph.Filter.Current.AccountGroupID = Items.Current.AccountGroupID ?? Revision.Current.AccountGroupID;
				graph.Filter.Current.AccountGroupType = graph.Filter.Current.AccountGroupID == null ? Revision.Current.AccountGroups : null;
				graph.Filter.Current.CostCode = Items.Current.CostCodeID ?? Revision.Current.CostCodeID;
				graph.Filter.Current.InventoryID = Items.Current.InventoryID ?? Revision.Current.InventoryID;
				graph.Filter.Current.IncludeUnreleased = false;

				GetDateRange(Items.Current, out var dateFrom, out var dateTill);

				ProjectAccountingService.NavigateToView(
					graph,
					nameof(graph.Transactions),
					Messages.ViewTransactions,
					DataViewFilter.Create(nameof(PMTran.Date), PXCondition.GT, dateFrom, dateFrom.HasValue && Items.Current.PointNumber > 1),
					DataViewFilter.Create(nameof(PMTran.Date), PXCondition.GE, dateFrom, dateFrom.HasValue && Items.Current.PointNumber == 1),
					DataViewFilter.Create(nameof(PMTran.Date), PXCondition.LE, dateTill)
				);
			}

			return adapter.Get();
		}

		public PXAction<PMDateSensitiveDataRevision> zoomIn;
		[PXUIField(DisplayName ="Zoom In", Enabled = false)]
		[PXButton]
		public virtual IEnumerable ZoomIn(PXAdapter adapter)
		{
			DoZoomIn();

			return adapter.Get();
		}

		protected virtual void DoZoomIn()
		{
			if (Revision.Current == null || Items.Current == null)
				return;

			var newPeriod = Revision.Current.Period switch
			{
				ProjectDateSensitivePeriod.Year => ProjectDateSensitivePeriod.Quarter,
				ProjectDateSensitivePeriod.Quarter => ProjectDateSensitivePeriod.Month,
				ProjectDateSensitivePeriod.Month => ProjectDateSensitivePeriod.Day,
				_ => ProjectDateSensitivePeriod.Day
			};

			if (newPeriod == Revision.Current.Period)
				return;

			DoZoomToPeriod(Revision.Current.Period, newPeriod);
		}

		public PXAction<PMDateSensitiveDataRevision> zoomOut;
		[PXUIField(DisplayName = "Zoom Out", Enabled = false)]
		[PXButton]
		public virtual IEnumerable ZoomOut(PXAdapter adapter)
		{
			DoZoomOut();

			return adapter.Get();
		}

		protected virtual void DoZoomOut()
		{
			if (Revision.Current == null)
				return;

			if (Revision.Current.Period == ProjectDateSensitivePeriod.Year)
			{
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.startDate>(Revision.Current, null);
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.endDate>(Revision.Current, null);

				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.accountGroupID>(Revision.Current, null);
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.projectTaskID>(Revision.Current, null);
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.inventoryID>(Revision.Current, null);
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.costCodeID>(Revision.Current, null);

				return;
			}

			var newPeriod = Revision.Current.Period switch
			{
				ProjectDateSensitivePeriod.Day => ProjectDateSensitivePeriod.Month,
				ProjectDateSensitivePeriod.Month => ProjectDateSensitivePeriod.Quarter,
				ProjectDateSensitivePeriod.Quarter => ProjectDateSensitivePeriod.Year,
				_ => ProjectDateSensitivePeriod.Year
			};

			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.period>(Revision.Current, newPeriod);

			if (Items.Current != null)
			{
				GetDefaultDateRange(Items.Current, out var dateFrom, out var dateTill);

				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.startDate>(Revision.Current, dateFrom);
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.endDate>(Revision.Current, dateTill);
			}
			else
			{
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.startDate>(Revision.Current, null);
				Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.endDate>(Revision.Current, null);
			}
		}

		public PXAction<PMDateSensitiveDataRevision> zoomToYear;
		[PXUIField(DisplayName = "Zoom To Year", Enabled = false)]
		[PXButton]
		public virtual IEnumerable ZoomToYear(PXAdapter adapter)
		{
			DoZoomToPeriod(ProjectDateSensitivePeriod.Year, ProjectDateSensitivePeriod.Quarter);

			return adapter.Get();
		}

		public PXAction<PMDateSensitiveDataRevision> zoomToQuarter;
		[PXUIField(DisplayName = "Zoom To Quarter", Enabled = false)]
		[PXButton]
		public virtual IEnumerable ZoomToQuarter(PXAdapter adapter)
		{
			DoZoomToPeriod(ProjectDateSensitivePeriod.Quarter, ProjectDateSensitivePeriod.Month);

			return adapter.Get();
		}

		public PXAction<PMDateSensitiveDataRevision> zoomToMonth;
		[PXUIField(DisplayName = "Zoom To Month", Enabled = false)]
		[PXButton]
		public virtual IEnumerable ZoomToMonth(PXAdapter adapter)
		{
			DoZoomToPeriod(ProjectDateSensitivePeriod.Month, ProjectDateSensitivePeriod.Day);

			return adapter.Get();
		}

		protected virtual void DoZoomToPeriod(string periodFrom, string periodTo)
		{
			if (Revision.Current == null || Items.Current == null)
				return;

			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.period>(Revision.Current, periodFrom);

			GetDefaultDateRange(Items.Current, out var dateFrom, out var dateTill);

			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.period>(Revision.Current, periodTo);
			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.startDate>(Revision.Current, dateFrom);
			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.endDate>(Revision.Current, dateTill);

			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.accountGroupID>(Revision.Current, Items.Current.AccountGroupID);
			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.projectTaskID>(Revision.Current, Items.Current.ProjectTaskID);
			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.inventoryID>(Revision.Current, Items.Current.InventoryID);
			Revision.Cache.SetValueExt<PMDateSensitiveDataRevision.costCodeID>(Revision.Current, Items.Current.CostCodeID);
		}

		public PXAction<PMDateSensitiveDataRevision> showChart;
		[PXUIField(DisplayName = "Show Chart", Enabled = false)]
		[PXButton]
		public virtual IEnumerable ShowChart(PXAdapter adapter)
		{
			Items.AskExt();

			return adapter.Get();
		}
		#endregion
	}
}
