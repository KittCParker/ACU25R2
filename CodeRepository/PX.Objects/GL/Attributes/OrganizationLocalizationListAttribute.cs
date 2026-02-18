using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PX.Data;
using PX.Data.Localization;
using static PX.Data.PXAccess;

namespace PX.Objects.GL.Attributes
{
	public class OrganizationLocalizationListAttribute : PXStringListAttribute, IPXRowSelectedSubscriber
	{
		[InjectDependencyOnTypeLevel]
		protected ILocalizationFeaturesService LocalizationFeaturesService { get; set; }

		public override void CacheAttached(PXCache sender)
		{
			List<(string, string)> localizations = new List<(string, string)>()
				{ (PX.Data.Localization.Constants.StandardLocalizationCode,
					PX.Data.Localization.Constants.StandardLocalizationName) };
			var enabledLocalizations = LocalizationFeaturesService.GetEnabledLocalizations();
			if (enabledLocalizations != null)
			{
				localizations.AddRange(enabledLocalizations.Select(s =>
				{
					try
					{
						RegionInfo info = new RegionInfo(s);
						return (s, info.DisplayName);
					}
					catch (Exception e)
					{
						throw new PXException(e, Messages.IncorrectCountryCodeinFeature, s);
					}
				}));
			}

			int i = 0;
			_AllowedValues = new string[localizations.Count];
			_AllowedLabels = new string[localizations.Count];

			foreach (var (code, name) in localizations)
			{
				//temporary workaround until GB localization is made consistent with Company-level feature
				if (!string.Equals(code, "GB"))
				{
					_AllowedValues[i] = code;
					_AllowedLabels[i] = name;
					i++;
				}
			}

			if (i < localizations.Count)
			{
				Array.Resize(ref _AllowedValues, i);
				Array.Resize(ref _AllowedLabels, i);
			}

			base.CacheAttached(sender);
		}

		public void RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			if (_AllowedValues != null && _AllowedValues.Length > 1)
			{
				PXUIFieldAttribute.SetEnabled<Organization.organizationLocalizationCode>(sender, e.Row, true);
				PXUIFieldAttribute.SetVisible<Organization.organizationLocalizationCode>(sender, e.Row, true);
			}
			else
			{
				PXUIFieldAttribute.SetEnabled<Organization.organizationLocalizationCode>(sender, e.Row, false);
				PXUIFieldAttribute.SetVisible<Organization.organizationLocalizationCode>(sender, e.Row, false);
			}
		}
	}
}
