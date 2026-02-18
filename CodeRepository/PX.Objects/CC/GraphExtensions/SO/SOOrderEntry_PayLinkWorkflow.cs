using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Objects.CC.GraphExtensions
{
	public class SOOrderEntry_PayLinkWorkflow : PXGraphExtension<SOOrderEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.acumaticaPayments>();
		}

		public sealed override void Configure(PXScreenConfiguration config)
		{
			var conf = config.GetScreenConfigurationContext<SOOrderEntry, SOOrder>();
			conf.UpdateScreenConfigurationFor(i => i.WithActions(actions =>
				actions.Add<SOOrderEntryPayLink>(e => e.createLink, c => c.MassProcessingScreen<SOCreateShipment>())
			));
		}
	}
}
