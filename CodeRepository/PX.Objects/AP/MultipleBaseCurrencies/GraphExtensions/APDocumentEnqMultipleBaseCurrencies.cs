using System.Collections;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AP
{
	public class APDocumentEnqMultipleBaseCurrencies : PXGraphExtension<APDocumentEnq>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate IEnumerable documentsDelegate();

		/// Overrides <seealso cref="APDocumentEnq.documents"/>
		[PXOverride]
		public IEnumerable documents(
			documentsDelegate base_documents) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (Base.Filter.Current.OrgBAccountID == null)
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
