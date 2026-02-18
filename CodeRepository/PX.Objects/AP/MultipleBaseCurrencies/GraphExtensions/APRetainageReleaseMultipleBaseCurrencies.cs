using System.Collections;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AP
{
	public class APRetainageReleaseMultipleBaseCurrencies : PXGraphExtension<APRetainageRelease>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate IEnumerable documentListDelegate();
		/// Overrides <seealso cref="APRetainageRelease.documentList"/>
		[PXOverride]
		public IEnumerable documentList(
			documentListDelegate base_documentList) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (Base.Filter.Current.OrgBAccountID == null)
			{
				return null;
			}
			else
			{
				return base_documentList();
			}
		}
	}
}
