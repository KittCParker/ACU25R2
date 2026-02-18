using PX.Data;
using PX.Objects.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.CS.GraphExtensions
{
	public class AffectedCarriersByCarrierPluginUpdate : ProcessAffectedEntitiesInPrimaryGraphBase<AffectedCarriersByCarrierPluginUpdate, CarrierPluginMaint, Carrier, CarrierMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.carrierIntegration>();
		}

		#region Overrides
		protected override bool PersistInSameTransaction => false;
		private PXCache<Carrier> carriers => Base.Caches<Carrier>();

		protected override IEnumerable<Carrier> GetAffectedEntities()
		{
			var carriers = new List<Carrier>();
			var plugin = Base.Plugin.Current;

			bool isActiveFlagUpdated = Base.Plugin.Cache.GetStatus(plugin) == PXEntryStatus.Updated &&
				Base.Plugin.Cache.GetValueOriginal<CarrierPlugin.isActive>(plugin) != Base.Plugin.Cache.GetValue<CarrierPlugin.isActive>(plugin);

			if (plugin?.IsActive == false && isActiveFlagUpdated)
			{
				carriers = PXSelect<Carrier,
					Where<Carrier.carrierPluginID, Equal<Required<Carrier.carrierPluginID>>,
					And<Carrier.isExternal, Equal<True>>>>.Select(Base, Base.Plugin.Current.CarrierPluginID).RowCast<Carrier>().ToList();
			}

			return carriers;
		}

		protected override bool EntityIsAffected(Carrier carrier) => true;

		protected override void ProcessAffectedEntity(CarrierMaint carrierMaint, Carrier carrier)
		{
			carrier.IsActive = false;
			carrierMaint.Carrier.Update(carrier);
		}
		#endregion
	}
}
