using PX.Api.ContractBased.Models;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public sealed class ReportedDateToLocalDate<Date, TimeZoneID> : BqlFormulaEvaluator<Date, TimeZoneID>, IBqlOperand
		where Date : IBqlField
		where TimeZoneID : IBqlField
	{
		public override object Evaluate(PXCache cache, object item, Dictionary<Type, object> pars)
		{
			DateTime? date = pars[typeof(Date)] as DateTime?;
			if (date != null)
			{
				string timeZoneID = pars[typeof(TimeZoneID)] as string;
				PXTimeZoneInfo timeZoneLocal = LocaleInfo.GetTimeZone();
				PXTimeZoneInfo timeZoneReported = PXTimeZoneInfo.FindSystemTimeZoneById(timeZoneID);

				if (timeZoneReported != null && timeZoneLocal != null)
				{
					DateTime dateUtc = PXTimeZoneInfo.ConvertTimeToUtc(date.Value, timeZoneReported);
					date = PXTimeZoneInfo.ConvertTimeFromUtc(dateUtc, timeZoneLocal);
				}
			}

			return date;
		}
	}
}
