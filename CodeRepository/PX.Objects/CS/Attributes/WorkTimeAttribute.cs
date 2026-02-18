#nullable enable
using PX.Common;
using PX.Data;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CS.Services.WorkTimeCalculation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PX.Objects.CS
{
	[PXInt]
	[PXDBInt]
	[PXDefault(MessagesNoPrefix.Disabled)] // PXDefault is for UI only. FieldUpdating will handle string->int properly.
	public class WorkTimeAttribute : PXEntityAttribute, IPXFieldSelectingSubscriber, IPXFieldUpdatingSubscriber, IPXDependsOnFields
	{
		public Type? AvailabilityField { get; set; }

		public IBqlSearch SearchCalendarId { get; }
		public BqlCommand SearchCalendarIdBqlCommand { get; }

		protected virtual string DisplayFormat => "{0:000}{1:00}{2:00}";
		protected virtual string DisabledText => PXMessages.LocalizeNoPrefix(MessagesNoPrefix.Disabled);
		protected virtual string InputMask => PXMessages.LocalizeNoPrefix(MessagesNoPrefix.WorkTimeMask);
		protected virtual int InputMaskLength => InputMask.Count(c => c.IsIn('#', '0'));
		protected virtual Regex ParsePattern { get; } = new Regex(@"(?<days>[\d| ]{1,3})(?<hours>[\d| ]{0,2})(?<minutes>[\d| ]{0,2})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

		public WorkTimeAttribute(Type calendarIdSearch)
		{
			// ReSharper disable VirtualMemberCallInConstructor
			SearchCalendarId           = GetCalendarIdSearchCommand(calendarIdSearch);
			SearchCalendarIdBqlCommand = (BqlCommand) SearchCalendarId;
			// ReSharper enable VirtualMemberCallInConstructor
		}

		protected virtual IBqlSearch GetCalendarIdSearchCommand(Type calendarIdSearch)
		{
			return calendarIdSearch switch
			{
				null => throw new ArgumentNullException(nameof(calendarIdSearch)),

				_ when typeof(IBqlSearch).IsAssignableFrom(calendarIdSearch)
					=> (IBqlSearch) BqlCommand.CreateInstance(calendarIdSearch),

				_ when calendarIdSearch.IsNested && typeof(IBqlField).IsAssignableFrom(calendarIdSearch)
					=> (IBqlSearch) BqlCommand.CreateInstance(typeof(Search<>), calendarIdSearch),

				_ => throw new PXArgumentException(nameof(calendarIdSearch), ErrorMessages.CantCreateForeignKeyReference, calendarIdSearch)
			};
		}

		public virtual void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			WorkTimeInfo? workTimeInfo;
			if (IsAvailable(sender, e.Row))
			{
				if (e.ReturnValue is int intValue
				 && TryGetWorkTimeCalculator(sender.Graph, e.Row) is { IsValid: true } calculator)
				{
					var span = TimeSpan.FromMinutes(intValue);
					var workTimeSpan = calculator.ToWorkTimeSpan(span);
					workTimeInfo = WorkTimeInfo.FromWorkTimeSpan(workTimeSpan);
				}
				else
				{
					workTimeInfo = WorkTimeInfo.Empty;
				}
			}
			else
			{
				workTimeInfo = null;
			}

			e.ReturnState = GetFieldState(workTimeInfo);
		}

		public virtual void FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			e.NewValue = e.NewValue switch
			{
				int value => value,
				string value
					when TryParseWorkTimeInfo(value) is { } workTimeSpan
					  && TryGetWorkTimeCalculator(sender.Graph, e.Row) is { IsValid: true } calculator
					=> (int) calculator.ToWorkTimeSpan(workTimeSpan).TotalMinutes,
				_ => 0,
			};
		}

		protected virtual WorkTimeInfo? TryParseWorkTimeInfo(string value)
		{
			if (ParsePattern.Match(value) is { Success: true } success)
			{
				var days = success.Groups["days"].Value.Replace(' ', '0');
				var hours = success.Groups["hours"].Value.Replace(' ', '0');
				var minutes = success.Groups["minutes"].Value.Replace(' ', '0');

				return new WorkTimeInfo(
					string.IsNullOrEmpty(days) ? 0 : int.Parse(days),
					string.IsNullOrEmpty(hours) ? 0 : int.Parse(hours),
					string.IsNullOrEmpty(minutes) ? 0 : int.Parse(minutes)
				);
			}

			return null;
		}

		protected virtual IWorkTimeCalculator? TryGetWorkTimeCalculator(PXGraph graph, object? row)
		{
			if (TryGetCalendarId(graph, row) is { } calendarId)
				return WorkTimeCalculatorProvider.GetWorkTimeCalculator(calendarId);

			return null;
		}

		protected virtual string? TryGetCalendarId(PXGraph graph, object? row)
		{
			if (row == null)
				return null;

			var view = graph.TypedViews.GetView(SearchCalendarIdBqlCommand, false);
			var obj  = view.SelectSingleBound(new[] { row });
			if (obj == null)
				return null;

			var itemType = BqlCommand.GetItemType(SearchCalendarId.GetField());
			if (itemType == null)
				return null;

			var item = PXResult.Unwrap(obj, itemType);
			if (item == null)
				return null;

			var cache = graph.Caches[itemType];
			var field = cache.GetField(SearchCalendarId.GetField());

			return cache.GetValue(item, field) as string;
		}

		protected virtual bool IsAvailable(PXCache sender, object? row)
		{
			return sender.Graph is PXGenericInqGrph
				|| AvailabilityField is null
				|| row is not null && sender.GetValue(row, AvailabilityField) is true;
		}

		protected virtual PXStringState GetFieldState(WorkTimeInfo? workTimeInfo)
		{
			var newState =(PXStringState)PXStringState.CreateInstance(
				null, length: InputMaskLength, isUnicode: null, fieldName: FieldName,
				isKey: IsKey, null, inputMask: InputMask, allowedValues: null,
				allowedLabels: null, exclusiveValues: null, defaultValue: null, neutralLabels: null);

			if (workTimeInfo is { } wt)
			{
				newState.Value = string.Format(DisplayFormat, wt.Workdays, wt.Hours, wt.Minutes);
			}
			else
			{
				newState.Enabled   = false;
				newState.InputMask = string.Empty;
				newState.Length    = DisabledText.Length;
				newState.Value     = DisabledText;
			}

			return newState;
		}

		public ISet<Type> GetDependencies(PXCache cache)
		{
			var dependencies = new HashSet<Type>();
			if (AvailabilityField is not null)
				dependencies.Add(AvailabilityField);
			return dependencies;
		}

	}
}
