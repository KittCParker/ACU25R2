using System;

using PX.Api.Webhooks.DAC;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP external payment processor organization
	/// </summary>
	[PXCacheName("Payment Processor Organizations")]
	public class APPaymentProcessorOrganization : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APPaymentProcessorOrganization>.By<externalPaymentProcessorID, organizationID>
		{
			public static APPaymentProcessorOrganization Find(PXGraph graph, string externalPaymentProcessorID, int? organizationID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, externalPaymentProcessorID, organizationID, options);
		}

		public static class FK
		{
			public class ExternalPaymentProcessorKey : APExternalPaymentProcessor.PK.ForeignKeyOf<APPaymentProcessorOrganization>.By<externalPaymentProcessorID> { }
			public class OrganizationKey : Organization.PK.ForeignKeyOf<APPaymentProcessorOrganization>.By<organizationID> { }
		}
		#endregion

		#region ExternalPaymentProcessorID
		public abstract class externalPaymentProcessorID : PX.Data.BQL.BqlString.Field<externalPaymentProcessorID> { }

		/// <summary>
		/// External payment processor id
		/// </summary>
		[PXDBString(10, IsUnicode = true, IsKey = true)]
		[PXDBDefault(typeof(APExternalPaymentProcessor.externalPaymentProcessorID))]
		[PXParent(typeof(FK.ExternalPaymentProcessorKey))]
		public virtual string ExternalPaymentProcessorID { get; set; }

		/// <summary>
		/// Organization id
		/// </summary>
		#endregion

		#region OrganizationID
		[Organization(true, IsKey = true)]
		[PXForeignReference(typeof(FK.OrganizationKey))]
		[PXUIField(DisplayName = "Company ID")]

		public virtual int? OrganizationID { get; set; }
		public abstract class organizationID : PX.Data.BQL.BqlInt.Field<organizationID> { }
		#endregion

		#region IsOnboarded
		public abstract class isOnboarded : PX.Data.BQL.BqlBool.Field<isOnboarded> { }

		/// <summary>
		/// Is onboarded
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Onboarded", Enabled = false)]
		public virtual bool? IsOnboarded { get; set; }
		#endregion

		#region CanBeOnboarded
		public abstract class canBeOnboarded : PX.Data.BQL.BqlBool.Field<canBeOnboarded> { }

		/// <summary>
		/// Can be onboarded state (for Onboard action state)
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false)]
		public bool? CanBeOnboarded => !IsOnboarded;
		#endregion

		#region ExternalOrganizationID
		public abstract class externalOrganizationID : PX.Data.BQL.BqlString.Field<externalOrganizationID> { }

		/// <summary>
		/// External organization id
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "External Org. ID", Visible = false, Enabled = false)]
		public virtual string ExternalOrganizationID
		{
			get;
			set;
		}
		#endregion

		#region WebhookID
		public abstract class webhookID : PX.Data.BQL.BqlGuid.Field<webhookID> { }
		/// <summary>
		/// Acumatica specidic Webhook Id. Id points to a database record with the webhook handler.
		/// </summary>
		[PXDBGuid]
		[PXForeignReference(typeof(Field<webhookID>.IsRelatedTo<WebHook.webHookID>))]
		[PXSelector(typeof(Search<WebHook.webHookID>),
			SubstituteKey = typeof(WebHook.name),
			DescriptionField = typeof(WebHook.name))]
		[PXUIField(DisplayName = "Webhook", Enabled = false)]
		public virtual Guid? WebhookID
		{
			get;
			set;
		}
		#endregion

		#region ExternalWebhookID
		public abstract class externalWebhookID : PX.Data.BQL.BqlGuid.Field<externalWebhookID> { }
		/// <summary>
		/// The external system identifier of the webhook. The ID points to an external system record with a webhook handler.
		/// </summary>
		[PXDBString(50)]
		public virtual string ExternalWebhookID
		{
			get;
			set;
		}
		#endregion

		#region WebhookSecurityKey
		public abstract class webhookSecurityKey : PX.Data.BQL.BqlGuid.Field<webhookSecurityKey> { }
		/// <summary>
		/// Webhook Security Key.
		/// </summary>
		[PXDBString(36, IsUnicode = false)]
		public virtual string WebhookSecurityKey
		{
			get;
			set;
		}
		#endregion

		#region CanSubscribe
		public abstract class canSubscribe : PX.Data.BQL.BqlBool.Field<canSubscribe> { }

		/// <summary>
		/// Can Subscribe (for SubscribeWebhook action state)
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false)]
		public bool? CanSubscribe => IsOnboarded == true && WebhookID == null;
		#endregion

		#region CanUnSubscribe
		public abstract class canUnSubscribe : PX.Data.BQL.BqlBool.Field<canUnSubscribe> { }

		/// <summary>
		/// Can Unsubscribe (for UnSubscribeWebhook action state)
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false)]
		public bool? CanUnSubscribe => WebhookID != null;
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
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
		public virtual string LastModifiedByScreenID { get; set; }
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
		public virtual byte[] Tstamp { get; set; }
		#endregion

	}
}
