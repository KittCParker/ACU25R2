#nullable enable
using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP payment processor account user.
	/// </summary>
	[PXCacheName("Payment Processor Account User")]
	public class APPaymentProcessorAccountUser : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APPaymentProcessorAccountUser>.By<externalPaymentProcessorID, organizationID, externalID>
		{
			public static APPaymentProcessorAccountUser Find(PXGraph graph, string externalPaymentProcessorID, int? organizationID, string externalID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, externalPaymentProcessorID, organizationID, externalID, options);
		}

		public static class FK
		{
			public class ExternalPaymentProcessorKey : APExternalPaymentProcessor.PK.ForeignKeyOf<APPaymentProcessorAccountUser>.By<externalPaymentProcessorID> { }
			public class OrganizationKey : Organization.PK.ForeignKeyOf<APPaymentProcessorAccountUser>.By<organizationID> { }
			public class PaymentProcessorOrganizationKey : APPaymentProcessorOrganization.PK.ForeignKeyOf<APPaymentProcessorAccountUser>.By<externalPaymentProcessorID, organizationID> { }

		}
		#endregion

		#region ExternalPaymentProcessorID
		public abstract class externalPaymentProcessorID : PX.Data.BQL.BqlString.Field<externalPaymentProcessorID> { }

		/// <summary>
		/// External payment processor id.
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

		#region ExternalID
		public abstract class externalID : PX.Data.BQL.BqlString.Field<externalID> { }

		/// <summary>
		/// External ID of the bank account user.
		/// </summary>
		[PXDBString(50, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "External ID", Enabled = false, Visible = false)]
		public virtual string? ExternalID
		{
			get;
			set;
		}
		#endregion

		#region ExternalAccountID
		public abstract class externalAccountID : PX.Data.BQL.BqlString.Field<externalAccountID> { }

		/// <summary>
		/// External Account id
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXSelector(typeof(APPaymentProcessorAccount.externalAccountID))]
		[PXUIField(DisplayName = "External Account ID", Enabled = false, Visible = false)]
		public virtual string? ExternalAccountID
		{
			get;
			set;
		}
		#endregion

		#region ExternalAccountStatus
		public abstract class externalAccountStatus : PX.Data.BQL.BqlString.Field<externalAccountStatus> { }

		/// <summary>
		/// External account status
		/// </summary>
		[PXString(1, IsFixed = true)]
		[AccountStatus.List]
		[PXFormula(typeof(Selector<externalAccountID, APPaymentProcessorAccount.status>))]
		[PXUIField(DisplayName = "Account Status", Enabled = false)]
		public virtual string? ExternalAccountStatus { get; set; }

		#endregion

		#region ExternalUserID
		public abstract class externalUserID : PX.Data.BQL.BqlString.Field<externalUserID> { }

		/// <summary>
		/// External User id
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "External User ID", Enabled = false, Visible = false)]
		public virtual string? ExternalUserID
		{
			get;
			set;
		}
		#endregion

		#region Verification Status
		public abstract class verificationStatus : PX.Data.BQL.BqlString.Field<verificationStatus> { }

		/// <summary>
		/// Verification Status
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(PaymentProcessor.VerificationStatus.Unverified)]
		[VerificationStatus.List]
		[PXUIField(DisplayName = "Verification status", Enabled = false, Visible = false)]
		public virtual string? VerificationStatus { get; set; }
		#endregion

		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <summary>
		/// Status
		/// </summary>
		[PXString(1, IsFixed = true)]
		[AccountUserStatus.List]
		[PXUIField(DisplayName = "Verification Status", Enabled = false)]
		public virtual string? Status
		{
			[PXDependsOnFields(typeof(verificationStatus), typeof(externalAccountStatus))]
			get
			{
				if (VerificationStatus == PaymentProcessor.VerificationStatus.Unverified
					&& ExternalAccountStatus == AccountStatus.Pending)
					return AccountUserStatus.Pending;
				if (VerificationStatus == PaymentProcessor.VerificationStatus.Nominated
					&& ExternalAccountStatus == AccountStatus.Active)
					return AccountUserStatus.Nominated;
				if (VerificationStatus == PaymentProcessor.VerificationStatus.Verified
					&& ExternalAccountStatus == AccountStatus.Active)
					return AccountUserStatus.Verified;
				return AccountUserStatus.Disabled;
			}
			set
			{
			}
		}
		#endregion

		#region CanBeDisabled
		public abstract class canBeDisabled : PX.Data.BQL.BqlBool.Field<canBeDisabled> { }

		/// <summary>
		/// Can be disabled (for Disable action state)
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false)]
		public bool? CanBeDisabled => VerificationStatus == PaymentProcessor.VerificationStatus.Verified || VerificationStatus == PaymentProcessor.VerificationStatus.Nominated;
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
