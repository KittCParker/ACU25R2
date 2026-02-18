using System.Collections;
using PX.Data;
using PX.Objects.CS;
using PX.SP;
namespace PX.Objects.AR
{
	public class ARDocumentEnqMultipleBaseCurrencies : PXGraphExtension<ARDocumentEnq>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate IEnumerable documentsDelegate();
		/// Overrides <seealso cref="ARDocumentEnq.documents"/>
		[PXOverride]
		public IEnumerable documents(
			documentsDelegate base_documents) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (Base.Filter.Current.OrgBAccountID == null && !PortalHelper.IsPortalContext())
			{
				return new PXDelegateResult();
			}
			else
			{
				return base_documents();
			}
		}
	}
}
