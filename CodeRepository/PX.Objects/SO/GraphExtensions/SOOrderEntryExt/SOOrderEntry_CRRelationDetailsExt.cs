using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	/// <inheritdoc/>
	public class SOOrderEntry_CRRelationDetailsExt : CRRelationDetailsExt<SOOrderEntry, SOOrder, SOOrder.noteID>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.customerModule>();

		#region Events

		[CRRoleTypeList.ShortList]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<CRRelation.role> e) { }

		#endregion
	}
}
