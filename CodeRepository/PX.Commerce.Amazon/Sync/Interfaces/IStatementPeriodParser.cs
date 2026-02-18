using System;

namespace PX.Commerce.Amazon.Sync.Interfaces
{
	public interface IStatementPeriodParser
	{
		(DateTime StartsFrom, DateTime EndsWith) ParseDatePeriod(string statementPeriod);

		string PrepareStatementPeriod(DateTime? financialEventGroupStartDate, DateTime? financialEventGroupEndDate);
	}
}
