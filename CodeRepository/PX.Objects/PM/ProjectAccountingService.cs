using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.IN.Matrix.Graphs;
using PX.Objects.PO;
using PX.Objects.SO;
using System.Collections.Generic;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.PM
{
	public static class ProjectAccountingService
	{
		public static void NavigateToProjectScreen(int? projectID)
		{
			NavigateToProjectScreen(projectID, string.Empty);
		}

		public static void NavigateToProjectScreen(int? projectID, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (!projectID.HasValue)
				return;

			ProjectEntry graph = PXGraph.CreateInstance<ProjectEntry>();
			graph.Clear(PXClearOption.ClearAll);
			graph.SelectTimeStamp();
			graph.Project.Current = PMProject.PK.Find(graph, projectID);

			NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? Messages.Project : message, mode);
		}

		public static void NavigateToProjectOverviewScreen(int? projectID)
		{
			NavigateToProjectOverviewScreen(projectID, string.Empty);
		}

		public static void NavigateToProjectOverviewScreen(int? projectID, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (!projectID.HasValue)
				return;

			ProjectOverview graph = PXGraph.CreateInstance<ProjectOverview>();
			graph.Clear(PXClearOption.ClearAll);
			graph.SelectTimeStamp();
			graph.Project.Current = PMProject.PK.Find(graph, projectID);

			NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? Messages.Project : message, mode);
		}

		public static void NavigateToArInvoiceScreen(string doctype, string refNbr)
		{
			NavigateToArInvoiceScreen(doctype, refNbr, string.Empty);
		}

		public static void NavigateToArInvoiceScreen(string doctype, string refNbr, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (string.IsNullOrWhiteSpace(refNbr))
				return;

			ARInvoiceEntry graph = PXGraph.CreateInstance<ARInvoiceEntry>();
			var invoice = ARInvoice.PK.Find(graph, doctype, refNbr);

			if (invoice?.OrigModule == BatchModule.SO)
			{
				graph = PXGraph.CreateInstance<SOInvoiceEntry>();
			}

			graph.Clear(PXClearOption.ClearAll);
			graph.SelectTimeStamp();
			graph.Document.Current = invoice;

			NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? AR.Messages.ARInvoice : message, mode);
		}

		public static void NavigateToProformaScreen(string refNbr)
		{
			NavigateToProformaScreen(refNbr, string.Empty);
		}

		public static void NavigateToProformaScreen(string refNbr, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (string.IsNullOrWhiteSpace(refNbr))
				return;

			ProformaEntry graph = PXGraph.CreateInstance<ProformaEntry>();
			graph.Clear(PXClearOption.ClearAll);
			graph.SelectTimeStamp();
			graph.Document.Current = PXSelect<PMProforma, Where<PMProforma.refNbr, Equal<Required<PMProforma.refNbr>>, And<PMProforma.corrected, NotEqual<True>>>>.Select(graph, refNbr);

			NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? Messages.Proforma : message, mode);
		}

		public static void NavigateToChangeOrderScreen(string refNbr)
		{
			NavigateToChangeOrderScreen(refNbr, string.Empty);
		}

		public static void NavigateToChangeOrderScreen(string refNbr, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (string.IsNullOrWhiteSpace(refNbr))
				return;

			ChangeOrderEntry graph = PXGraph.CreateInstance<ChangeOrderEntry>();
			graph.Clear(PXClearOption.ClearAll);
			graph.SelectTimeStamp();
			graph.Document.Current = PMChangeOrder.PK.Find(graph, refNbr);

			NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? Messages.ChangeOrder : message, mode);
		}

		public static void NavigateToInventoryItemScreen(InventoryItem item)
		{
			NavigateToInventoryItemScreen(item, string.Empty);
		}

		public static void NavigateToInventoryItemScreen(InventoryItem item, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (item == null)
				return;

			if (item.ItemStatus == InventoryItemStatus.Unknown)
				return;

			InventoryItemMaintBase graph = CreateInventoryItemGraph(item);
			graph.Item.Current = graph.Item.Search<InventoryItem.inventoryID>(item.InventoryID);

			NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? IN.Messages.InventoryItem : message, mode);
		}

		public static void NavigateToCustomerScreen(CR.BAccount account)
		{
			NavigateToCustomerScreen(account, string.Empty);
		}

		public static void NavigateToCustomerScreen(CR.BAccount account, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (account == null)
				return;

			if (account.Type == CR.BAccountType.CustomerType || account.Type == CR.BAccountType.CombinedType)
			{
				CustomerMaint graph = PXGraph.CreateInstance<CustomerMaint>();
				graph.BAccount.Current = graph.BAccount.Search<CR.BAccount.bAccountID>(account.BAccountID);

				if (graph.BAccount.Current != null)
				{
					NavigateToScreen(graph, message, mode);
				}
				else
				{
					Customer customer = PXSelect<Customer, Where<Customer.bAccountID, Equal<Required<Customer.bAccountID>>>>.Select(graph, account.BAccountID);
					throw new PXException(PXMessages.LocalizeFormat(ErrorMessages.ElementDoesntExistOrNoRights, customer.AcctCD));
				}
			}
			else if (account.Type == CR.BAccountType.VendorType)
			{
				VendorMaint graph = PXGraph.CreateInstance<VendorMaint>();
				graph.BAccount.Current = graph.BAccount.Search<VendorR.bAccountID>(account.BAccountID);

				if (graph.BAccount.Current != null)
				{
					NavigateToScreen(graph, message, mode);
				}
				else
				{
					VendorR vendor = PXSelect<VendorR, Where<VendorR.bAccountID, Equal<Required<VendorR.bAccountID>>>>.Select(graph, account.BAccountID);
					throw new PXException(PXMessages.LocalizeFormat(ErrorMessages.ElementDoesntExistOrNoRights, vendor.AcctCD));
				}
			}
			else if (account.Type == CR.BAccountType.EmployeeType || account.Type == CR.BAccountType.EmpCombinedType)
			{
				EmployeeMaint graph = PXGraph.CreateInstance<EmployeeMaint>();
				graph.Employee.Current = PXSelect<EPEmployee, Where<EPEmployee.bAccountID, Equal<Required<EPEmployee.bAccountID>>>>.Select(graph, account.BAccountID);

				if (graph.Employee.Current != null)
				{
					NavigateToScreen(graph, message, mode);
				}
				else
				{
					throw new PXException(PXMessages.LocalizeFormat(ErrorMessages.ElementDoesntExistOrNoRights, account.AcctCD));
				}
			}
		}

		public static void NavigateToPurchaseOrderScreen(POOrder commitment, string message, PXBaseRedirectException.WindowMode mode = PXBaseRedirectException.WindowMode.New)
		{
			if (commitment == null) return;

			if (commitment.OrderType == POOrderType.RegularSubcontract)
			{
				var graph = PXGraph.CreateInstance<CN.Subcontracts.SC.Graphs.SubcontractEntry>();
				graph.Document.Current = graph.Document.Search<POOrder.orderNbr>(commitment.OrderNbr, commitment.OrderType);

				NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? Messages.Subcontract : message, mode);
			}
			else
			{
				var graph = PXGraph.CreateInstance<POOrderEntry>();
				graph.Document.Current = graph.Document.Search<POOrder.orderNbr>(commitment.OrderNbr, commitment.OrderType);

				NavigateToScreen(graph, string.IsNullOrWhiteSpace(message) ? Messages.PurchaseOrder : message, mode);
			}
		}

		public static void OpenInTheSameWindow(PXGraph graph)
		{
			NavigateToScreen(graph, string.Empty, PXBaseRedirectException.WindowMode.Same);
		}

		public static void NavigateToScreen(PXGraph graph)
		{
			NavigateToScreen(graph, string.Empty);
		}

		public static void NavigateToScreen(PXGraph graph, string message, PXBaseRedirectException.WindowMode windowMode = PXBaseRedirectException.WindowMode.New)
		{
			throw new PXRedirectRequiredException(graph, message)
			{
				Mode = windowMode,
			};
		}

		public static void NavigateToReport(string reportId, Dictionary<string, string> parameters)
		{
			NavigateToReport(reportId, parameters, string.Empty);
		}

		public static void NavigateToReport(string reportId, Dictionary<string, string> parameters, string message, PXBaseRedirectException.WindowMode windowMode = PXBaseRedirectException.WindowMode.New)
		{
			throw new PXReportRequiredException(parameters, reportId, windowMode, message);
		}

		public static void NavigateToGenericIquiry(string inquiryID, params DataViewFilter[] filters)
		{
			NavigateToGenericIquiry(inquiryID, string.Empty, PXBaseRedirectException.WindowMode.New, filters);
		}

		public static void NavigateToGenericIquiry(string inquiryID, Dictionary<string, string> urlParameters, params DataViewFilter[] filters)
		{
			NavigateToGenericIquiry(inquiryID, string.Empty, PXBaseRedirectException.WindowMode.New, urlParameters, filters);
		}

		public static void NavigateToGenericIquiry(string inquiryID, string message, params DataViewFilter[] filters)
		{
			NavigateToGenericIquiry(inquiryID, message, PXBaseRedirectException.WindowMode.New, filters);
		}

		public static void NavigateToGenericIquiry(string inquiryID, string message, PXBaseRedirectException.WindowMode windowMode, params DataViewFilter[] filters)
		{
			OpenGenericInquiry(inquiryID, message, windowMode, filters);
		}

		public static void NavigateToGenericIquiry(string inquiryID, string message, PXBaseRedirectException.WindowMode windowMode, Dictionary<string, string> urlParameters, params DataViewFilter[] filters)
		{
			OpenGenericInquiry(inquiryID, message, windowMode, urlParameters, filters);
		}

		public static void NavigateToView(PXGraph graph, string viewName, string message, params DataViewFilter[] filters)
		{
			NavigateToView(graph, viewName, message, PXBaseRedirectException.WindowMode.New, filters);
		}

		public static void NavigateToView(PXGraph graph, string viewName, string message, PXBaseRedirectException.WindowMode windowMode, params DataViewFilter[] filters)
		{
			OpenDataView(graph, viewName, message, windowMode, filters);
		}

		private static InventoryItemMaintBase CreateInventoryItemGraph(InventoryItem item)
		{
			if (item.IsTemplate == true)
			{
				return PXGraph.CreateInstance<TemplateInventoryItemMaint>();
			}

			return item.StkItem == true
				? PXGraph.CreateInstance<InventoryItemMaint>()
				: PXGraph.CreateInstance<NonStockItemMaint>();
		}
	}
}
