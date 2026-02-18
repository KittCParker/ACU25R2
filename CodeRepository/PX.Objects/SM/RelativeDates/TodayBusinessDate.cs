using System;
using PX.Data;
using PX.Common;

namespace PX.Objects.SM
{
	public class TodayBusinessDate : ITodayUtc
	{
		public DateTime TodayUtc
		{
			get
			{
				DateTime? today = PXContext.GetBusinessDate() ?? PXTimeZoneInfo.Now;

				return today.Value.Date;
			}
		}
	}
}
