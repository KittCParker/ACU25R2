using Autofac;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.RBCACH094PlugIn;
using System.Collections.Generic;

namespace PX.Objects.Localizations.CA.RBC.ACH094.DirectDepositTypes
{
	internal class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder
			.RegisterType<ACH094DirectDepositType>()
				.As<IDirectDepositType>();
		}
	}
	public class ACH094DirectDepositType : IDirectDepositType
	{
		#region Constants
		public const string Code = "ACH094";
		public const string Decsription = "RBC ACH094";
		public string PlugInTypeName { get => typeof(RBCACH094PlugIn.RBCACH094PlugIn).FullName; }

		private static class Defaults
		{
			public enum AttributeName
			{
				// AP
				ReceivingDFIID,
				DFIAccountNbr,
				TransactionCode,
				DestinationLongName,
				DestinationStreetAddress,
				DestinationCityState,
				DestinationPostalCode,
				DestinationBankName,
				DestinationCountryCode,
				ReceivingDFIRoutingNumber,
				CorrespondentBankName,
				CorrespondentBankIDNumber,
				CorrespondentBankIdentification,
				CorrespondentBankBranchCountryCode,
				// Remittance
				ImmediateDestination,
				ImmediateOrigin,
				ImmediateDestinationName,
				ImmediateOriginName,
				CompanyName,
				CompanyIdentification,
				OriginatingFDIID,
				OriginCountryCode,
				OriginatorReceiverStreetAddress,
			}
			// Descriptions
			// AP
			public const string ReceiverName = "Receiver Name";
			public const string ReceivingDFIRoutingNumber = "Receiving DFI Routing Number";
			public const string AccountNumber = "Account Number";
			public const string TransactionCode = "Transaction Code";
			public const string TransactionTypeCode = "Transaction Type Code";
			public const string DestinationStreetAddress = "Destination Street/Address";
			public const string DestinationCity = "Destination City";
			public const string DestinationProvinceState = "Destination Province/State";
			public const string DestinationPostalZipCode = "Destination Postal Code/ZIP Code";
			// Remittance
			public const string OriginatorIdentificationNumber = "Originator Identification Number";
			public const string CompanyName = "Company Name";
			public const string OriginatorStreetAddress = "Originator Street/Address";
			public const string OriginatorCity = "Originator City";
			public const string OriginatorProvinceState = "Originator Province/State";
			public const string OriginatorPostalZipCode = "Originator Postal/ZIP Code";
			// Masks
			// AP
			public const string N10Mask = "0000000000";
			public const string AN10Mask = "AAAAAAAAAA";
			public const string AN23Mask = "AAAAAAAAAAAAAAAAAAAAAAA";
			public const string AN32Mask = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
			public const string AN35Mask = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
			public const string Address35Mask = "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC";
			public const string AccountNumberMask = "00000000000000000";
			public const string USPostalCodeMask = "00000C0000";
			public const string CAPostalCodeMask = "A0A0A0";
			public const string StateProvinceMask = "AAA";
			// Remittance
			public const string RoutingNumberMask = "000000000";
			// Validation expressions
			// AP
			public const string CanadianPostalCodeValidationExp = ACHRBCDefaultValues.CanadianPostalCodeValidationExp;
			public const string USPostalCodeValidationExp = ACHRBCDefaultValues.USPostalCodeValidationExp;
			public const string StateProvinceRegExp = @"^[A-Z]{2,3}$";
			public const string StreetAddressValidationRegExp = @"^([\w\-\/]|\s){1,35}$";
			// Remittance
			public const string OriginatorIdentificationNumberValidationExp = @"^\d{8,10}$";
			public const string RoutingNumberValidationExp = @"^\d{9,9}$";
			public const string AccountNumberValidationExp = @"^\d{1,17}$";
			public const string AN10ValidationExp = @"^([\w]|\s){1,10}$";
			public const string AN23ValidationExp = @"^([\w]|\s){1,23}$";
			public const string AN32ValidationExp = @"^([\w]|\s){1,32}$";
			public const string AN35ValidationExp = @"^([\w]|\s){1,35}$";
		}
		#endregion
		#region UI Labels
		public static string[] CustomAllowedLabes = new string[] { "Export Scenario", "RBC ACH094 Plug-In" };
		#endregion
		#region IsActive
		public bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}
		#endregion
		#region GetDirectDepositType
		public DirectDepositType GetDirectDepositType()
		{
			return new DirectDepositType() { Code = Code, Description = Decsription };
		}
		#endregion
		#region GetDefaults
		public IEnumerable<PaymentMethodDetail> GetDefaults()
		{
			return new List<PaymentMethodDetail>()
			{
				// AP
				#region AP
				new PaymentMethodDetail() { DetailID = "1", OrderIndex = 1, Descr = Defaults.ReceiverName, IsRequired = true, EntryMask = Defaults.AN35Mask,
					ValidRegexp = Defaults.AN35ValidationExp, UseFor = PaymentMethodDetailUsage.UseForVendor },
				new PaymentMethodDetail() { DetailID = "2", OrderIndex = 2, Descr = Defaults.ReceivingDFIRoutingNumber, IsRequired = true, EntryMask = Defaults.RoutingNumberMask,
					ValidRegexp= Defaults.RoutingNumberValidationExp, UseFor = PaymentMethodDetailUsage.UseForVendor },
				new PaymentMethodDetail() { DetailID = "3", OrderIndex = 3, Descr = Defaults.AccountNumber, IsRequired = true, EntryMask = Defaults.AccountNumberMask,
					ValidRegexp = Defaults.AccountNumberValidationExp, UseFor = PaymentMethodDetailUsage.UseForVendor },
				new PaymentMethodDetail() { DetailID = "4", OrderIndex = 4, Descr = Defaults.TransactionCode, IsRequired = true,
															UseFor = PaymentMethodDetailUsage.UseForVendor, ControlType = (int)PaymentMethodDetailType.TransactionCode },
				new PaymentMethodDetail() { DetailID = "5", OrderIndex = 5, Descr = Defaults.TransactionTypeCode, IsRequired = true,
															UseFor = PaymentMethodDetailUsage.UseForVendor, ControlType = (int)PaymentMethodDetailType.TransactionTypeCode },
				new PaymentMethodDetail() { DetailID = "6", OrderIndex = 6, Descr = Defaults.DestinationStreetAddress, IsRequired = true, EntryMask = Defaults.Address35Mask,
					ValidRegexp = Defaults.StreetAddressValidationRegExp, UseFor = PaymentMethodDetailUsage.UseForVendor },
				new PaymentMethodDetail() { DetailID = "7", OrderIndex = 7, Descr = Defaults.DestinationCity, IsRequired = true, EntryMask = Defaults.AN32Mask,
					ValidRegexp = Defaults.AN32ValidationExp, UseFor = PaymentMethodDetailUsage.UseForVendor },
				new PaymentMethodDetail() { DetailID = "8", OrderIndex = 8, Descr = Defaults.DestinationProvinceState, IsRequired = true, EntryMask = Defaults.StateProvinceMask,
					ValidRegexp = Defaults.StateProvinceRegExp, UseFor = PaymentMethodDetailUsage.UseForVendor },
				new PaymentMethodDetail() { DetailID = "9", OrderIndex = 9, Descr = Defaults.DestinationPostalZipCode, IsRequired = true, EntryMask = Defaults.USPostalCodeMask,
					ValidRegexp = Defaults.USPostalCodeValidationExp, UseFor = PaymentMethodDetailUsage.UseForVendor },
				#endregion
				// Remittance
				#region Remittances
				new PaymentMethodDetail() { DetailID = "1", OrderIndex = 1, Descr = Defaults.OriginatorIdentificationNumber, IsRequired = true, EntryMask = Defaults.N10Mask,
					ValidRegexp = Defaults.OriginatorIdentificationNumberValidationExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount },
				new PaymentMethodDetail() { DetailID = "2", OrderIndex = 2, Descr = Defaults.CompanyName, IsRequired = true, EntryMask = Defaults.AN23Mask,
					ValidRegexp = Defaults.AN23ValidationExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount },
				new PaymentMethodDetail() { DetailID = "3", OrderIndex = 3, Descr = Defaults.OriginatorStreetAddress, IsRequired = true, EntryMask = Defaults.Address35Mask,
					ValidRegexp = Defaults.StreetAddressValidationRegExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount },
				new PaymentMethodDetail() { DetailID = "4", OrderIndex = 4, Descr = Defaults.OriginatorCity, IsRequired = true, EntryMask = Defaults.AN32Mask,
					ValidRegexp = Defaults.AN32ValidationExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount },
				new PaymentMethodDetail() { DetailID = "5", OrderIndex = 5, Descr = Defaults.OriginatorProvinceState, IsRequired = true, EntryMask = Defaults.StateProvinceMask,
					ValidRegexp = Defaults.StateProvinceRegExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount },
				new PaymentMethodDetail() { DetailID = "6", OrderIndex = 6, Descr = Defaults.OriginatorPostalZipCode, IsRequired = true, EntryMask= Defaults.CAPostalCodeMask,
					ValidRegexp = Defaults.CanadianPostalCodeValidationExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount },
				#endregion
			};
		}
		#endregion
		#region SetPaymentMethodDefaults
		public void SetPaymentMethodDefaults(PXCache cache)
		{
			PaymentMethod paymentMethod = (PaymentMethod)cache.Current;

			if (paymentMethod.DirectDepositFileFormat == Code)
			{
				cache.SetValueExt<PaymentMethod.useForAP>(cache.Current, true);
				cache.SetValueExt<PaymentMethod.useForAR>(cache.Current, false);
				cache.SetValueExt<PaymentMethod.useForCA>(cache.Current, true);
				cache.SetValueExt<PaymentMethod.aPAdditionalProcessing>(cache.Current, PaymentMethod.aPAdditionalProcessing.CreateBatchPayment);
				cache.SetValueExt<PaymentMethod.requireBatchSeqNum>(cache.Current, true);
				cache.SetValueExt<PaymentMethod.aPBatchExportMethod>(cache.Current, ACHExportMethod.PlugIn);
				cache.SetValueExt<PaymentMethod.aPBatchExportPlugInTypeName>(cache.Current, PlugInTypeName);
				cache.SetValueExt<PaymentMethod.skipPaymentsWithZeroAmt>(cache.Current, true);
			}
		}
		#endregion
		#region AllowChangeExportMethod
		public bool AllowChangeExportMethod() => false;
		#endregion
	}
}
