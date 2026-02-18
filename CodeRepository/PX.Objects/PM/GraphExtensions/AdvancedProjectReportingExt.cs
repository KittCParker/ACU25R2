using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class AdvancedProjectReportingExt : PXGraphExtension<FeaturesMaint>
	{

		protected virtual void _(Events.FieldVerifying<FeaturesSet, FeaturesSet.projectDataCollection> e)
		{
			if ((bool?)e.NewValue == true && (bool?)e.OldValue == false)
			{
				if (!IsAllowedSqlDialect())
				{
					e.NewValue = e.OldValue;
					throw new PXSetPropertyException(Messages.ProjectDataCollectionFeatureSqlDialectError, PXUIFieldAttribute.GetDisplayName<FeaturesSet.projectDataCollection>(e.Cache));
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<FeaturesSet, FeaturesSet.projectDataCollection> e)
		{
			var enableAdvancedProjectReporting = (bool?)e.NewValue == true && IsAllowedSqlDialect();
			if ((bool?)e.Cache.GetValue<FeaturesSet.advancedProjectReporting>(e.Row) != enableAdvancedProjectReporting)
			{
				e.Cache.SetValueExt<FeaturesSet.advancedProjectReporting>(e.Row, enableAdvancedProjectReporting);
			}

			PXFieldState projectDataCollectionState = e.Cache.GetStateExt<FeaturesSet.projectDataCollection>(e.Row) as PXFieldState;

			if (
				projectDataCollectionState != null
				&& projectDataCollectionState.ErrorLevel != PXErrorLevel.Error
				&& ((bool?)projectDataCollectionState.Value).GetValueOrDefault() == true
			)
			{
				e.Cache.RaiseExceptionHandling<FeaturesSet.projectDataCollection>(e.Row, e.Row.ProjectDataCollection,
					new PXSetPropertyException<FeaturesSet.projectDataCollection>(Messages.ProjectDataCollectionFeatureWarning, PXErrorLevel.Warning));
			}
		}

		private static bool IsAllowedSqlDialect()
		{
			return PXDatabase.Provider.SqlDialect.DialectType != DbServices.Model.Native.SqlDialect.MySql;
		}
	}
}
