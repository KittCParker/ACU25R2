using PX.Data;
using PX.Objects.CR;
using PX.Objects.PM;
using System;
using PX.Objects.AM.CacheExtensions;

namespace PX.Objects.AM.GraphExtensions
{
    public class RegisterEntryAMExtension : PXGraphExtension<RegisterEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
        }

        /// Overrides <seealso cref="RegisterEntry.CreateTransaction(RegisterEntry.CreatePMTran)"/>
        [PXOverride]
        public PMTran CreateTransaction(RegisterEntry.CreatePMTran createPMTran,
            Func<RegisterEntry.CreatePMTran, PMTran> base_CreateTransaction)
        {
            var timeActExt = PXCache<PMTimeActivity>.GetExtension<PMTimeActivityExt>(createPMTran.TimeActivity);
            if(timeActExt != null && timeActExt.AMIsProd == true)
            {
                return null;
            }

            return base_CreateTransaction(createPMTran);
        }
    }
}
