using PX.Data;
using System;
using System.Linq;

namespace PX.Objects.CA
{
	public class CABankFeedStatementStartDay : PXIntListAttribute
	{
		private static int[] days = Enumerable.Range(1, 31).ToArray();
		private static string[] dayLabels = Enumerable.Range(1, 31).Select(i => i.ToString()).ToArray();
		private static int[] daysOfWeek = Enumerable.Range(1, 7).ToArray();
		private static string[] dayOfWeekLabels = {Messages.Sunday, Messages.Monday, Messages.Tuesday,
			Messages.Wednesday, Messages.Thursday, Messages.Friday, Messages.Saturday
		};

		Type statementPeriodField;
		public CABankFeedStatementStartDay(Type periodField)
		{
			statementPeriodField = periodField;
		}

		public override void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			string statementPeriod = sender.GetValue(e.Row, statementPeriodField.Name) as string;

			int[] allowedValues = new int[0];
			string[] allowedLabels = new string[0];

			if (statementPeriod == CABankFeedStatementPeriod.Month)
			{
				allowedValues = days;
				allowedLabels = dayLabels;
			}
			else if (statementPeriod == CABankFeedStatementPeriod.Week)
			{
				allowedValues = daysOfWeek;
				allowedLabels = dayOfWeekLabels;
			}
			else if(statementPeriod == CABankFeedStatementPeriod.Day)
			{
				allowedValues = new int[] { 1 };
				allowedLabels = new string[] { "1" };
			}

			_AllowedValues = allowedValues;
			_AllowedLabels = allowedLabels;
			base.FieldSelecting(sender, e);
		}
	}
}
