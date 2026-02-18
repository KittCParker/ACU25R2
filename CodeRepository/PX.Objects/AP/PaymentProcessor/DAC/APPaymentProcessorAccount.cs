#nullable enable
using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CA;
using PX.Objects.GL;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP payment processor account
	/// </summary>
	[PXCacheName("Payment Processor Accounts")]
	public class APPaymentProcessorAccount : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APPaymentProcessorAccount>.By<externalPaymentProcessorID, organizationID, externalAccountID>
		{
			public static APPaymentProcessorAccount Find(PXGraph graph, string externalPaymentProcessorID, int organizationID, string externalAccountID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, externalPaymentProcessorID, organizationID, externalAccountID, options);
		}

		public static class FK
		{
			public class ExternalPaymentProcessorKey : APExternalPaymentProcessor.PK.ForeignKeyOf<APPaymentProcessorAccount>.By<externalPaymentProcessorID> { }
			public class CashAccountKey : CashAccount.PK.ForeignKeyOf<APPaymentProcessorAccount>.By<cashAccountID> { }
			public class OrganizationKey : Organization.PK.ForeignKeyOf<APPaymentProcessorAccount>.By<organizationID> { }
			public class PaymentProcessorOrganizationKey : APPaymentProcessorOrganization.PK.ForeignKeyOf<APPaymentProcessorAccount>.By<externalPaymentProcessorID, organizationID> { }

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
		[PXDBDefault(typeof(APPaymentProcessorOrganization.organizationID))]
		[Organization(true, IsKey = true)]
		[PXForeignReference(typeof(FK.OrganizationKey))]
		[PXUIField(DisplayName = "Company ID", Enabled = false, Visible = false)]
		[PXParent(typeof(FK.PaymentProcessorOrganizationKey))]
		public virtual int? OrganizationID { get; set; }
		#endregion

		#region ExternalAccountID
		public abstract class externalAccountID : PX.Data.BQL.BqlString.Field<externalAccountID> { }

		/// <summary>
		/// External Account id
		/// </summary>
		[PXDBString(50, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "External Account ID", Enabled = false, Visible = false)]
		public virtual string? ExternalAccountID
		{
			get;
			set;
		}
		#endregion

		#region ExternalAccountBank
		public abstract class externalAccountBank : PX.Data.BQL.BqlString.Field<externalAccountBank> { }

		/// <summary>
		/// External Account Bank Name
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "Bank", Enabled = false)]
		public virtual string? ExternalAccountBank
		{
			get;
			set;
		}
		#endregion

		#region ExternalAccountType
		public abstract class externalAccountType : PX.Data.BQL.BqlString.Field<externalAccountType> { }

		/// <summary>
		/// External Account Bank Name
		/// </summary>
		[PXDBString(10, IsUnicode = true)]
		[PXUIField(DisplayName = "Account Type", Enabled = false)]
		public virtual string? ExternalAccountType
		{
			get;
			set;
		}
		#endregion

		#region ExternalAccountName
		public abstract class externalAccountName : PX.Data.BQL.BqlString.Field<externalAccountName> { }

		/// <summary>
		/// External Account Name
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "Account Holder", Enabled = false)]
		public virtual string? ExternalAccountName
		{
			get;
			set;
		}
		#endregion

		#region ExternalAccountRoutingNumber
		public abstract class externalAccountRoutingNumber : PX.Data.BQL.BqlString.Field<externalAccountRoutingNumber> { }

		/// <summary>
		/// External Account Routing Number
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "Routing Number", Enabled = false)]
		public virtual string? ExternalAccountRoutingNumber
		{
			get;
			set;
		}
		#endregion

		#region ExternalAccountNumber
		public abstract class externalAccountNumber : PX.Data.BQL.BqlString.Field<externalAccountNumber> { }

		/// <summary>
		/// External Account Number
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "Account Number", Enabled = false)]
		public virtual string? ExternalAccountNumber
		{
			get;
			set;
		}
		#endregion

		#region CashAccountID
		public abstract class cashAccountID : PX.Data.BQL.BqlInt.Field<cashAccountID> { }
		/// <summary>
		/// The Acumatica specific cash account id which is linked to a external funding account.
		/// </summary>
		[CashAccount(typeof(Search2<CashAccount.cashAccountID,
						LeftJoin<Branch, On<Branch.branchID, Equal<CashAccount.branchID>>>,
						Where2<Match<Current<AccessInfo.userName>>,
							And<CashAccount.active, Equal<True>,
							And<Branch.organizationID, Equal<Current<organizationID>>>>>>),
			DisplayName = "Cash Account", Visibility = PXUIVisibility.Visible, DescriptionField = typeof(CashAccount.descr))]

		public virtual int? CashAccountID { get; set; }
		#endregion

		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <summary>
		/// Status
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(AccountStatus.Pending)]
		[AccountStatus.List]
		[PXUIField(DisplayName = "Status", Enabled = false)]
		public virtual string? Status { get; set; }
		#endregion

		#region IsActive
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }

		/// <summary>
		/// Is active or not
		/// </summary>
		[PXDBBool]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Active", Visible = false, Enabled = false)]
		public virtual bool? IsActive { get; set; }
		#endregion

		#region CanBeDisabled
		public abstract class canBeDisabled : PX.Data.BQL.BqlBool.Field<canBeDisabled> { }

		/// <summary>
		/// Can be disabled state (for Disable action state)
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Can Be Disabled", Visible = false)]
		public bool? CanBeDisabled => IsActive;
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

		#region Noteid
		public abstract class noteid : PX.Data.BQL.BqlGuid.Field<noteid> { }
		[PXNote]
		[PXUIField(DisplayName = "Noteid")]
		public virtual Guid? Noteid { get; set; }
		#endregion

		#region Tstamp
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		[PXDBTimestamp]
		[PXUIField(DisplayName = "Tstamp")]
		public virtual byte[]? Tstamp { get; set; }
		#endregion

	}
}
