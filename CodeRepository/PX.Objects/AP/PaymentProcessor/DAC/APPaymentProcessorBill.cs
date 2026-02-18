#nullable enable
using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP external payment processor Bill information
	/// </summary>
	[PXCacheName("Payment Processor Bills")]
	public class APPaymentProcessorBill : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APPaymentProcessorBill>.By<externalPaymentProcessorID, organizationID, docType, refNbr>
		{
			public static APPaymentProcessorBill Find(PXGraph graph, string externalPaymentProcessorID, int? organizationID, String docType, String refNbr, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, externalPaymentProcessorID, organizationID, docType, refNbr, options);
		}
		public static class FK
		{
			public class ExternalPaymentProcessorKey : APExternalPaymentProcessor.PK.ForeignKeyOf<APPaymentProcessorBill>.By<externalPaymentProcessorID> { }
			public class OrganizationKey : Organization.PK.ForeignKeyOf<APPaymentProcessorBill>.By<organizationID> { }
			public class Invoice : AP.APRegister.PK.ForeignKeyOf<APPaymentProcessorBill>.By<docType, refNbr> { }
			public class PaymentProcessorOrganization : APPaymentProcessorOrganization.PK.ForeignKeyOf<APPaymentProcessorBill>.By<externalPaymentProcessorID, organizationID> { }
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

		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }

		/// <summary>
		/// Document type
		/// </summary>
		[PXDBString(3, IsKey = true)]
		[PXDBDefault(typeof(APRegister.docType))]
		[PXUIField(DisplayName = "Type", Visibility = PXUIVisibility.SelectorVisible, Enabled = false, TabOrder = 0)]
		public virtual String? DocType { get; set; }
		#endregion

		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

		/// <summary>
		/// Document Reference nnumber
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDBDefault(typeof(APRegister.refNbr))]
		[PXParent(typeof(Select<APRegister, Where<APRegister.docType, Equal<Current<APPaymentProcessorBill.docType>>, And<APRegister.refNbr, Equal<Current<APPaymentProcessorBill.refNbr>>>>>))]
		[PXUIField(DisplayName = "Reference Nbr.", Enabled = false)]
		public virtual String? RefNbr { get; set; }

		#endregion

		#region ExternalInvoiceID
		public abstract class externalBillID : PX.Data.BQL.BqlString.Field<externalBillID> { }

		/// <summary>
		/// External payment processor bill id
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "External Bill ID")]
		public virtual string? ExternalBillID { get; set; }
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
