using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using System.Linq;

namespace PX.Objects.SO.GraphExtensions.INSiteMaintExt
{
	public class SOOrchestration : PXGraphExtension<INSiteMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.orderOrchestration>();
		}

		protected virtual void _(Events.FieldVerifying<INSite, INSite.active> e)
		{
			if (e.Row == null || (bool?)e.NewValue == true)
				return;

			bool error = SelectFrom<SOOrchestrationPlan>
								.Where<SOOrchestrationPlan.sourceSiteID.IsEqual<@P.AsInt>
									.And<SOOrchestrationPlan.strategy.IsEqual<OrchestrationStrategies.warehousePriority>>
									.And<SOOrchestrationPlan.isActive.IsEqual<True>>>
										.View.Select(Base, e.Row.SiteID).Any();

			if (error == false)
			{
				error = SelectFrom<SOOrchestrationPlanLine>.
										InnerJoin<SOOrchestrationPlan>
											.On<SOOrchestrationPlanLine.planID.IsEqual<SOOrchestrationPlanLine.planID>>
										.Where<SOOrchestrationPlan.isActive.IsEqual<True>
											.And<SOOrchestrationPlanLine.targetSiteID.IsEqual<@P.AsInt>>>
												.View.Select(Base, e.Row.SiteID).Any();
			}

			if (error)
				throw new PXSetPropertyException<INSite.active>(Messages.UsedInOrchestrationPlan, PXErrorLevel.Error);
		}
	}
}
