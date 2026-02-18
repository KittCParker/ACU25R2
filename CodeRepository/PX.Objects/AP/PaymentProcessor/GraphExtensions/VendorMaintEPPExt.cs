#nullable enable
using System;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.DAC;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class VendorMaintEPPExt : PXGraphExtension<VendorMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		[PXCopyPasteHiddenView]
		public SelectFrom<APPaymentProcessorVendor>
			.InnerJoin<Organization>
				.On<Organization.organizationID.IsEqual<APPaymentProcessorVendor.organizationID>>
			.InnerJoin<Branch>
				.On<Branch.organizationID.IsEqual<Organization.organizationID>>
			.Where<APPaymentProcessorVendor.bAccountID.IsEqual<VendorR.bAccountID.FromCurrent>
				.And<APPaymentProcessorVendor.locationID.IsEqual<VendorR.defLocationID.FromCurrent>>
				.And<Branch.branchID.IsEqual<AccessInfo.branchID.FromCurrent>>>
			.View CurrentOrgVendor = null!;

		public SelectFrom<APPaymentProcessorVendor>
			.Where<APPaymentProcessorVendor.bAccountID.IsEqual<VendorR.bAccountID.FromCurrent>
				.And<APPaymentProcessorVendor.locationID.IsEqual<VendorR.defLocationID.FromCurrent>>>
			.View PaymentProcessorVendor = null!;

		protected virtual void _(Events.RowUpdated<Address> e, PXRowUpdated BaseInvoke)
		{
			BaseInvoke?.Invoke(e.Cache, e.Args);

			Address? address = e.Row as Address;
			if (address == null) return;

			APPaymentProcessorVendor appVendor = CurrentOrgVendor.Current;
			if (appVendor == null) return;

			var defLocationExt = Base.GetExtension<VendorMaint.DefLocationExt>();
			CR.Standalone.Location defLocation = defLocationExt.DefLocation.Select();

			var expectedAddress = defLocation.OverrideRemitAddress == true
				? defLocation.VRemitAddressID
				: defLocation.DefAddressID;

			if (expectedAddress == address.AddressID)
			{
				//update records for all organization mapped to Bill
				foreach (APPaymentProcessorVendor vendor in PaymentProcessorVendor.View
					.SelectMultiBound(new object[] { address }))
				{
					vendor.IsRemittanceAddressChanged = true;
					PaymentProcessorVendor.Update(vendor);
				}
			}
		}

		protected virtual void _(Events.RowUpdated<VendorPaymentMethodDetail> e, PXRowUpdated BaseInvoke)
		{
			BaseInvoke?.Invoke(e.Cache, e.Args);

			VendorPaymentMethodDetail? bankDetail = e.Row as VendorPaymentMethodDetail;
			if (bankDetail == null) return;

			APPaymentProcessorVendor appVendor = CurrentOrgVendor.Current;
			if (appVendor == null) return;

			//update records for all organization mapped to Bill
			foreach (APPaymentProcessorVendor vendor in PaymentProcessorVendor.View
				.SelectMultiBound(new object[] { bankDetail }))
			{
				vendor.IsBankDetailsChanged = true;
				PaymentProcessorVendor.Update(vendor);
			}
		}
	}
}
