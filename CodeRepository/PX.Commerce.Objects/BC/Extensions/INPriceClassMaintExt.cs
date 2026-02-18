using PX.Commerce.Core;
using PX.Data;
using PX.Objects.IN;

namespace PX.Commerce.Objects
{
	public class BCINPriceClassMaintExt : PXGraphExtension<INPriceClassMaint>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		//Sync Time 
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PX.Commerce.Core.BCSyncExactTime()]
		public void INPriceClass_LastModifiedDateTime_CacheAttached(PXCache sender) { }
	}
}
