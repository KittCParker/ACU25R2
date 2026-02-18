using System.Collections;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AR
{
	public class ARRetainageReleaseMultipleBaseCurrencies : PXGraphExtension<ARRetainageRelease>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate IEnumerable documentListDelegate();
		/// Overrides <seealso cref="ARRetainageRelease.documentList"/>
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
