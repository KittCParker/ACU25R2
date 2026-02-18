#nullable enable
using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;
using PX.PaymentProcessor.Data;
using PX.SM;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP external payment processor user
	/// </summary>
	[PXCacheName("Payment Processor Users")]
	public class APPaymentProcessorUser : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APPaymentProcessorUser>.By<externalPaymentProcessorID, organizationID, userID>
		{
			public static APPaymentProcessorUser Find(PXGraph graph, string externalPaymentProcessorID, int? organizationID, Guid? userID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, externalPaymentProcessorID, organizationID, userID, options);
		}

		public static class FK
		{
			public class ExternalPaymentProcessorKey : APExternalPaymentProcessor.PK.ForeignKeyOf<APPaymentProcessorUser>.By<externalPaymentProcessorID> { }
			public class UserKey : Users.PK.ForeignKeyOf<APPaymentProcessorUser>.By<userID> { }
			public class OrganizationKey : Organization.PK.ForeignKeyOf<APPaymentProcessorUser>.By<organizationID> { }
			public class PaymentProcessorOrganizationKey : APPaymentProcessorOrganization.PK.ForeignKeyOf<APPaymentProcessorUser>.By<externalPaymentProcessorID, organizationID> { }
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

		/// <summary>
		/// Organization id
		/// </summary>
		#endregion

		#region OrganizationID
		[PXDBDefault(typeof(APPaymentProcessorOrganization.organizationID))]
		[Organization(true, IsKey = true)]
		[PXForeignReference(typeof(FK.OrganizationKey))]
		[PXUIField(DisplayName = "Company ID", Enabled = false, Visible = false)]
		[PXParent(typeof(FK.PaymentProcessorOrganizationKey))]

		public virtual int? OrganizationID { get; set; }
		public abstract class organizationID : PX.Data.BQL.BqlInt.Field<organizationID> { }
		#endregion

		#region UserID
		public abstract class userID : PX.Data.BQL.BqlGuid.Field<userID> { }

		/// <summary>
		/// The identifier of the user.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="Users.PKID">Users.PKID</see> field.
		/// </value>
		[PXDBGuid(IsKey = true)]
		[PXForeignReference(typeof(FK.UserKey))]
		[PXSelector(typeof(Search<Users.pKID>), SubstituteKey = typeof(Users.username))]
		[PXUIField(DisplayName = "Username")]
		public virtual Guid? UserID { get; set; }
		#endregion

		#region Status
		public abstract class status : PX.Data.BQL.BqlString.Field<status> { }

		/// <summary>
		/// Status
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(UserStatus.OnboardRequired)]
		[UserStatus.List]
		[PXUIField(DisplayName = "Status", Enabled = false)]
		public virtual string? Status { get; set; }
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

		#region CanBeOnboarded
		public abstract class canBeOnboarded : PX.Data.BQL.BqlBool.Field<canBeOnboarded> { }

		/// <summary>
		/// Can be onboarded state (for Onboard action state)
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Can Be Onboarded", Visible = false)]
		public bool? CanBeOnboarded => Status == UserStatus.OnboardRequired;
		#endregion

		#region CanBeEnabled
		public abstract class canBeEnabled : PX.Data.BQL.BqlBool.Field<canBeEnabled> { }

		/// <summary>
		/// Can be enabled state (for Enable action state)
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Can Be Enabled", Visible = false)]
		public bool? CanBeEnabled => Status == UserStatus.Deactivated;
		#endregion

		#region CanBeDisabled
		public abstract class canBeDisabled : PX.Data.BQL.BqlBool.Field<canBeDisabled> { }

		/// <summary>
		/// Can be disabled state (for Disable action state)
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false)]
		public bool? CanBeDisabled => Status == UserStatus.Onboarded;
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
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
		[PXNote]
		[PXUIField(DisplayName = "NoteID")]
		public virtual Guid? NoteID { get; set; }
		#endregion

		#region Tstamp
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		[PXDBTimestamp]
		[PXUIField(DisplayName = "Tstamp")]
		public virtual byte[]? Tstamp { get; set; }
		#endregion

	}
}
