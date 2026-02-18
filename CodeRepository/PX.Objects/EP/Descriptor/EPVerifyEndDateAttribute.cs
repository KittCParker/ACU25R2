using PX.Common;
using PX.Data;
using System;

namespace PX.Objects.EP
{
	public class EPVerifyEndDateAttribute : PXVerifyEndDateAttribute, IPXFieldVerifyingSubscriber, IPXRowInsertedSubscriber
	{
		public EPVerifyEndDateAttribute(Type startDateField) :
			base(startDateField) { }

		void IPXRowInsertedSubscriber.RowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			DateTime? startDateTime = (DateTime?)sender.GetValue(e.Row, _startDateField);
			DateTime? endDateTime = (DateTime?)sender.GetValue(e.Row, _FieldName);

			try
			{
				Verifying(sender, e.Row, startDateTime, endDateTime, _startDateField, endDateTime);
			}
			catch (PXSetPropertyException ex)
			{
				sender.RaiseExceptionHandling(_FieldName, e.Row, endDateTime?.ToShortDateString(), ex);
			}
		}

		protected override void Verifying(PXCache sender, object row, DateTime? startDateTime, DateTime? endDateTime, string fieldName, DateTime? newValue)
		{
			if (
				startDateTime != null
				&& endDateTime != null
				&& startDateTime?.Date > endDateTime?.Date
			)
			{
				if (AllowAutoChange)
				{
					sender.SetValueExt(row, fieldName, newValue);

					if (newValue?.Date < PXTimeZoneInfo.Now.Date)
					{
						return;
					}

					if (AutoChangeWarning)
						sender.RaiseExceptionHandling(
							fieldName,
							row,
							endDateTime,
							new PXSetPropertyException(
								InfoMessages.ChangedAutomatically,
								PXErrorLevel.Warning,
								$"[{fieldName}]",
								newValue?.ToShortDateString()
							)
						);
				}
				else if (fieldName == _FieldName) // start date changed
				{
					throw new PXSetPropertyException(
						ErrorMessages.StartDateGreaterThanEndDate,
						PXUIFieldAttribute.GetDisplayName(sender, _startDateField),
						$"[{_FieldName}]",
						endDateTime?.ToShortDateString());
				}
				else
				{
					throw new PXSetPropertyException(
						ErrorMessages.EndDateLessThanStartDate,
						$"[{_FieldName}]",
						PXUIFieldAttribute.GetDisplayName(sender, _startDateField),
						startDateTime?.ToShortDateString());
				}
			}
		}
	}
}