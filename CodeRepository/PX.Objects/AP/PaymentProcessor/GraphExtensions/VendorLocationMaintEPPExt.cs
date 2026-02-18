#nullable enable
using System;
using System.Linq;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class VendorLocationMaintEPPExt : PXGraphExtension<VendorLocationMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		public SelectFrom<APPaymentProcessorVendor>
			.Where<APPaymentProcessorVendor.bAccountID.IsEqual<Location.bAccountID.FromCurrent>
				.And<APPaymentProcessorVendor.locationID.IsEqual<Location.locationID.FromCurrent>>>
			.View PaymentProcessorVendor = null!;

		public SelectFrom<APPaymentProcessorVendor>
			.InnerJoin<Organization>
				.On<Organization.organizationID.IsEqual<APPaymentProcessorVendor.organizationID>>
			.InnerJoin<Branch>
				.On<Branch.organizationID.IsEqual<Organization.organizationID>>
			.Where<APPaymentProcessorVendor.bAccountID.IsEqual<Location.bAccountID.FromCurrent>
				.And<APPaymentProcessorVendor.locationID.IsEqual<Location.locationID.FromCurrent>>
				.And<Branch.branchID.IsEqual<AccessInfo.branchID.FromCurrent>>>
			.View CurrentOrgVendor = null!;

		public virtual void AddExternalPaymentProcessorVendor(APPaymentProcessorOrganization extOrganization, Location location, ExternalVendor externalVendor)
		{
			string? extPaymentProcessorId = extOrganization.ExternalPaymentProcessorID;
			int? organizationId = extOrganization.OrganizationID;

			APPaymentProcessorVendor eppVendor = new APPaymentProcessorVendor
			{
				OrganizationID = organizationId,
				BAccountID = location.BAccountID,
				LocationID = location.LocationID,
				ExternalPaymentProcessorID = extPaymentProcessorId,
				ExternalVendorID = externalVendor.Id,
				NetworkStatus = externalVendor.NetworkStatus,
				PayByType = externalVendor.PayByType
			};

			PaymentProcessorVendor.Insert(eppVendor);
			Base.Save.Press();
		}

		public virtual void UpdateExternalPaymentProcessorVendor(APPaymentProcessorVendor extVendor, Location location, ExternalVendor response)
		{
			string? extPaymentProcessorId = extVendor.ExternalPaymentProcessorID;
			int? organizationId = extVendor.OrganizationID;

			APPaymentProcessorVendor vendorDetail = PaymentProcessorVendor.Select()
				.RowCast<APPaymentProcessorVendor>()
				.Where(i => i.OrganizationID == organizationId
					&& i.LocationID == location.LocationID
					&& i.BAccountID == location.BAccountID
					&& i.ExternalPaymentProcessorID == extPaymentProcessorId)
				.FirstOrDefault();
			vendorDetail.NetworkStatus = response.NetworkStatus;
			vendorDetail.PayByType = response.PayByType;
			PaymentProcessorVendor.Update(vendorDetail);
			Base.Save.Press();
		}

		protected virtual void _(Events.RowUpdated<Address> e, PXRowUpdated BaseInvoke)
		{
			BaseInvoke?.Invoke(e.Cache, e.Args);

			Address? address = e.Row as Address;
			if (address == null) return;

			APPaymentProcessorVendor appVendor = CurrentOrgVendor.Current;
			if (appVendor == null) return;

			var currentRemitAddress = Base.RemitAddress.Current;

			if (currentRemitAddress?.AddressID == address.AddressID)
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

		public virtual void MarkEppVendorAddressUpdated(APPaymentProcessorVendor eppVendor)
		{
			APPaymentProcessorVendor vendorDetail = SelectEppVendor(eppVendor);

			vendorDetail.IsRemittanceAddressChanged = false;
			PaymentProcessorVendor.Update(vendorDetail);
			Base.Save.Press();
		}
		public virtual void MarkEppVendorBankDetailsUpdated(APPaymentProcessorVendor eppVendor)
		{
			APPaymentProcessorVendor vendorDetail = SelectEppVendor(eppVendor);

			vendorDetail.IsBankDetailsChanged = false;
			PaymentProcessorVendor.Update(vendorDetail);
			Base.Save.Press();
		}

		private APPaymentProcessorVendor SelectEppVendor(APPaymentProcessorVendor eppVendor)
		{
			return SelectFrom<APPaymentProcessorVendor>
				.Where<APPaymentProcessorVendor.externalPaymentProcessorID.IsEqual<@P.AsString>
					.And<APPaymentProcessorVendor.bAccountID.IsEqual<@P.AsInt>
					.And<APPaymentProcessorVendor.locationID.IsEqual<@P.AsInt>
					.And<APPaymentProcessorVendor.organizationID.IsEqual<@P.AsInt>>>>>
				.View
				.Select(Base, eppVendor.ExternalPaymentProcessorID, eppVendor.BAccountID, eppVendor.LocationID, eppVendor.OrganizationID)
				.RowCast<APPaymentProcessorVendor>()
				.FirstOrDefault();
		}
	}
}
