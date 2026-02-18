using System;
using System.Collections.Generic;

namespace PX.Objects.FA.DepreciationMethods.Parameters
{
	/// <exclude/>
	public class SLMethodAdditionParameters : AdditionParameters
	{
		public DateTime PlacedInServiceDate;
		public HashSet<string> SuspendedPeriodIDs;
	}
}
