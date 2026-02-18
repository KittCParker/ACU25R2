using PX.Data;
using System;

namespace PX.Objects.PJ.Common.DAC
{
	[Serializable]
	public class CurrentProject : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : IBqlField { }

		[PXInt]
		public int? ProjectID
		{
			get;
			set;
		}
		#endregion
	}
}
