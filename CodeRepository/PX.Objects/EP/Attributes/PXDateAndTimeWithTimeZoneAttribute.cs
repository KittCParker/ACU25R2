using System;
using PX.Data;
using PX.Common;
using System.Linq;

namespace PX.Objects.EP
{
	/// <summary>
	/// Date and Time are displayed and modified depending on the TimeZone.
	/// </summary>
	public class PXDateAndTimeWithTimeZoneAttribute : PXDateAndTimeAttribute
	{
		private readonly Type _dateType;
		private readonly Type _timeZoneType;
		private string _displayNameDate = null;
		private string _displayNameTime = null;

		/// <summary>Gets or sets the display name for the input control that represents date.</summary>
		public string DisplayNameDate
		{
			get { return _displayNameDate; }
			set { _displayNameDate = value; }
		}

		/// <summary>Gets or sets the display name for the input control that represents time.</summary>
		public string DisplayNameTime
		{
			get { return _displayNameTime; }
			set { _displayNameTime = value; }
		}

		public PXDateAndTimeWithTimeZoneAttribute(Type dateType, Type timeZoneType)
		{
			_dateType = dateType;
			_timeZoneType = timeZoneType;
		}

		public override void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			base.FieldSelecting(sender, e);

			var dateField = sender.Graph.Caches[sender.GetItemType()].GetBqlField(_dateType.Name);
			var dateValue = sender.GetValue(e.Row, dateField.Name);

			var timeZoneField = sender.Graph.Caches[sender.GetItemType()].GetBqlField(_timeZoneType.Name);
			var timeZoneValue = sender.GetValue(e.Row, timeZoneField.Name);

			if (dateValue == null)
			{
				return;
			}

			if (timeZoneValue == null)
			{
				e.ReturnValue = dateValue;
				return;
			}

			e.ReturnValue = GetTimeZoneAdjustedActivityDate((DateTime)dateValue, timeZoneValue.ToString());
		}

		public static DateTime GetTimeZoneAdjustedActivityDate(DateTime date, string timeZoneId)
		{
			DateTime activityDate = date;
			PXTimeZoneInfo timeZoneInfo = PXTimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
			PXTimeZoneInfo localTimaZone = LocaleInfo.GetTimeZone();

			if (timeZoneInfo != null && timeZoneInfo.Id != localTimaZone.Id)
			{
				DateTime activityDateUtc = PXTimeZoneInfo.ConvertTimeToUtc(activityDate, localTimaZone);
				activityDate = PXTimeZoneInfo.ConvertTimeFromUtc(activityDateUtc, timeZoneInfo);
			}

			return activityDate;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Graph.FieldSelecting.RemoveHandler(sender.GetItemType(), _FieldName + DATE_FIELD_POSTFIX, Date_FieldSelecting);
			sender.Graph.FieldSelecting.RemoveHandler(sender.GetItemType(), _FieldName + TIME_FIELD_POSTFIX, Time_FieldSelecting);

			sender.Graph.FieldSelecting.AddHandler(sender.GetItemType(), _FieldName + DATE_FIELD_POSTFIX, Date_DisplayName);
			sender.Graph.FieldSelecting.AddHandler(sender.GetItemType(), _FieldName + TIME_FIELD_POSTFIX, Time_DisplayName);
			
		}

		public void Date_DisplayName(PXCache sender, PXFieldSelectingEventArgs e)
		{
			Date_FieldSelecting(sender, e);
			PXFieldState state = (PXFieldState)e.ReturnState;
			if (state != null)
			{
				var attributes = sender.GetAttributes(e.Row, _FieldName).OfType<PXDateAndTimeWithTimeZoneAttribute>();
				foreach (PXDateAndTimeWithTimeZoneAttribute attr in attributes)
				{
					if (attr != null && attr._displayNameDate != null)
					{
						// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod DisplayName cannot be constant
						// Acuminator disable once PX1051 NonLocalizableString DisplayName cannot be constant
						state.DisplayName = PXLocalizer.Localize(attr._displayNameDate, sender.BqlTable.FullName);
					}
				}

				e.ReturnState = state;
			}
		}

		public void Time_DisplayName(PXCache sender, PXFieldSelectingEventArgs e)
		{
			Time_FieldSelecting(sender, e);
			PXFieldState state = (PXFieldState)e.ReturnState;
			if (state != null)
			{
				var attributes = sender.GetAttributes(e.Row, _FieldName).OfType<PXDateAndTimeWithTimeZoneAttribute>();
				foreach (PXDateAndTimeWithTimeZoneAttribute attr in attributes)
				{
					if (attr != null && attr._displayNameTime != null)
					{
						// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod DisplayName cannot be constant
						// Acuminator disable once PX1051 NonLocalizableString DisplayName cannot be constant
						state.DisplayName = PXLocalizer.Localize(attr._displayNameTime, sender.BqlTable.FullName);
					}
				}

				e.ReturnState = state;
			}
		}
	}
}
