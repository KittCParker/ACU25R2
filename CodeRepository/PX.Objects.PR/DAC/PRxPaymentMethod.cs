using PX.Api;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.SM;
using System;

namespace PX.Objects.PR
{
	/// <summary>
	/// Payroll Module's extension of the PaymentMethod DAC.
	/// </summary>
	public sealed class PRxPaymentMethod : PXCacheExtension<PaymentMethod>
	{
		private const short _DefaultStubLines = 12;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		#region UseForPR
		public abstract class useForPR : PX.Data.BQL.BqlBool.Field<useForPR> { }
		[PXDBBool]
		[PXUIEnabled(typeof(Where<PaymentMethod.paymentType, NotEqual<PaymentMethodType.posTerminal>,
				And<Where<PaymentMethod.paymentType, NotEqual<PaymentMethodType.eft>,
				And<Where<PaymentMethod.paymentType, NotEqual<PaymentMethodType.externalPaymentProcessor>>>>>>))]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Use in PR", Visibility = PXUIVisibility.SelectorVisible)]
		public bool? UseForPR { get; set; }
		#endregion

		#region PRProcessing
		[PXString]
		[PRxPaymentMethod.prProcessing.List]
		[PXDefault(prProcessing.PrintChecks, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBCalced(typeof(Switch<Case<Where<PRxPaymentMethod.prCreateBatchPayment, Equal<True>>, prProcessing.createBatchPayment>, prProcessing.printChecks>), typeof(string))]
		public string PRProcessing { get; set; }
		public abstract class prProcessing : PX.Data.BQL.BqlString.Field<prProcessing>
		{
			public const string PrintChecks = "P";
			public const string CreateBatchPayment = "B";

			public class printChecks : PX.Data.BQL.BqlString.Constant<printChecks>
			{
				public printChecks() : base(PrintChecks) { }
			}

			public class createBatchPayment : PX.Data.BQL.BqlString.Constant<createBatchPayment>
			{
				public createBatchPayment() : base(CreateBatchPayment) { }
			}

			public class ListAttribute : PXStringListAttribute
			{
				public ListAttribute()
					: base(new string[] { PrintChecks, CreateBatchPayment },
							new string[] { Messages.PrintChecks, Messages.CreateBatchPayment })
				{
				}
			}
		}
		#endregion

		#region PRBatchExportSYMappingID
		public abstract class prBatchExportSYMappingID : PX.Data.BQL.BqlGuid.Field<prBatchExportSYMappingID> { }
		[PXDBGuid]
		[PXUIField(DisplayName = "Export Scenario", Visibility = PXUIVisibility.Visible)]
		[PXSelector(typeof(Search<SYMapping.mappingID, Where<SYMapping.mappingType, Equal<SYMapping.mappingType.typeExport>>>), SubstituteKey = typeof(SYMapping.name))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIRequired(typeof(Where<PRxPaymentMethod.useForPR, Equal<True>,
			And<PRxPaymentMethod.prCreateBatchPayment, Equal<True>>>))]
		[PXUIVisible(typeof(Where<PRxPaymentMethod.prCreateBatchPayment.IsEqual<True>>))]
		public Guid? PRBatchExportSYMappingID { get; set; }
		#endregion

		#region PRSkipPaymentsWithZeroAmounts
		public abstract class prSkipPaymentsWithZeroAmounts : PX.Data.BQL.BqlBool.Field<prSkipPaymentsWithZeroAmounts> { }
		/// <summary>
		/// A boolean value that specifies (if set to <see langword="true" />) that zero amount direct deposit split records should not be created.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Skip Payments with Zero Amounts", Visibility = PXUIVisibility.Visible)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIVisible(typeof(Where<PRxPaymentMethod.prCreateBatchPayment.IsEqual<True>>))]
		public bool? PRSkipPaymentsWithZeroAmounts { get; set; }
		#endregion

		#region PRPrintChecks
		public abstract class prPrintChecks : PX.Data.BQL.BqlBool.Field<prPrintChecks> { }
		[PXDBBool]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Print Checks")]
		public bool? PRPrintChecks { get; set; }
		#endregion

		#region PRCreateBatchPayment
		public abstract class prCreateBatchPayment : PX.Data.BQL.BqlBool.Field<prCreateBatchPayment> { }
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Create Batch Payment")]
		public bool? PRCreateBatchPayment { get; set; }
		#endregion

		#region PRCheckReportID
		public abstract class prCheckReportID : PX.Data.BQL.BqlString.Field<prCheckReportID> { }
		[PXDBString(8, InputMask = "CC.CC.CC.CC")]
		[PXUIField(DisplayName = "Report")]
		[PXSelector(typeof(Search<SiteMap.screenID,
				Where<SiteMap.screenID, Like<pr_>,
					And<Where<SiteMap.url, Like<Common.urlReports>, Or<SiteMap.url, Like<urlReportsInNewUi>>>>>>),
			typeof(SiteMap.screenID), typeof(SiteMap.title),
			Headers = new string[] { CA.Messages.ReportID, CA.Messages.ReportName },
			DescriptionField = typeof(SiteMap.title))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIRequired(typeof(Where<PRxPaymentMethod.useForPR, Equal<True>,
			And<PRxPaymentMethod.prPrintChecks, Equal<True>>>))]
		[PXUIVisible(typeof(Where<PRxPaymentMethod.prPrintChecks.IsNotEqual<False>>))]
		public string PRCheckReportID { get; set; }
		#endregion

		/// <summary>
		/// A boolean value that specifies (if set to <see langword="true" />) that the payment method will use the detailed report for the Pay Stubs screen.
		/// </summary>
		#region UseDetailedPayStubReport
		[PXDBBool]
		[PXUIField(DisplayName = "Use Detailed Pay Stub Report")]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public bool? UseDetailedPayStubReport { get; set; }
		public abstract class useDetailedPayStubReport : PX.Data.BQL.BqlBool.Field<useDetailedPayStubReport> { }
		#endregion
	}
}
