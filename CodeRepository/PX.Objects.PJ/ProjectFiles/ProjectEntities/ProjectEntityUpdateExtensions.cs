#nullable enable

using PX.Data;

namespace PX.Objects.PM.ProjectFiles.ProjectEntities
{
	public class ProjectEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<PM.ProjectEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.Project;
		protected override string ProjectIDField => nameof(PM.PMProject.ContractID);

		protected override PXSelectBase Document => Base.Project;

		protected virtual void _(Events.RowPersisted<PM.PMProject> e)
		{
			// For the first save of project ProjectID is int.MinValue in PrePersist.
			if (e.Operation == PXDBOperation.Insert && e.TranStatus == PXTranStatus.Open)
				UpdateProjectEntities();
		}
	}

	public class ProformaEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<PM.ProformaEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ProForma;
		protected override PXSelectBase Document => Base.Document;
	}

	public class ChangeRequestEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<PM.ChangeRequest.ChangeRequestEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ChangeRequest;
		protected override PXSelectBase Document => Base.Document;
	}

	public class ChangeOrderEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<PM.ChangeOrderEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ChangeOrder;
		protected override PXSelectBase Document => Base.Document;
	}

	public class SOOrderEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<SO.SOOrderEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.SalesOrder;
		protected override string GetLinkedDocumentType() => Base.Document.Current.OrderType;
		protected override PXSelectBase Document => Base.Document;
	}

	public class SubmittalEntryProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<PJ.Submittals.PJ.Graphs.SubmittalEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.Submittal;
		protected override PXSelectBase Document => Base.Submittals;
	}

	public class DrawingLogEntryProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<PJ.DrawingLogs.PJ.Graphs.DrawingLogEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.DrawingLog;
		protected override PXSelectBase Document => Base.DrawingLog;
	}

	public class PhotoLogEntryProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<PJ.PhotoLogs.PJ.Graphs.PhotoLogEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.PhotoLog;
		protected override string ProjectIDField => nameof(PJ.PhotoLogs.PJ.DAC.PhotoLog.ProjectId);
		protected override PXSelectBase Document => Base.PhotoLog;
	}

	public class RequestForInformationMaintProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<PJ.RequestsForInformation.PJ.Graphs.RequestForInformationMaint>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.RequestForInformation;
		protected override PXSelectBase Document => Base.RequestForInformation;
	}

	public class ProjectIssueMaintProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<PJ.ProjectsIssue.PJ.Graphs.ProjectIssueMaint>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ProjectIssue;
		protected override PXSelectBase Document => Base.ProjectIssue;
	}

	public class DailyFieldReportEntryProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<PJ.DailyFieldReports.PJ.Graphs.DailyFieldReportEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.DailyFieldReport;
		protected override PXSelectBase Document => Base.DailyFieldReport;
	}

	public class OpportunityMaintProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<CR.OpportunityMaint>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.Opportunity;
		protected override PXSelectBase Document => Base.Opportunity;
	}

	public class PMQuoteMaintProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<PM.PMQuoteMaint>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ProjectQuote;
		protected override PXSelectBase Document => Base.Quote;
	}

	public class TimeCardMaintProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<EP.TimeCardMaint>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.EmployeeTimeCard;
		protected override PXSelectBase Document => Base.Document;
	}

	public class EquipmentTimeCardMaintProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<EP.EquipmentTimeCardMaint>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.EquipmentTimeCard;
		protected override PXSelectBase Document => Base.Document;
	}

	public class SubcontractEntryProjectEntityExtension
		: ProjectEntityUpdateFromDetailsExtension<CN.Subcontracts.SC.Graphs.SubcontractEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.Subcontract;
		protected override string GetLinkedDocumentType() => PO.POOrderType.RegularSubcontract;

		protected override PXSelectBase Document => Base.Document;
		protected override PXSelectBase Details => Base.Transactions;
	}

	public class RegisterEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<PM.RegisterEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ProjectTransaction;
		protected override string GetLinkedDocumentType() => Base.Document.Current.Module;

		protected override PXSelectBase Document => Base.Document;
		protected override PXSelectBase Details => Base.Transactions;
	}

	public class JournalEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<GL.JournalEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.JournalTransaction;
		protected override string GetLinkedDocumentType() => Base.BatchModule.Current.Module;

		protected override PXSelectBase Document => Base.BatchModule;
		protected override PXSelectBase Details => Base.GLTranModuleBatNbr;
	}

	public class CATranEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<CA.CATranEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.CashTransaction;
		protected override string GetLinkedDocumentType() => Base.CAAdjRecords.Current.AdjTranType;

		protected override PXSelectBase Document => Base.CAAdjRecords;
		protected override PXSelectBase Details => Base.CASplitRecords;
	}

	public class ARInvoiceEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<AR.ARInvoiceEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ARInvoice;
		protected override string GetLinkedDocumentType() => Base.Document.Current.DocType;

		protected override PXSelectBase Document => Base.Document;
		protected override PXSelectBase Details => Base.Transactions;
	}

	public class APInvoiceEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<AP.APInvoiceEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.APInvoice;
		protected override string GetLinkedDocumentType() => Base.Document.Current.DocType;

		protected override PXSelectBase Document => Base.Document;
		protected override PXSelectBase Details => Base.Transactions;
	}

	public class POOrderEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<PO.POOrderEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.PurchaseOrder;
		protected override string GetLinkedDocumentType() => Base.Document.Current.OrderType;

		protected override PXSelectBase Document => Base.Document;
		protected override PXSelectBase Details => Base.Transactions;
	}

	public class POReceiptEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<PO.POReceiptEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.PurchaseReceipt;
		protected override string GetLinkedDocumentType() => Base.Document.Current.ReceiptType;

		protected override PXSelectBase Document => Base.Document;
		protected override PXSelectBase Details => Base.transactions;
	}

	public class ExpenseClaimEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<EP.ExpenseClaimEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ExpenseClaim;
		protected override string ProjectIDField => nameof(EP.EPExpenseClaimDetails.ContractID);

		protected override PXSelectBase Document => Base.ExpenseClaim;
		protected override PXSelectBase Details => Base.ExpenseClaimDetails;
	}

	public class ExpenseClaimDetailEntryProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<EP.ExpenseClaimDetailEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ExpenseReceipt;
		protected override string ProjectIDField => nameof(EP.EPExpenseClaimDetails.ContractID);
		protected override PXSelectBase Document => Base.ClaimDetails;
	}

	public class INAdjustmentEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<IN.INAdjustmentEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.INAdjustment;

		protected override PXSelectBase Document => Base.adjustment;
		protected override PXSelectBase Details => Base.transactions;
	}

	public class AppointmentEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<FS.AppointmentEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.FSAppointment;
		protected override string GetLinkedDocumentType() => Base.AppointmentRecords.Current.SrvOrdType;

		protected override PXSelectBase Document => Base.AppointmentRecords;
	}

	public class ProjectCostProjectionByDateEntryProjectEntityExtension
		: ProjectEntityUpdateFromDocumentExtension<PM.ProjectCostProjectionByDateEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.CostProjectionByDate;
		protected override PXSelectBase Document => Base.Document;
	}

	public class INIssueEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<IN.INIssueEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.INIssue;

		protected override PXSelectBase Document => Base.issue;
		protected override PXSelectBase Details => Base.transactions;
	}

	public class AMProdMaintProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<AM.ProdMaint>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ProductionOrder;
		protected override string GetLinkedDocumentType() => Base.ProdMaintRecords.Current.OrderType;
		protected override PXSelectBase Document => Base.ProdMaintRecords;
	}

	public class ProjectTaskEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<PM.ProjectTaskEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ProjectTask;
		protected override PXSelectBase Document => Base.Task;
	}

	public class INReceiptEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<IN.INReceiptEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.INReceipt;

		protected override PXSelectBase Document => Base.receipt;
		protected override PXSelectBase Details => Base.transactions;
	}

	public class INTransferEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<IN.INTransferEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.INTransfer;

		protected override PXSelectBase Document => Base.transfer;
		protected override PXSelectBase Details => Base.transactions;
	}

	public class ServiceContractEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<FS.ServiceContractEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ServiceContract;
		protected override PXSelectBase Document => Base.ServiceContractRecords;
	}

	public class ServiceOrderEntryProjectEntityExtension : ProjectEntityUpdateFromDocumentExtension<FS.ServiceOrderEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.ServiceOrder;
		protected override string GetLinkedDocumentType() => Base.ServiceOrderRecords.Current.SrvOrdType;
		protected override PXSelectBase Document => Base.ServiceOrderRecords;
	}

	public class ProjectWipAdjustmentEntryProjectEntityExtension : ProjectEntityUpdateFromDetailsExtension<PM.ProjectWipAdjustmentEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override string LinkType => PMLinkTypeID.WipAdjustment;

		protected override PXSelectBase Document => Base.Document;
		protected override PXSelectBase Details => Base.Items;
	}
}
