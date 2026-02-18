using PX.Payroll.Proxy;
using PX.Payroll.Data;

namespace PX.Objects.PR
{
    public class PRStateObserver : IStaticImplicitDynamicSettingsUpdateObserver
    {
        private PRStateObserver() { }

        public void DynamicSettingsUpdated()
        {
            PRSubnationalEntity.ClearCachedEntities();
        }
    }
}
