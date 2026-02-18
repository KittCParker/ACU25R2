#nullable enable
using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP.PaymentProcessor.DAC
{
	/// <summary>
	/// AP external payment processor
	/// </summary>
	[PXCacheName("External Payment Processor")]
	[PXPrimaryGraph(typeof(APExternalPaymentProcessorMaint))]
	public class APExternalPaymentProcessor : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<APExternalPaymentProcessor>.By<externalPaymentProcessorID>
		{
			public static APExternalPaymentProcessor Find(PXGraph graph, string externalPaymentProcessorID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, externalPaymentProcessorID, options);
		}

		#endregion

		#region ExternalPaymentProcessorID
		public abstract class externalPaymentProcessorID : PX.Data.BQL.BqlString.Field<externalPaymentProcessorID> { }

		/// <summary>
		/// AP external payment processor id
		/// </summary>
		[PXDefault]
		[PXDBString(10, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Payment Processor ID")]
		[PXSelector(typeof(Search<externalPaymentProcessorID>))]
		public virtual string? ExternalPaymentProcessorID { get; set; }
		#endregion

		#region Name
		public abstract class name : PX.Data.BQL.BqlString.Field<name> { }

		/// <summary>
		/// Name
		/// </summary>
		[PXDBString(60, IsUnicode = true)]
		[PXUIField(DisplayName = "Name")]
		public virtual string? Name { get; set; }
		#endregion

		#region Type
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }

		/// <summary>
		/// Type
		/// </summary>
		[PXDBString]
		[PXDefault(APExternalPaymentPocessorType.BillCom)]
		[APExternalPaymentPocessorType.List]
		[PXUIField(DisplayName = "Plug-In", Required = true)]
		public virtual string Type { get; set; } = null!;
		#endregion

		#region IsActive
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }

		/// <summary>
		/// Is active
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Active")]
		public virtual bool? IsActive { get; set; }
		#endregion

		#region IsProduction
		public abstract class isProduction : PX.Data.BQL.BqlBool.Field<isProduction> { }

		/// <summary>
		/// Is Production
		/// </summary>
		[PXDBBool]
		[PXDefault(true)]
		[PXUIField(DisplayName = "For Production Use")]
		public virtual bool? IsProduction { get; set; }
		#endregion

		#region DisclaimerMessage
		public abstract class disclaimerMessage : PX.Data.BQL.BqlString.Field<disclaimerMessage> { }

		/// <summary>
		/// Disclaimer Message
		/// </summary>
		[PXString(128, IsUnicode = true)]
		[PXUIField(DisplayName = "Disclaimer Message", Enabled = false, Visible = false)]
		public virtual string DisclaimerMessage => PXMessages.LocalizeNoPrefix(Messages.BillcomDisclaimerMessage);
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

		#region UserSessionStore
		/// <summary>
		/// User session store
		/// </summary>
		public UserSessionStore? UserSessionStore { get; set; }
		#endregion
	}
}
