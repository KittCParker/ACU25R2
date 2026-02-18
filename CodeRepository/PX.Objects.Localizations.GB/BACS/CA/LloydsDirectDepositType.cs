using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.CS;

namespace PX.Objects.Localizations.GB
{
	/// <summary>
	/// Direct deposit type specific to the Lloyds bank in the UK.
	/// </summary>
	public class LloydsDirectDepositType : IDirectDepositType
	{
		#region Constants
		public const string Code = "BACSLLOYDS";
		public const string Decsription = "BACS Lloyds payment";
		// TO DO: generate a new GUID
		private const string DefaultExportScenarioGuid = "60601315-FA5C-48E9-8323-61DCE1E62AC4";

		private static class BACSLloydsDefaults
		{
			public enum AttributeName
			{
				// AP
				DestinationSortingCodeNumber,
				DestinationAccountNumber,
				DestinationAccountName,
				// Remittance
				OriginatingSortingCodeNumber,
				OriginatingAccountNumber
			}

			// AP
			public const string DestinationSortingCodeNumber = "Destination Sort Code Number";
			public const string DestinationSortingCodeNumberMask = "000000";
			public const string DestinationSortingCodeNumberValExp = @"^\d{6,6}$";

			public const string DestinationAccountNumber = "Destination Account Number";
			public const string DestinationAccountNumberMask = "00000000";
			public const string DestinationAccountNumberValExp = @"^\d{8,8}$";

			public const string DestinationAccountName = "Destination Account Name";
			public const string DestinationAccountNameMask = "CCCCCCCCCCCCCCCCCC";

			// Remittance
			public const string OriginatingSortingCodeNumber = "Originating Sort Code Number";
			public const string OriginatingSortingCodeNumberMask = "000000";
			public const string OriginatingSortingCodeNumberValExp = @"^\d{6,6}$";

			public const string OriginatingAccountNumber = "Originating Account Number";
			public const string OriginatingAccountNumberMask = "00000000";
			public const string OriginatingAccountNumberValExp = @"^\d{8,8}$";
		}
		#endregion

		#region IsActive
		public bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.uKLocalization>();
		}
		#endregion
		#region GetDirectDepositType
		public DirectDepositType GetDirectDepositType() => new DirectDepositType() { Code = Code, Description = Decsription };
		#endregion
		#region GetDefaults
		public IEnumerable<PaymentMethodDetail> GetDefaults()
		{
			return new List<PaymentMethodDetail>()
			{
				// AP
				new PaymentMethodDetail() { DetailID = "1", OrderIndex = 1, Descr = BACSLloydsDefaults.DestinationSortingCodeNumber, IsRequired = true, EntryMask = BACSLloydsDefaults.DestinationSortingCodeNumberMask,
					ValidRegexp = BACSLloydsDefaults.DestinationSortingCodeNumberValExp, UseFor = PaymentMethodDetailUsage.UseForVendor.ToString() },
				new PaymentMethodDetail() { DetailID = "2", OrderIndex = 2, Descr = BACSLloydsDefaults.DestinationAccountNumber, IsRequired = true, EntryMask = BACSLloydsDefaults.DestinationAccountNumberMask,
					ValidRegexp = BACSLloydsDefaults.DestinationAccountNumberValExp, UseFor = PaymentMethodDetailUsage.UseForVendor.ToString() },
				new PaymentMethodDetail() { DetailID = "3", OrderIndex = 3, Descr = BACSLloydsDefaults.DestinationAccountName, IsRequired = true, EntryMask = BACSLloydsDefaults.DestinationAccountNameMask,
					ValidRegexp = string.Empty, UseFor = PaymentMethodDetailUsage.UseForVendor.ToString() },
				// Remittance
				new PaymentMethodDetail() { DetailID = "1", OrderIndex = 1, Descr = BACSLloydsDefaults.OriginatingSortingCodeNumber, IsRequired = true, EntryMask = BACSLloydsDefaults.OriginatingSortingCodeNumberMask,
					ValidRegexp = BACSLloydsDefaults.OriginatingSortingCodeNumberValExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount.ToString() },
				new PaymentMethodDetail() { DetailID = "2", OrderIndex = 2, Descr = BACSLloydsDefaults.OriginatingAccountNumber, IsRequired = true, EntryMask = BACSLloydsDefaults.OriginatingAccountNumberMask,
					ValidRegexp = BACSLloydsDefaults.OriginatingAccountNumberValExp, UseFor = PaymentMethodDetailUsage.UseForCashAccount.ToString() }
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
				cache.SetValueExt<PaymentMethod.aPBatchExportSYMappingID>(cache.Current, Guid.Parse(DefaultExportScenarioGuid));
			}
		}
		#endregion
		#region AllowChangeExportMethod
		public bool AllowChangeExportMethod() => true;
		#endregion
	}
}
