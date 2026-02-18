using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Subcontracts.SC.Graphs;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.Extensions;
using PX.Objects.PO;

namespace PX.Objects.AP.GraphExtensions
{
	public class AffectedSubcontractsByAPRelease : ProcessAffectedEntitiesInPrimaryGraphBase<AffectedSubcontractsByAPRelease, APReleaseProcess, POOrder, SubcontractEntry>
	{
		#region Overrides

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();
		}
		protected override bool PersistInSameTransaction => true;

		protected override bool EntityIsAffected(POOrder entity)
		{
			var cache = Base.Caches<POOrder>();
			int? linesToCloseCntrOldValue = (int?)cache.GetValueOriginal<POOrder.linesToCloseCntr>(entity),
				linesToCompleteCntrOldValue = (int?)cache.GetValueOriginal<POOrder.linesToCompleteCntr>(entity);
			return
				(!Equals(linesToCloseCntrOldValue, entity.LinesToCloseCntr)
				|| !Equals(linesToCompleteCntrOldValue, entity.LinesToCompleteCntr))
				&& (linesToCloseCntrOldValue == 0 || linesToCompleteCntrOldValue == 0
				|| entity.LinesToCloseCntr == 0 || entity.LinesToCompleteCntr == 0);
		}

		protected override IEnumerable<POOrder> GetAffectedEntities()
			=> base.GetAffectedEntities().Where(x => x.OrderType == POOrderType.RegularSubcontract);

		protected override void ProcessAffectedEntity(SubcontractEntry primaryGraph, POOrder entity)
		{
			primaryGraph.UpdateDocumentState(entity);
		}

		protected override POOrder ActualizeEntity(SubcontractEntry primaryGraph, POOrder entity)
			=> PXSelect<POOrder,
				Where<POOrder.orderType, Equal<Required<POOrder.orderType>>,
					And<POOrder.orderNbr, Equal<Required<POOrder.orderNbr>>>>>
				.Select(primaryGraph, entity.OrderType, entity.OrderNbr);

		#endregion
	}
}
