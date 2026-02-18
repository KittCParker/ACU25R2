using System;
using System.Globalization;
using PX.Data;

namespace PX.Objects.PM
{
	/// <summary>
	/// Abstract attribute for date part.
	/// </summary>
	public abstract class PMDatePartAttribute : PXEventSubscriberAttribute, IPXRowInsertingSubscriber, IPXRowUpdatedSubscriber
	{
		private string _dateFieldName;

		public PMDatePartAttribute(Type dateFieldType)
		{
			if (dateFieldType == null)
				throw new ArgumentNullException(nameof(dateFieldType));

			var dateFieldTypeName = dateFieldType.Name;

			_dateFieldName = char.ToUpper(dateFieldTypeName[0]) + dateFieldTypeName.Substring(1);
		}

		public virtual void RowInserting(PXCache sender, PXRowInsertingEventArgs e)
		{
			UpdateDatePartValue(sender, e.Row);
		}

		public virtual void RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			UpdateDatePartValue(sender, e.Row);
		}

		protected virtual void UpdateDatePartValue(PXCache sender, object row)
		{
			PXCache pXCache = sender.Graph.Caches[_BqlTable];

			var oDate = pXCache.GetValue(row, _dateFieldName);
			if (oDate != null)
			{
				DateTime date = (DateTime)oDate;

				var newValue = GetDatePartValue(date);
				if (newValue != null)
				{
					pXCache.SetValue(row, _FieldName, newValue);
				}
			}
		}

		protected abstract object GetDatePartValue(DateTime dt);
	}

	/// <summary>
	/// Attribute for week of the month.
	/// </summary>
	public sealed class PMWeekOfTheMonthAttribute : PMDatePartAttribute
	{
		public PMWeekOfTheMonthAttribute(Type dateField) : base(dateField) { }

		protected override object GetDatePartValue(DateTime dt)
			=> GetWeekOfMonth(dt);

		public static int GetWeekOfMonth(DateTime date)
			=> PMWeekOfTheYearAttribute.GetWeekOfYear(date) - PMWeekOfTheYearAttribute.GetWeekOfYear(new DateTime(date.Year, date.Month, 1)) + 1;
	}

	/// <summary>
	/// Attribute for week of the year.
	/// </summary>
	public sealed class PMWeekOfTheYearAttribute : PMDatePartAttribute
	{
		public PMWeekOfTheYearAttribute(Type dateField) : base(dateField) { }

		protected override object GetDatePartValue(DateTime dt)
			=> GetWeekOfYear(dt);

		public static int GetWeekOfYear(DateTime date)
			=> CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(date,
					CultureInfo.CurrentCulture.DateTimeFormat.CalendarWeekRule,
					CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek);
	}

	/// <summary>
	/// Attribute for quartet of the year.
	/// </summary>
	public sealed class PMQuartetOfTheYearAttribute : PMDatePartAttribute
	{
		public PMQuartetOfTheYearAttribute(Type dateField) : base(dateField) { }

		protected override object GetDatePartValue(DateTime dt)
			=> GetQuarterByDate(dt);

		public static int GetQuarterByDate(DateTime dt)
			=> (dt.Month - 1) / 3 + 1;
	}

}
