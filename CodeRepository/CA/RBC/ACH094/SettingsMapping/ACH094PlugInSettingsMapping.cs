using PX.ACHPlugInBase;
using PX.RBCACH094PlugIn;
using PX.Objects.CA;
using System.Collections.Generic;

namespace PX.Objects.Localizations.CA.RBC.ACH094.SettingsMapping
{
	public static class ACH094PlugInSettingsMapping
	{
		public static Dictionary<string, string> Settings = new Dictionary<string, string>
		{
			{ nameof(IRBCACH094ExportParameters.OrigIdentificationNumber).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) }, // R1
			{ nameof(IRBCACH094ExportParameters.CompanyName).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) }, // R2
			{ nameof(IRBCACH094ExportParameters.OrigStreetAddress).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) }, // R3
			{ nameof(IRBCACH094ExportParameters.OrigCity).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) }, // R4
			{ nameof(IRBCACH094ExportParameters.OrigProvinceState).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) }, // R5
			{ nameof(IRBCACH094ExportParameters.OrigPostalZipCode).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) }, // R6
			{ nameof(IRBCACH094ExportParameters.ReceiverName), nameof(ACHPlugInSettings.vendorSetting) }, // V1
			{ nameof(IRBCACH094ExportParameters.RecDFIRoutingNumber), nameof(ACHPlugInSettings.vendorSetting) }, // V2
			{ nameof(IRBCACH094ExportParameters.AccountNumber), nameof(ACHPlugInSettings.vendorSetting) }, // V3
			{ nameof(IRBCACH094ExportParameters.TransactionCode), nameof(ACHPlugInSettings.vendorSetting) }, // V4
			{ nameof(IRBCACH094ExportParameters.TransactionTypeCode), nameof(ACHPlugInSettings.vendorSetting) }, // V5
			{ nameof(IRBCACH094ExportParameters.DestinationStreetAddress), nameof(ACHPlugInSettings.vendorSetting) }, // V6
			{ nameof(IRBCACH094ExportParameters.DestCity), nameof(ACHPlugInSettings.vendorSetting) }, // V7
			{ nameof(IRBCACH094ExportParameters.DestState), nameof(ACHPlugInSettings.vendorSetting) }, // V8
			{ nameof(IRBCACH094ExportParameters.DestPostZipCode), nameof(ACHPlugInSettings.vendorSetting) }, // V9
			{ nameof(IRBCACH094ExportParameters.FileIDModifier).ToUpper(), nameof(ACHPlugInSettings.fileIDModifier) },
			{ nameof(IRBCACH094ExportParameters.StandardEntryClassCode).ToUpper(), nameof(ACHPlugInSettings.standardIATEntryClassCode) },
			{ nameof(IRBCACH094ExportParameters.CompanyEntryDescription).ToUpper(), nameof(ACHPlugInSettings.companyEntryDescription) },
		};

		public static Dictionary<SelectorType?, string> SelectorTypes = new Dictionary<SelectorType?, string>
		{
			{ SelectorType.Checkbox, nameof(ACHPlugInSettings.checkBox) },
			{ SelectorType.RemittancePaymentMethodDetail, nameof(ACHPlugInSettings.remittanceSetting) },
			{ SelectorType.VendorPaymentMethodDetail, nameof(ACHPlugInSettings.vendorSetting) },
			{ SelectorType.Text, nameof(ACHPlugInSettings.companyDiscretionaryData) },
			{ SelectorType.CreationDate, nameof(ACHPlugInSettings.creationDate) },
			{ SelectorType.FileIDModifier, nameof(ACHPlugInSettings.fileIDModifier) },
			{ SelectorType.StandardEntryCode, nameof(ACHPlugInSettings.standardIATEntryClassCode) },
		};
	}
}
