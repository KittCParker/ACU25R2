#nullable enable

using System;
using System.Collections.Generic;

using Autofac;

namespace PX.Objects.PM.ProjectFiles.ProjectEntities
{
	public sealed class PMLinkTypeProvider : IPMLinkTypeProvider
	{
		private static readonly IEnumerable<PMLinkType> LinkTypes = new[]
		{
			new PMLinkType
			{
				ID = PMLinkTypeID.Project,
				SectionName = Messages.ProjectLinkType,
				MainEntityType = typeof(PM.PMProject),
				MainGraphType = typeof(PM.ProjectEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.Project, Messages.ProjectEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.Subcontract,
				SectionName = Messages.SubcontractLinkType,
				MainEntityType = typeof(CN.Subcontracts.SC.DAC.Subcontract),
				MainGraphType = typeof(CN.Subcontracts.SC.Graphs.SubcontractEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PO.POOrderType.RegularSubcontract, CN.Subcontracts.PM.Descriptor.Messages.Subcontract }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ProForma,
				SectionName = Messages.ProFormaLinkType,
				MainEntityType = typeof(PM.PMProforma),
				MainGraphType = typeof(PM.ProformaEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ProForma, Messages.ProFormaEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ProjectTransaction,
				SectionName = Messages.ProjectTransactionLinkType,
				MainEntityType = typeof(PM.PMRegister),
				MainGraphType = typeof(PM.RegisterEntry),
				LinkedDocumentTypeMap = new()
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ChangeRequest,
				SectionName = Messages.ChangeRequestLinkType,
				MainEntityType = typeof(PM.PMChangeRequest),
				MainGraphType = typeof(PM.ChangeRequest.ChangeRequestEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ChangeRequest, Messages.ChangeRequestEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ChangeOrder,
				SectionName = Messages.ChangeOrderLinkType,
				MainEntityType = typeof(PM.PMChangeOrder),
				MainGraphType = typeof(PM.ChangeOrderEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ChangeOrder, Messages.ChangeOrderEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.JournalTransaction,
				SectionName = Messages.JournalTransactionLinkType,
				MainEntityType = typeof(GL.Batch),
				MainGraphType = typeof(GL.JournalEntry),
				LinkedDocumentTypeMap = new()
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.CashTransaction,
				SectionName = Messages.CashTransactionLinkType,
				MainEntityType = typeof(CA.CAAdj),
				MainGraphType = typeof(CA.CATranEntry),
				LinkedDocumentTypeMap = new()
				{
					{ CA.CATranType.CATransferOut, CA.Messages.CATransferOut},
					{ CA.CATranType.CATransferIn, CA.Messages.CATransferIn },
					{ CA.CATranType.CATransferExp, CA.Messages.CATransferExp},
					{ CA.CATranType.CAAdjustment, CA.Messages.CAAdjustment },
					{ CA.CATranType.CADeposit, CA.Messages.CADeposit},
					{ CA.CATranType.CAVoidDeposit, CA.Messages.CAVoidDeposit},
					{ CA.CATranType.CACashDropTransaction, CA.Messages.CADeposit},
					{ CA.CATranType.CACashDropVoidTransaction, CA.Messages.CAVoidDeposit},
					{ CA.CATranType.CATransfer, CA.Messages.CATransfer }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ARInvoice,
				SectionName = Messages.ARInvoiceLinkType,
				MainEntityType = typeof(AR.ARInvoice),
				MainGraphType = typeof(AR.ARInvoiceEntry),
				LinkedDocumentTypeMap = new()
				{
					{ AR.ARDocType.Invoice, AR.Messages.Invoice },
					{ AR.ARDocType.DebitMemo, AR.Messages.DebitMemo },
					{ AR.ARDocType.CreditMemo, AR.Messages.CreditMemo },
					{ AR.ARDocType.FinCharge, AR.Messages.FinCharge },
					{ AR.ARDocType.SmallCreditWO, AR.Messages.SmallCreditWO },
					{ AR.ARDocType.PrepaymentInvoice, AR.Messages.PrepaymentInvoice }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.SalesOrder,
				SectionName = Messages.SalesOrderLinkType,
				MainEntityType = typeof(SO.SOOrder),
				MainGraphType = typeof(SO.SOOrderEntry),
				LinkedDocumentTypeMap = new()
				{
					{ SO.SOBehavior.SO, SO.Messages.SOName },
					{ SO.SOBehavior.TR, SO.Messages.TRName },
					{ SO.SOBehavior.IN, SO.Messages.INName },
					{ SO.SOBehavior.QT, SO.Messages.QTName },
					{ SO.SOBehavior.CM, SO.Messages.CMName },
					{ SO.SOBehavior.RM, SO.Messages.RMName },
					{ SO.SOBehavior.BL, SO.Messages.BLName },
					{ SO.SOBehavior.MO, SO.Messages.MOName }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.APInvoice,
				SectionName = Messages.APInvoiceLinkType,
				MainEntityType = typeof(AP.APInvoice),
				MainGraphType = typeof(AP.APInvoiceEntry),
				LinkedDocumentTypeMap = new()
				{
					{ AP.APDocType.Invoice, AP.Messages.Invoice },
					{ AP.APDocType.CreditAdj, AP.Messages.CreditAdj },
					{ AP.APDocType.DebitAdj, AP.Messages.DebitAdj },
					{ AP.APDocType.Check, AP.Messages.Check },
					{ AP.APDocType.VoidCheck, AP.Messages.VoidCheck },
					{ AP.APDocType.Prepayment, AP.Messages.Prepayment },
					{ AP.APDocType.Refund, AP.Messages.Refund },
					{ AP.APDocType.VoidRefund, AP.Messages.VoidRefund },
					{ AP.APDocType.QuickCheck, AP.Messages.QuickCheck },
					{ AP.APDocType.VoidQuickCheck, AP.Messages.VoidQuickCheck },
					{ AP.APDocType.PrepaymentRequest, AP.Messages.PrepaymentRequest },
					{ AP.APDocType.CashReturn, AP.Messages.CashReturn }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.PurchaseOrder,
				SectionName = Messages.PurchaseOrderLinkType,
				MainEntityType = typeof(PO.POOrder),
				MainGraphType = typeof(PO.POOrderEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PO.POOrderType.RegularOrder, PO.Messages.RegularOrder },
					{ PO.POOrderType.DropShip, PO.Messages.DropShip },
					{ PO.POOrderType.ProjectDropShip, PO.Messages.ProjectDropShip },
					{ PO.POOrderType.Blanket, PO.Messages.Blanket },
					{ PO.POOrderType.StandardBlanket, PO.Messages.StandardBlanket }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.PurchaseReceipt,
				SectionName = Messages.PurchaseReceiptLinkType,
				MainEntityType = typeof(PO.POReceipt),
				MainGraphType = typeof(PO.POReceiptEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PO.POReceiptType.POReceipt, PO.Messages.PurchaseReceipt },
					{ PO.POReceiptType.POReturn, PO.Messages.PurchaseReturn },
					{ PO.POReceiptType.TransferReceipt, PO.Messages.TransferReceipt }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ComplianceDocument,
				SectionName = Messages.ComplianceDocumentLinkType,
				MainEntityType = typeof(CN.Compliance.CL.DAC.ComplianceDocument),
				MainGraphType = typeof(CN.Compliance.CL.Graphs.ComplianceDocumentEntry),
				LinkedDocumentTypeMap = new()
				{
					{ "1", CN.Compliance.CL.DAC.ComplianceDocumentType.Certificate },
					{ "2", CN.Compliance.CL.DAC.ComplianceDocumentType.Status },
					{ "3", CN.Compliance.CL.DAC.ComplianceDocumentType.Other },
					{ "4", CN.Compliance.CL.DAC.ComplianceDocumentType.Notice },
					{ "5", CN.Compliance.CL.DAC.ComplianceDocumentType.LienWaiver },
					{ "6", CN.Compliance.CL.DAC.ComplianceDocumentType.Insurance }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.Submittal,
				SectionName = Messages.SubmittalLinkType,
				MainEntityType = typeof(PJ.Submittals.PJ.DAC.PJSubmittal),
				MainGraphType = typeof(PJ.Submittals.PJ.Graphs.SubmittalEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.Submittal, Messages.SubmittalEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.DrawingLog,
				SectionName = Messages.DrawingLogLinkType,
				MainEntityType = typeof(PJ.DrawingLogs.PJ.DAC.DrawingLog),
				MainGraphType = typeof(PJ.DrawingLogs.PJ.Graphs.DrawingLogEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.DrawingLog, Messages.DrawingLogEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.PhotoLog,
				SectionName = Messages.PhotoLogLinkType,
				MainEntityType = typeof(PJ.PhotoLogs.PJ.DAC.PhotoLog),
				MainGraphType = typeof(PJ.PhotoLogs.PJ.Graphs.PhotoLogEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.PhotoLog, Messages.PhotoLogEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.RequestForInformation,
				SectionName = Messages.RequestForInformationLinkType,
				MainEntityType = typeof(PJ.RequestsForInformation.PJ.DAC.RequestForInformation),
				MainGraphType = typeof(PJ.RequestsForInformation.PJ.Graphs.RequestForInformationMaint),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.RequestForInformation, Messages.RequestForInformationEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ProjectIssue,
				SectionName = Messages.ProjectIssueLinkType,
				MainEntityType = typeof(PJ.ProjectsIssue.PJ.DAC.ProjectIssue),
				MainGraphType = typeof(PJ.ProjectsIssue.PJ.Graphs.ProjectIssueMaint),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ProjectIssue, Messages.ProjectIssueEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.DailyFieldReport,
				SectionName = Messages.DailyFieldReportLinkType,
				MainEntityType = typeof(PJ.DailyFieldReports.PJ.DAC.DailyFieldReport),
				MainGraphType = typeof(PJ.DailyFieldReports.PJ.Graphs.DailyFieldReportEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.DailyFieldReport, Messages.DailyFieldReportEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.Opportunity,
				SectionName = Messages.OpportunityLinkType,
				MainEntityType = typeof(CR.CROpportunity),
				MainGraphType = typeof(CR.OpportunityMaint),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.Opportunity, Messages.OpportunityEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ProjectQuote,
				SectionName = Messages.ProjectQuoteLinkType,
				MainEntityType = typeof(PM.PMQuote),
				MainGraphType = typeof(PM.PMQuoteMaint),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ProjectQuote, Messages.ProjectQuoteEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.EmployeeTimeCard,
				SectionName = Messages.EmployeeTimeCardLinkType,
				MainEntityType = typeof(CR.PMTimeActivity),
				MainGraphType = typeof(EP.TimeCardMaint),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.EmployeeTimeCard, Messages.EmployeeTimeCardEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.EquipmentTimeCard,
				SectionName = Messages.EquipmentTimeCardLinkType,
				MainEntityType = typeof(EP.EPEquipmentDetail),
				MainGraphType = typeof(EP.EquipmentTimeCardMaint),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.EquipmentTimeCard, Messages.EquipmentTimeCardEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ExpenseClaim,
				SectionName = Messages.ExpenseClaimLinkType,
				MainEntityType = typeof(EP.EPExpenseClaim),
				MainGraphType = typeof(EP.ExpenseClaimEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ExpenseClaim, Messages.ExpenseClaimEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ExpenseReceipt,
				SectionName = Messages.ExpenseReceiptLinkType,
				MainEntityType = typeof(EP.EPExpenseClaimDetails),
				MainGraphType = typeof(EP.ExpenseClaimDetailEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ExpenseReceipt, Messages.ExpenseReceiptEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.INAdjustment,
				SectionName = Messages.INAdjustmentLinkType,
				MainEntityType = typeof(IN.INRegister),
				MainGraphType = typeof(IN.INAdjustmentEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.INAdjustment, Messages.INAdjustmentEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.FSAppointment,
				SectionName = Messages.FSAppointmentLinkType,
				MainEntityType = typeof(FS.FSAppointment),
				MainGraphType = typeof(FS.AppointmentEntry),
				LinkedDocumentTypeMap = new()
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.CostProjectionByDate,
				SectionName = Messages.CostProjectionByDateLinkType,
				MainEntityType = typeof(PM.PMCostProjectionByDate),
				MainGraphType = typeof(PM.ProjectCostProjectionByDateEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.CostProjectionByDate, Messages.CostProjectionByDateEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.INIssue,
				SectionName = Messages.INIssueLinkType,
				MainEntityType = typeof(IN.INRegister),
				MainGraphType = typeof(IN.INIssueEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.INIssue, Messages.INIssueEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ProductionOrder,
				SectionName = Messages.ProductionOrderLinkType,
				MainEntityType = typeof(AM.AMProdItem),
				MainGraphType = typeof(AM.ProdMaint),
				LinkedDocumentTypeMap = new()
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ProjectTask,
				SectionName = Messages.ProjectTaskLinkType,
				MainEntityType = typeof(PM.PMTask),
				MainGraphType = typeof(PM.ProjectTaskEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ProjectTask, Messages.ProjectTaskEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.INReceipt,
				SectionName = Messages.INReceiptLinkType,
				MainEntityType = typeof(IN.INRegister),
				MainGraphType = typeof(IN.INReceiptEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.INReceipt, Messages.INReceiptEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.INTransfer,
				SectionName = Messages.INTransferLinkType,
				MainEntityType = typeof(IN.INRegister),
				MainGraphType = typeof(IN.INTransferEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.INTransfer, Messages.INTransferEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ServiceContract,
				SectionName = Messages.ServiceContractLinkType,
				MainEntityType = typeof(FS.FSServiceContract),
				MainGraphType = typeof(FS.ServiceContractEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.ServiceContract, Messages.ServiceContractEntityType }
				}
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.ServiceOrder,
				SectionName = Messages.ServiceOrderLinkType,
				MainEntityType = typeof(FS.FSServiceOrder),
				MainGraphType = typeof(FS.ServiceOrderEntry),
				LinkedDocumentTypeMap = new()
			},
			new PMLinkType
			{
				ID = PMLinkTypeID.WipAdjustment,
				SectionName = Messages.WipAdjustmentLinkType,
				MainEntityType = typeof(PM.PMWipAdjustment),
				MainGraphType = typeof(PM.ProjectWipAdjustmentEntry),
				LinkedDocumentTypeMap = new()
				{
					{ PMLinkTypeID.WipAdjustment, Messages.WipAdjustmentEntityType }
				}
			}
		};

		public List<PMLinkType> GetLinkTypes(List<PMLinkType> currentList,
			Func<List<PMLinkType>, List<PMLinkType>> invokeNextProvider)
		{
			currentList.AddRange(LinkTypes);
			currentList = invokeNextProvider(currentList);
			// Here some types from list could be removed.
			return currentList;
		}
	}

	public interface IPMLinkTypeProvider
	{
		List<PMLinkType> GetLinkTypes(List<PMLinkType> currentList,
			Func<List<PMLinkType>, List<PMLinkType>> invokeNextProvider);
	}

	internal class ProviderRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			base.Load(builder);
			PMLinkTypeHelper.AddProvider(new PMLinkTypeProvider());
		}
	}
}
