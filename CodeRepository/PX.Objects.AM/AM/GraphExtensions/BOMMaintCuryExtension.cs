using PX.Data;
using PX.Objects.AM;
using PX.Objects.CS;

namespace PX.Objects
{
	public class BOMMaintCuryExtension : PXGraphExtension<BOMMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXBool()]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Warehouse", Visibility = PXUIVisibility.Invisible)]
		public virtual void _(Events.CacheAttached<DefaultBomLevels.warehouse> e)
		{
		}
	}
}
