using PX.Data;

namespace PX.Objects.PM.ChangeRequest.GraphExtensions
{
	public class ChangeRequestEntryExt : PXGraphExtension<ChangeRequestEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.costCodes>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		protected virtual void _(Events.CacheAttached<PMChangeRequestLine.costCodeID> e) { }
	}
}
