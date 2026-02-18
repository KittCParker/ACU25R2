using System;
using PX.Data;
using PX.SM;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.Common;

namespace PX.Objects.SO
{
	[PXProjection(typeof(Select<NotificationSetup,
		Where<NotificationSetup.module, Equal<PXModule.so>>>), Persistent = true)]
    [Serializable]
	public partial class SONotification : NotificationSetup
	{
		#region Keys
		public new class PK : PrimaryKeyOf<SONotification>.By<setupID>
		{
			public static SONotification Find(PXGraph graph, Guid? setupID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, setupID, options); 
		}
		public new static class FK
		{
			public class Branch : GL.Branch.PK.ForeignKeyOf<SONotification>.By<nBranchID> { }
			public class Report : SiteMap.PK.ForeignKeyOf<SONotification>.By<reportID> { }
			public class DefaultPrinter : SMPrinter.PK.ForeignKeyOf<SONotification>.By<defaultPrinterID> { }
			public class Carrier : CS.Carrier.PK.ForeignKeyOf<SONotification>.By<shipVia> { }
		}
		#endregion
		#region SetupID
		public new abstract class setupID : PX.Data.BQL.BqlGuid.Field<setupID> { }
		#endregion
		#region Module
		public new abstract class module : PX.Data.BQL.BqlString.Field<module> { }
		[PXDBString(2, IsFixed = true, IsKey = true)]
		[PXDefault(PXModule.SO)]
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
		[PXDefault(SONotificationSource.Customer)]
		[PXDBString(10, InputMask = ">aaaaaaaaaa")]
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
		[PXDBString(8, InputMask = "CC.CC.CC.CC")]
		[PXUIField(DisplayName = "Report ID")]
		[PXSelector(typeof(Search<SiteMap.screenID,
			Where<SiteMap.screenID, Like<PXModule.so_>,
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

		#region ShipVia
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Ship Via")]
		[PXSelector(typeof(Search<Carrier.carrierID>), DescriptionField = typeof(Carrier.description), CacheGlobal = true)]
		public override String ShipVia { get; set; }
		public new abstract class shipVia : PX.Data.BQL.BqlString.Field<shipVia> { }
		#endregion
	}

	public class SONotificationSource
	{
		public const string Customer = "Customer";
		public class customer : PX.Data.BQL.BqlString.Constant<customer> { public customer() : base(Customer) { } }
	}

	public class SONotificationCD
	{
		public const string SalesOrder = "SALES ORDER";
		public class salesOrder : PX.Data.BQL.BqlString.Constant<salesOrder> { public salesOrder() : base(SalesOrder) { } }

		public const string SalesOrderPayLink = "SALES ORDER PAY LINK";
		public class salesOrderPayLink : PX.Data.BQL.BqlString.Constant<salesOrderPayLink> { public salesOrderPayLink() : base(SalesOrderPayLink) { } }

		public const string SOInvoice = "SO INVOICE";
		public class soInvoice : PX.Data.BQL.BqlString.Constant<soInvoice> { public soInvoice() : base(SOInvoice) { } }
	}
}
