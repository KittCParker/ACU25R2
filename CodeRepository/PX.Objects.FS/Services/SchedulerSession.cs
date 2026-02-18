using System;
using System.Collections.Generic;
using PX.Common;
using PX.Data;
using PX.SM;
using PX.Web.UI;


namespace PX.Objects.FS.Services
{
	public class SchedulerSession : PXSessionState
	{
		internal Indexer<SchedulerDatesFilter> PeriodInfos = new Indexer<SchedulerDatesFilter>();
	}
}
