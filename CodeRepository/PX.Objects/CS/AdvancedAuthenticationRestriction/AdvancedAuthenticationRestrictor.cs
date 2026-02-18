using PX.Common;
using PX.Data;
using System;

namespace PX.Objects.CS
{
	internal class AdvancedAuthenticationRestrictor : IAdvancedAuthenticationRestrictor
	{
		private const string _allowedProviderName = "ExchangeIdentityToken";

		public bool IsAllowedProviderName(string name)
		{
			name.ThrowOnNull(nameof(name));

			if (_allowedProviderName.Equals(name, StringComparison.Ordinal))
				return true;

			return  PXAccess.FeatureInstalled<FeaturesSet.activeDirectoryAndOtherExternalSSO>() || PXAccess.FeatureInstalled<FeaturesSet.openIDConnect>();
		}

		public bool IsDeprecatedProvider(string name)
		{
			return !_allowedProviderName.Equals(name, StringComparison.Ordinal);
		}
	}
}
