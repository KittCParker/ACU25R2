using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;
using System;


namespace PX.Objects.CN.ProjectAccounting.PM.GraphExtensions
{
	[Obsolete]
	public class TemplateMaintExt : PXGraphExtension<TemplateMaint>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.construction>();
        }
	}
}
