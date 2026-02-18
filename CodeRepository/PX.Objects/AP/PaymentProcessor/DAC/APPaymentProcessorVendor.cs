#nullable enable
using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CR;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP external payment processor vendor information
	/// </summary>
	[PXCacheName("Payment Processor Vendors")]
	public class APPaymentProcessorVendor : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APPaymentProcessorVendor>.By<externalPaymentProcessorID, organizationID, bAccountID, locationID>
		{
			public static APPaymentProcessorVendor Find(PXGraph graph, string externalPaymentProcessorID, int? organizationID, int? bAccountID, int? locationID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, externalPaymentProcessorID, organizationID, bAccountID, locationID, options);
		}

		public static class FK
		{
			public class ExternalPaymentProcessorKey : APExternalPaymentProcessor.PK.ForeignKeyOf<APPaymentProcessorVendor>.By<externalPaymentProcessorID> { }
			public class OrganizationKey : Organization.PK.ForeignKeyOf<APPaymentProcessorVendor>.By<organizationID> { }
			public class BAccount : CR.BAccount.PK.ForeignKeyOf<APExternalPaymentProcessor>.By<bAccountID> { }
			public class Location : CR.Location.PK.ForeignKeyOf<APExternalPaymentProcessor>.By<bAccountID, locationID> { }
			public class PaymentProcessorOrganization : APPaymentProcessorOrganization.PK.ForeignKeyOf<APPaymentProcessorVendor>.By<externalPaymentProcessorID, organizationID> { }
		}
		#endregion

		#region ExternalPaymentProcessorID
		public abstract class externalPaymentProcessorID : PX.Data.BQL.BqlString.Field<externalPaymentProcessorID> { }

		/// <summary>
		/// External payment processor id
		/// </summary>
		[PXDBString(10, IsUnicode = true, IsKey = true)]
		[PXDBDefault(typeof(APExternalPaymentProcessor.externalPaymentProcessorID))]
		[PXForeignReference(typeof(FK.ExternalPaymentProcessorKey))]
		public virtual string? ExternalPaymentProcessorID { get; set; }
		#endregion

		#region OrganizationID
		public abstract class organizationID : PX.Data.BQL.BqlInt.Field<organizationID> { }

		/// <summary>
		/// Organization id
		/// </summary>
		[PXDefault]
		[Organization(true, IsKey = true)]
		[PXForeignReference(typeof(FK.OrganizationKey))]
		[PXUIField(DisplayName = "Organization", Required = true)]
		[PXParent(typeof(FK.PaymentProcessorOrganization))]
		public virtual int? OrganizationID { get; set; }
		#endregion

		#region BAccountID
		public abstract class bAccountID : PX.Data.BQL.BqlInt.Field<bAccountID> { }

		/// <summary>
		/// Vendor ID
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(Location.bAccountID))]
		[PXUIField(DisplayName = "BAccountID", Visible = false, Enabled = false)]
		[PXParent(typeof(Select<BAccount, Where<BAccount.bAccountID, Equal<Current<APPaymentProcessorVendor.bAccountID>>>>))]
		public virtual Int32? BAccountID { get; set; }
		#endregion

		#region IsRemittanceAddressChanged
		public abstract class isRemittanceAddressChanged : PX.Data.BQL.BqlInt.Field<isRemittanceAddressChanged> { }
		/// <summary>
		/// Remittance Adress Changed
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Remittance Address Changed", Visible = true, Enabled = false)]
		public virtual bool? IsRemittanceAddressChanged { get; set; }
		#endregion

		#region IsBankDetailsChanged
		public abstract class isBankDetailsChanged : PX.Data.BQL.BqlInt.Field<isBankDetailsChanged> { }
		/// <summary>
		/// Bank Details Changed
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Bank Details Changed", Visible = true, Enabled = false)]
		public virtual bool? IsBankDetailsChanged { get; set; }
		#endregion

		#region LocationID
		public abstract class locationID : PX.Data.BQL.BqlInt.Field<locationID> { }

		/// <summary>
		/// Vendor location ID
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(Location.locationID))]
		[PXUIField(Visible = false, Enabled = false, Visibility = PXUIVisibility.Invisible)]
		[PXParent(typeof(Select<Location, Where<Location.bAccountID, Equal<Current<APPaymentProcessorVendor.bAccountID>>, And<Location.locationID, Equal<Current<APPaymentProcessorVendor.locationID>>>>>))]
		public virtual Int32? LocationID { get; set; }
		#endregion

		#region ExternalVendorID
		public abstract class externalVendorID : PX.Data.BQL.BqlString.Field<externalVendorID> { }

		/// <summary>
		/// External payment processor vendor id
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "External Vendor ID")]
		public virtual string? ExternalVendorID { get; set; }
		#endregion

		#region NetworkStatus
		public abstract class networkStatus : PX.Data.BQL.BqlString.Field<networkStatus> { }

		/// <summary>
		/// Network status of vendor
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "BILL Status", IsReadOnly = true)]
		public virtual string? NetworkStatus { get; set; }
		#endregion

		#region PayByType
		public abstract class payByType : PX.Data.BQL.BqlString.Field<payByType> { }

		/// <summary>
		/// Payment type
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "Preferred Disbursement Method", IsReadOnly = true)]
		public virtual string? PayByType { get; set; }
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		[PXDBCreatedByScreenID]
		public virtual string? CreatedByScreenID { get; set; }
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		[PXUIField(DisplayName = "Created Date Time")]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion

		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
		public virtual string? LastModifiedByScreenID { get; set; }
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
		[PXUIField(DisplayName = "Last Modified Date Time")]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion

		#region Tstamp
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		[PXDBTimestamp]
		[PXUIField(DisplayName = "Tstamp")]
		public virtual byte[]? Tstamp { get; set; }
		#endregion
	}
}
