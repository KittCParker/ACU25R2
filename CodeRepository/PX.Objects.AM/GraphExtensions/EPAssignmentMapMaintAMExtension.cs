using PX.Data;
using PX.Objects.EP;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM.GraphExtensions
{
    public class EPAssignmentMapMaintAMExtension : PXGraphExtension<EPAssignmentMapMaint>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturingECC>();
        }

        /// Overrides <seealso cref="EPAssignmentMapMaint.GetEntityTypeScreens"/>
        [PXOverride]
        public IEnumerable<string> GetEntityTypeScreens(
            Func<IEnumerable<string>> base_GetEntityTypeScreens)
        {
            var list = base_GetEntityTypeScreens().ToList();
            if (list != null)
            {
                list.Add("AM210000");
                list.Add("AM215000");
            }
            return list;
        }
    }
}
