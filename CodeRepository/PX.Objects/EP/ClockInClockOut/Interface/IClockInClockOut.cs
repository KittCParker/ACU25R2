using PX.Common;
using System;
using System.Collections.Generic;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public interface IClockInClockOut
	{
		public Type DbTable { get; }
		public string NoteIdField { get; }
		public Guid? SelectEntityID(Dictionary<string, string> fields);
		public TimeLogData GetTimeLogData(Guid? noteID);
	}
}
