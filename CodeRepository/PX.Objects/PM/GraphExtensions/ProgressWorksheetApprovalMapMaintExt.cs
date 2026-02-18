using PX.Data;
using PX.Objects.CS;
using PX.Objects.EP;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM.GraphExtensions
{
	public class ProgressWorksheetApprovalMapMaintExt : PXGraphExtension<EPApprovalMapMaint>
	{
		private static IEnumerable<string> Screens =>
			new List<string>
			{
				"PM303000", //Progress Worksheet
			};

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>();
		}

		/// Overrides <seealso cref="EPApprovalMapMaint.GetEntityTypeScreens"/>
		[PXOverride]
		public IEnumerable<string> GetEntityTypeScreens(
			Func<IEnumerable<string>> base_GetEntityTypeScreens)
		{
			return base_GetEntityTypeScreens().Concat(Screens);
		}
	}
}
