using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.FS.Interfaces
{
	internal interface ISchedulerDataHandler
	{
		SchedulerDatesFilter LoadDatesFilter(string screenId);
		void StoreDatesFilter(SchedulerDatesFilter filter, string screenId);
	}
}
