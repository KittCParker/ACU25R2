using PX.ACHPlugInBase;
using PX.BACSLloydsPlugIn;
using PX.Objects.CA;
using System.Collections.Generic;

namespace PX.Objects.Localizations.GB.BACS.CA
{
	public class BACSLloydsPlugInSettingsMapping
	{
		public static Dictionary<string, string> Settings = new Dictionary<string, string>
		{
			{ nameof(IBACSLloydsExportParameters.OriginatingSortingCodeNumber).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IBACSLloydsExportParameters.OriginatingAccountNumber).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IBACSLloydsExportParameters.DestinationAccountName).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IBACSLloydsExportParameters.DestinationAccountNumber).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IBACSLloydsExportParameters.DestinationSortingCodeNumber).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IBACSLloydsExportParameters.CreationDate).ToUpper(), nameof(ACHPlugInSettings.creationDate) },
		};

		public static Dictionary<SelectorType?, string> SelectorTypes = new Dictionary<SelectorType?, string>
		{
			{ SelectorType.Checkbox, nameof(ACHPlugInSettings.checkBox) },
			{ SelectorType.RemittancePaymentMethodDetail, nameof(ACHPlugInSettings.remittanceSetting) },
			{ SelectorType.VendorPaymentMethodDetail, nameof(ACHPlugInSettings.vendorSetting) },
			{ SelectorType.Text, nameof(ACHPlugInSettings.companyDiscretionaryData) },
			{ SelectorType.CreationDate, nameof(ACHPlugInSettings.creationDate) },
		};
	}
}
