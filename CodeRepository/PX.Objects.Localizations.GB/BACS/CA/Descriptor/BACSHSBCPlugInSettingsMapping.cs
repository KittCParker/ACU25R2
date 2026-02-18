using PX.ACHPlugInBase;
using PX.BACSHSBCPlugIn;
using PX.BACSLloydsPlugIn;
using PX.Objects.CA;
using System.Collections.Generic;

namespace PX.Objects.Localizations.GB.BACS.CA
{
	public class BACSHSBCPlugInSettingsMapping
	{
		public static Dictionary<string, string> Settings = new Dictionary<string, string>
		{
			{ nameof(IBACSHSBCExportParameters.OriginatingAccountName).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IBACSHSBCExportParameters.OriginatingSortingCodeNumber).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IBACSHSBCExportParameters.OriginatingAccountNumber).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IBACSHSBCExportParameters.ServiceUserNumber).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IBACSHSBCExportParameters.DestinationAccountName).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IBACSHSBCExportParameters.DestinationAccountNumber).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IBACSHSBCExportParameters.DestinationPaymentRef).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IBACSHSBCExportParameters.DestinationSortingCodeNumber).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IBACSHSBCExportParameters.CreationDate).ToUpper(), nameof(ACHPlugInSettings.creationDate) },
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
