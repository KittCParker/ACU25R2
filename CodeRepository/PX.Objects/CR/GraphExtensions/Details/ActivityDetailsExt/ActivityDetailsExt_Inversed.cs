using System;
using PX.Data;
using PX.SP;

namespace PX.Objects.CR.Extensions
{
	public abstract class ActivityDetailsExt_Inversed_Actions<TActivityDetailsExt, TGraph, TPrimaryEntity>
		: ActivityDetailsExt_Actions<
			TActivityDetailsExt,
			TGraph,
			TPrimaryEntity,
			PMCRActivity,
			PMCRActivity.noteID>
		where TActivityDetailsExt : ActivityDetailsExt_Inversed<TGraph, TPrimaryEntity>, IActivityDetailsExt
		where TGraph : PXGraph, new()
		where TPrimaryEntity : class, IBqlTable, INotable, new()
	{
	}

	public abstract class ActivityDetailsExt_Inversed<TGraph, TPrimaryEntity>
		: ActivityDetailsExt<
			TGraph,
			TPrimaryEntity,
			PMCRActivity,
			PMCRActivity.noteID>
		where TGraph : PXGraph, new()
		where TPrimaryEntity : class, IBqlTable, INotable, new()
	{
		public override Type GetOrderByClause() => typeof(OrderBy<Desc<PMCRActivity.timeActivityCreatedDateTime>>);

		public override Type GetClassConditionClause() => typeof(Where<PMCRActivity.classID, IsNull, Or<PMCRActivity.classID, GreaterEqual<Zero>>>);

		public override Type GetPrivateConditionClause() => PortalHelper.IsPortalContext()
			? typeof(Where<PMCRActivity.isPrivate.IsNull.Or<PMCRActivity.isPrivate.IsEqual<False>>>)
			: null;
	}
}
