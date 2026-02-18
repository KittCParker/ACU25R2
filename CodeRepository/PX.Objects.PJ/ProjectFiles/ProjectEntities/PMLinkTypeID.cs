#nullable enable

using PX.Data.BQL;

namespace PX.Objects.PM.ProjectFiles.ProjectEntities
{
	public static class PMLinkTypeID
	{
		public const string All = "ALL";
		public class all : BqlString.Constant<all>
		{
			public all() : base(All) {}
		}

		public const string Project = "PRJ";
		public class project : BqlString.Constant<project>
		{
			public project() : base(Project) {}
		}

		public const string Subcontract = "SUC";
		public class subcontract : BqlString.Constant<subcontract>
		{
			public subcontract() : base(Subcontract) {}
		}

		public const string ProForma = "PRF";
		public class proForma : BqlString.Constant<proForma>
		{
			public proForma() : base(ProForma) {}
		}

		public const string ProjectTransaction = "PMT";
		public class projectTransaction : BqlString.Constant<projectTransaction>
		{
			public projectTransaction() : base(ProjectTransaction) {}
		}

		public const string ChangeRequest = "CHR";
		public class changeRequest : BqlString.Constant<changeRequest>
		{
			public changeRequest() : base(ChangeRequest) {}
		}

		public const string ChangeOrder = "CHO";
		public class changeOrder : BqlString.Constant<changeOrder>
		{
			public changeOrder() : base(ChangeOrder) {}
		}

		public const string JournalTransaction = "GLT";
		public class journalTransaction : BqlString.Constant<journalTransaction>
		{
			public journalTransaction() : base(JournalTransaction) {}
		}

		public const string CashTransaction = "CAT";
		public class cashTransaction : BqlString.Constant<cashTransaction>
		{
			public cashTransaction() : base(CashTransaction) {}
		}

		public const string ARInvoice = "ARI";
		public class arInvoice : BqlString.Constant<arInvoice>
		{
			public arInvoice() : base(ARInvoice) {}
		}

		public const string APInvoice = "API";
		public class apInvoice : BqlString.Constant<apInvoice>
		{
			public apInvoice() : base(APInvoice) {}
		}

		public const string SalesOrder = "SOO";
		public class salesOrder : BqlString.Constant<salesOrder>
		{
			public salesOrder() : base(SalesOrder) {}
		}

		public const string PurchaseOrder = "POO";
		public class purchaseOrder : BqlString.Constant<purchaseOrder>
		{
			public purchaseOrder() : base(PurchaseOrder) {}
		}

		public const string PurchaseReceipt = "POR";
		public class purchaseReceipt : BqlString.Constant<purchaseReceipt>
		{
			public purchaseReceipt() : base(PurchaseReceipt) {}
		}

		public const string ComplianceDocument = "COD";
		public class complianceDocument : BqlString.Constant<complianceDocument>
		{
			public complianceDocument() : base(ComplianceDocument) {}
		}

		public const string Submittal = "PJS";
		public class submittal : BqlString.Constant<submittal>
		{
			public submittal() : base(Submittal) {}
		}

		public const string DrawingLog = "DRL";
		public class drawingLog : BqlString.Constant<drawingLog>
		{
			public drawingLog() : base(DrawingLog) {}
		}

		public const string PhotoLog = "PHL";
		public class photoLog : BqlString.Constant<photoLog>
		{
			public photoLog() : base(PhotoLog) {}
		}

		public const string RequestForInformation = "RFI";
		public class requestForInformation : BqlString.Constant<requestForInformation>
		{
			public requestForInformation() : base(RequestForInformation) {}
		}

		public const string ProjectIssue = "PIS";
		public class projectIssue : BqlString.Constant<projectIssue>
		{
			public projectIssue() : base(ProjectIssue) {}
		}

		public const string DailyFieldReport = "DFR";
		public class dailyFieldReport : BqlString.Constant<dailyFieldReport>
		{
			public dailyFieldReport() : base(DailyFieldReport) {}
		}

		public const string Opportunity = "CRO";
		public class opportunity : BqlString.Constant<opportunity>
		{
			public opportunity() : base(Opportunity) {}
		}

		public const string ProjectQuote = "PMQ";
		public class projectQuote : BqlString.Constant<projectQuote>
		{
			public projectQuote() : base(ProjectQuote) {}
		}

		public const string EmployeeTimeCard = "MTC";
		public class employeeTimeCard : BqlString.Constant<employeeTimeCard>
		{
			public employeeTimeCard() : base(EmployeeTimeCard) {}
		}

		public const string EquipmentTimeCard = "QTC";
		public class equipmentTimeCard : BqlString.Constant<equipmentTimeCard>
		{
			public equipmentTimeCard() : base(EquipmentTimeCard) {}
		}

		public const string ExpenseClaim = "EXC";
		public class expenseClaim : BqlString.Constant<expenseClaim>
		{
			public expenseClaim() : base(ExpenseClaim) {}
		}

		public const string ExpenseReceipt = "EXR";
		public class expenseReceipt : BqlString.Constant<expenseReceipt>
		{
			public expenseReceipt() : base(ExpenseReceipt) {}
		}

		public const string INAdjustment = "INA";
		public class inAdjustment : BqlString.Constant<inAdjustment>
		{
			public inAdjustment() : base(INAdjustment) {}
		}

		public const string FSAppointment = "FSA";
		public class fsAppointment : BqlString.Constant<fsAppointment>
		{
			public fsAppointment() : base(FSAppointment) {}
		}

		public const string CostProjectionByDate = "CPD";
		public class costProjectionByDate : BqlString.Constant<costProjectionByDate>
		{
			public costProjectionByDate() : base(CostProjectionByDate) {}
		}

		public const string INIssue = "INI";
		public class inIssue : BqlString.Constant<inIssue>
		{
			public inIssue() : base(INIssue) {}
		}

		public const string ProductionOrder = "AMO";
		public class productionOrder : BqlString.Constant<productionOrder>
		{
			public productionOrder() : base(ProductionOrder) {}
		}

		public const string ProjectTask = "PRT";
		public class projectTask : BqlString.Constant<projectTask>
		{
			public projectTask() : base(ProjectTask) {}
		}

		public const string INReceipt = "INR";
		public class inReceipt : BqlString.Constant<inReceipt>
		{
			public inReceipt() : base(INReceipt) {}
		}

		public const string INTransfer = "INT";
		public class inTransfer : BqlString.Constant<inTransfer>
		{
			public inTransfer() : base(INTransfer) {}
		}

		public const string ServiceContract = "FSC";
		public class serviceContract : BqlString.Constant<serviceContract>
		{
			public serviceContract() : base(ServiceContract) {}
		}

		public const string ServiceOrder = "FSO";
		public class serviceOrder : BqlString.Constant<serviceOrder>
		{
			public serviceOrder() : base(ServiceOrder) {}
		}

		public const string WipAdjustment = "PWA";
		public class wipAdjustment : BqlString.Constant<wipAdjustment>
		{
			public wipAdjustment() : base(WipAdjustment) {}
		}
	}
}
