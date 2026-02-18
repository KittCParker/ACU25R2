using PX.Commerce.Core;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Commerce.Objects
{
	public class FeaturesMaintCommerceExt : PXGraphExtension<FeaturesMaint>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		public SelectFrom<BCEntity>.View Entities;

		protected virtual void _(Events.RowPersisted<FeaturesSet> e)
		{
			if (e.Row == null) return;
			bool anyChanges = false;

			foreach (BCEntity entity in Entities.Select())
			{
				EntityInfo requiredEntity = ConnectorHelper.GetConnectorEntity(entity.ConnectorType, entity.EntityType);

				if (requiredEntity?.AcumaticaFeaturesSet == null || GetPropertyStatusByName(e.Cache, e.Row, requiredEntity.AcumaticaFeaturesSet.Name))
					continue;

				entity.IsActive = false;
				var updatedRow = Entities.Cache.Update(entity);

				if (e.TranStatus == PXTranStatus.Open)
				{
					Entities.Cache.PersistUpdated(updatedRow);
				}
			}
		}

		private bool GetPropertyStatusByName(PXCache cache, FeaturesSet row, string propertyName)
		{
			return (bool)cache.GetValue(row, propertyName);
		}
	}
}
