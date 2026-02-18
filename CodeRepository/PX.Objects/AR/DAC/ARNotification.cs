using System;
using PX.Data;
using PX.SM;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.Common;

namespace PX.Objects.AR
{	
	/// <summary>
	/// A projection DAC which represents a pre-defined <see cref="NotificationSetup">
	/// record in the Accounts Receivable module. The records of this type provide default 
	/// values for <see cref="NotificationSource"> mailing source settings</see> of customer 
	/// classes, which in turn provide default values for mailings configured for particular 
	/// customers. Entities of this type are edited on the Mailing Settings tab of the Accounts 
	/// Receivable Preferences (AR101000) form, which corresponds to the <see cref="ARSetupMaint"/> graph.
	/// </summary>
	[PXProjection(typeof(Select<NotificationSetup,
		Where<NotificationSetup.module, Equal<PXModule.ar>>>), Persistent = true)]
    [Serializable]
	[PXCacheName(Messages.ARNotification)]
	public partial class ARNotification : NotificationSetup
	{
		#region Keys
		public new class PK : PrimaryKeyOf<ARNotification>.By<setupID>
		{
			public static ARNotification Find(PXGraph graph, Guid? setupID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, setupID, options);
		}
		#endregion
		#region SetupID
		public new abstract class setupID : PX.Data.BQL.BqlGuid.Field<setupID> { }
		#endregion
		#region Module
		public new abstract class module : PX.Data.BQL.BqlString.Field<module> { }
		/// <summary>
		/// The module to which the mailing source settings belong.
		/// This field is a part of the compound key of the record.
		/// </summary>
		/// <value>
		/// The value of this field is always equal to <see cref="PXModule.AR"/>.
		/// </value>
		[PXDBString(2, IsFixed = true, IsKey = true)]
		[PXDefault(PXModule.AR)]
		public override string Module
		{
			get
			{
				return this._Module;
			}
			set
			{
				this._Module = value;
			}
		}
		#endregion
		#region SourceCD
		public new abstract class sourceCD : PX.Data.BQL.BqlString.Field<sourceCD> { }		
		/// <summary>
		/// The name of the source object of email notifications.
		/// This field is a part of the compound key of the record.
		/// </summary>
		/// <value>
		/// Defaults to <see cref="ARNotificationSource.Customer"/>.
		/// </value>
		[PXDefault(ARNotificationSource.Customer)]
		[PXDBString(10, IsKey = true, InputMask = "")]
		public override string SourceCD
		{
			get
			{
				return this._SourceCD;
			}
			set
			{
				this._SourceCD = value;
			}
		}
		#endregion
		#region NBranchID
		public new abstract class nBranchID : PX.Data.BQL.BqlInt.Field<nBranchID> { }
		#endregion
		#region NotificationCD
		public new abstract class notificationCD : PX.Data.BQL.BqlString.Field<notificationCD> { }
		#endregion
		#region ReportID
		public new abstract class reportID : PX.Data.BQL.BqlString.Field<reportID> { }
		/// <summary>
		/// The unique identifier of the report that should be
		/// attached to the notification email.
		/// </summary>
		[PXDBString(8, InputMask = "CC.CC.CC.CC")]
		[PXUIField(DisplayName = "Report")]
		[PXSelector(typeof(Search<SiteMap.screenID,
			Where<SiteMap.screenID, Like<PXModule.ar_>,
				And<Where<SiteMap.url, Like<Common.urlReports>, Or<SiteMap.url, Like<urlReportsInNewUi>>>>>,
			OrderBy<Asc<SiteMap.screenID>>>), typeof(SiteMap.screenID), typeof(SiteMap.title),
			Headers = new string[] { CA.Messages.ReportID, CA.Messages.ReportName },
			DescriptionField = typeof(SiteMap.title))]
		public override String ReportID
		{
			get
			{
				return this._ReportID;
			}
			set
			{
				this._ReportID = value;
			}
		}
		#endregion
		#region DefaultPrinterID
		public new abstract class defaultPrinterID : PX.Data.BQL.BqlGuid.Field<defaultPrinterID> { }
		#endregion
		#region TemplateID
		public abstract class templateID : PX.Data.IBqlField { }
		#endregion
		#region Active
		public new abstract class active : PX.Data.BQL.BqlBool.Field<active> { }
		#endregion
	}

	public class ARNotificationSource
	{
		public const string Customer = "Customer";
		public class customer : PX.Data.BQL.BqlString.Constant<customer> { public customer() : base(Customer) { } }
	}

	public class ARNotificationCD
	{
		public const string Invoice = "INVOICE";
		public class invoice : PX.Data.BQL.BqlString.Constant<invoice> { public invoice() : base(Invoice) { } }

		public const string InvoicePayLink = "INVOICE PAY LINK";
		public class invoicePayLink : PX.Data.BQL.BqlString.Constant<invoicePayLink> { public invoicePayLink() : base(InvoicePayLink) { } }
	}
}
