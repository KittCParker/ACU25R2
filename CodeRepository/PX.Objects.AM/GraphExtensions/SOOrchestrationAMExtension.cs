using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;
using PX.Objects.SO.GraphExtensions.SOOrderEntryExt;
using System;
using PX.Objects.AM.CacheExtensions;

namespace PX.Objects.AM.GraphExtensions
{
	public class SOOrchestrationAMExtension : PXGraphExtension<SOOrchestration, SOOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.orderOrchestration>()
											&& PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		/// Overrides <seealso cref="SOOrchestration.IsRestrictedForOrchestration(SOLine)"/>
		[PXOverride]
		public bool IsRestrictedForOrchestration(SOLine line,
			Func<SOLine, bool> base_IsRestrictedForOrchestration)
		{
			return base_IsRestrictedForOrchestration(line) || Base.Transactions.Cache.GetExtension<SOLineExt>(line)?.AMProdCreate == true;
		}
	}
}
