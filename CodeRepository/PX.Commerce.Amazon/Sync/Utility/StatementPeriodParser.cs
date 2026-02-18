using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Data;
using System;
using System.Linq;

namespace PX.Commerce.Amazon.Sync.Utility
{
	public class StatementPeriodParser : IStatementPeriodParser
	{
		private const string FinancialGroupPeriodSeparator = " - ";

		/// <summary>
		/// Gets or set the value that defines if the open periods are valid for statements.
		/// </summary>
		protected virtual bool IsOpenPeriodValid { get; set; }

		public string PrepareStatementPeriod(DateTime? financialEventGroupStartDate, DateTime? financialEventGroupEndDate)
		{
			if (!financialEventGroupStartDate.HasValue)
				throw new PXArgumentException(nameof(financialEventGroupStartDate), ErrorMessages.ArgumentNullException);

			if (!IsOpenPeriodValid && !financialEventGroupEndDate.HasValue)
				throw new PXArgumentException(nameof(financialEventGroupEndDate), ErrorMessages.ArgumentNullException);

			string endPeriod = financialEventGroupEndDate.HasValue ? financialEventGroupEndDate.Value.ToShortDateString() : AmazonConstants.OpenEndPeriod;

			return $"{financialEventGroupStartDate.Value.ToShortDateString()}{FinancialGroupPeriodSeparator}{endPeriod}";
		}

		public (DateTime StartsFrom, DateTime EndsWith) ParseDatePeriod(string statementPeriod)
		{
			if (string.IsNullOrWhiteSpace(statementPeriod))
				throw new PXArgumentException(nameof(statementPeriod), ErrorMessages.ArgumentNullException);

			var dates = statementPeriod.Split(new string[] { FinancialGroupPeriodSeparator }, StringSplitOptions.None);

			if (IsOpenPeriodValid && DateTime.TryParse(dates[0], out DateTime startsFromOnly))
				return (startsFromOnly, DateTime.MinValue);

			if (!dates.Any() || dates.Length != 2)
				throw new PXException(AmazonMessages.NonOrderFeeDescriptionIsIncorrect);

			if (!DateTime.TryParse(dates[0], out DateTime startsFrom))
				throw new PXException(AmazonMessages.FinancialGroupStartDateCantBeParsed);

			if (!DateTime.TryParse(dates[1], out DateTime endsWith))
				throw new PXException(AmazonMessages.FinancialGroupEndDateCantBeParsed);

			return (startsFrom, endsWith);
		}
	}
}
