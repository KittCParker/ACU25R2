using PX.ACHPlugInBase;
using PX.EFTPlugIn;
using PX.Objects.CA;
using System.Collections.Generic;

namespace PX.Objects.Localizations.CA
{
	public static class EFTPlugInSettingsMapping
	{
		public static Dictionary<string, string> Settings = new Dictionary<string, string>
		{
			{ nameof(IEFTExportParameters.CompressToZIPFormat).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.OriginatorID).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.DestinationDataCenter).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.InstIDNumberBank).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IEFTExportParameters.InstIDNumberBranch).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IEFTExportParameters.InstIDNbrForReturnsBank).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.InstIDNbrForReturnsBranch).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.PayeeAccountNumber).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IEFTExportParameters.OriginatorShortName).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.PayeeName).ToUpper(), nameof(ACHPlugInSettings.vendorSetting) },
			{ nameof(IEFTExportParameters.OriginatorLongName).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.OrigDirectClearerUserID).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.AccountNumberForReturns).ToUpper(), nameof(ACHPlugInSettings.remittanceSetting) },
			{ nameof(IEFTExportParameters.CreationDate).ToUpper(), nameof(ACHPlugInSettings.creationDate) },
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
