using PX.Common;
using PX.Data;
using PX.Objects.CC.GraphExtensions;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.SM;
using PX.TM;
using System;
using System.Collections;
using System.Collections.Generic;

namespace PX.Objects.AR
{
	[TableAndChartDashboardType]
	public class PrintARDocuments : PXGraph<PrintARDocuments>
	{
		public static class PrintARDocumentsAction
		{
			public const string None = "N";
			public const string MarkNotEmail = "M";
			public const string PrintInvoice = "P";
			public const string EmailInvoice = "E";
			public const string EmailPaymentReceipt = "R";

			public class ListAttribute : PXStringListAttribute
			{
				public ListAttribute() : base(ValueLabelPairs())
				{

				}

				public static Tuple<string, string>[] ValueLabelPairs()
				{
					var arr = new Tuple<string, string>[]
					{
						new Tuple<string, string>(None, Messages.NonePlaceholder),
						new Tuple<string, string>(MarkNotEmail, Messages.ProcessMarkDontEmail),
						new Tuple<string, string>(PrintInvoice, Messages.ProcessPrintInvoices),
						new Tuple<string, string>(EmailInvoice, Messages.ProcessEmailInvoices),
						new Tuple<string, string>(EmailPaymentReceipt, Messages.ProcessEmailPaymentReceipts),
					};
					return arr;
				}
			}
		}

		[PXHidden]
		public class ARRegisterPrintDoc : ARRegister
		{
			public abstract class invoiceNbr : PX.Data.BQL.BqlString.Field<invoiceNbr>{}
			[PXString(IsUnicode = true)]
			[PXUIField(DisplayName = "Customer Order Nbr.")]
			public virtual string InvoiceNbr { get; set; }

			public abstract class paymentMethodID : PX.Data.BQL.BqlString.Field<paymentMethodID> { }
			[PXString(IsUnicode = true)]
			[PXUIField(DisplayName = "Payment Method")]
			public virtual string PaymentMethodID { get; set; }

		}

		#region Type Override events

		#region BranchID

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Branch", Visible = false)]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.branch>.Or<FeatureInstalled<FeaturesSet.multiCompany>>))]
		protected virtual void _(Events.CacheAttached<ARRegister.branchID> e) { }
		#endregion

		#region DocType

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXStringListAttribute))]
		[ARDocType.PrintARDocTypeList]
		protected virtual void _(Events.CacheAttached<ARInvoice.docType> e) { }
		#endregion

		#endregion

		public PXFilter<PrintInvoicesFilter> Filter;
		public PXCancel<PrintInvoicesFilter> Cancel;

		[PXFilterable]
		public PXFilteredProcessingJoin<ARRegisterPrintDoc, PrintInvoicesFilter,
			InnerJoinSingleTable<Customer, On<Customer.bAccountID, Equal<ARRegisterPrintDoc.customerID>>,
						LeftJoinSingleTable<ARInvoice, On<ARInvoice.refNbr, Equal<ARRegisterPrintDoc.refNbr>, And<ARInvoice.docType, Equal<ARRegisterPrintDoc.docType>>>,
						LeftJoinSingleTable<ARPayment, On<ARPayment.refNbr, Equal<ARRegisterPrintDoc.refNbr>, And<ARPayment.docType, Equal<ARRegisterPrintDoc.docType>>>>>>
			> ARDocumentList;
		public PXSetup<ARSetup> arsetup;

		public PrintARDocuments()
		{
			ARSetup setup = arsetup.Current;
			var filter = Filter.Current;
			PXUIFieldAttribute.SetEnabled(ARDocumentList.Cache, null, false);
			PXUIFieldAttribute.SetEnabled<ARRegister.selected>(ARDocumentList.Cache, null, true);
			ARDocumentList.Cache.AllowInsert = false;
			ARDocumentList.Cache.AllowDelete = false;

			ARDocumentList.SetSelected<ARRegister.selected>();
			ARDocumentList.SetProcessCaption(IN.Messages.Process);
			ARDocumentList.SetProcessAllCaption(IN.Messages.ProcessAll);
			ARDocumentList.SuppressUpdate = true;

			ARDocumentList.SetProcessDelegate(list => ProcessDocuments(list, filter));
		}

		public IEnumerable aRDocumentList()
		{
			Type select = GetBQLStatement();

			PXView view = new PXView(this, false, BqlCommand.CreateInstance(select));
			var startRow = PXView.StartRow;
			int totalRows = 0;
			var list = view.Select(null, null, PXView.Searches, PXView.SortColumns, PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows);
			PXView.StartRow = 0;

			foreach (PXResult<ARRegisterPrintDoc, Customer, ARInvoice, ARPayment> item in list)
			{
				yield return SetAdditionalFields(item);
			}
		}

		public static void ProcessDocuments(List<ARRegisterPrintDoc> list, PrintInvoicesFilter filter)
		{
			ARInvoiceEntry invoiceEntry = null;
			ARPaymentEntry paymentEntry = null;
			ARCashSaleEntry cashSaleEntry = null;
			var action = filter.Action;

			if (action == PrintARDocumentsAction.PrintInvoice)
			{
				PrintInvoicesInBatchMode(list, filter);
				return;
			}

			if (action == PrintARDocumentsAction.EmailInvoice && filter.AggregateEmails == true)
			{
				EmailInvoicesInBatchMode(list, filter);
				return;
			}

			for (int i = 0; i < list.Count; i++)
			{
				var arRegister = list[i];
				try
				{
					ClearGraphsIfNeeded(invoiceEntry, cashSaleEntry, paymentEntry, i);

					if (action == PrintARDocumentsAction.EmailInvoice)
					{
						if (arRegister.DocType.IsIn(ARDocType.CashSale, ARDocType.CashReturn))
						{
							cashSaleEntry = GetOrCreateCashSaleGraph(cashSaleEntry);
							cashSaleEntry.Document.Current = cashSaleEntry.Document.Search<Standalone.ARCashSale.refNbr>(arRegister.RefNbr, arRegister.DocType);
							cashSaleEntry.emailInvoice.Press();
						}
						else
						{
							invoiceEntry = GetOrCreateInvoiceGraph(invoiceEntry);
							invoiceEntry.Document.Current = invoiceEntry.Document.Search<ARInvoice.refNbr>(arRegister.RefNbr, arRegister.DocType);
							invoiceEntry.emailInvoice.Press();
						}
					}
					else if (action == PrintARDocumentsAction.EmailPaymentReceipt)
					{
						if (arRegister.DocType.IsIn(ARDocType.CashSale, ARDocType.CashReturn))
						{
							cashSaleEntry = GetOrCreateCashSaleGraph(cashSaleEntry);
							cashSaleEntry.Document.Current = cashSaleEntry.Document.Search<Standalone.ARCashSale.refNbr>(arRegister.RefNbr, arRegister.DocType);
							cashSaleEntry.emailInvoice.Press();
						}
						else
						{
							paymentEntry = GetOrCreatePaymentGraph(paymentEntry);
							paymentEntry.Document.Current = paymentEntry.Document.Search<ARPayment.refNbr>(arRegister.RefNbr, arRegister.DocType);
							var paymentEntryExt = paymentEntry.GetExtension<ARPaymentEntryPaymentReceipt>();
							paymentEntryExt.emailDocPaymentReceipt.Press();
						}
					}
					else if (action == PrintARDocumentsAction.MarkNotEmail)
					{
						invoiceEntry = GetOrCreateInvoiceGraph(invoiceEntry);
						invoiceEntry.Document.Current = invoiceEntry.Document.Search<ARInvoice.refNbr>(arRegister.RefNbr, arRegister.DocType);
						invoiceEntry.Actions[ARInvoiceEntry_Workflow.MarkAsDontEmail].Press();
					}
					PXProcessing<ARRegisterPrintDoc>.SetInfo(i, ActionsMessages.RecordProcessed);
				}
				catch (Exception ex)
				{
					PXProcessing<ARRegisterPrintDoc>.SetError(i, ex);
				}
			}
		}

		private static void PrintInvoicesInBatchMode(List<ARRegisterPrintDoc> list, PrintInvoicesFilter filter)
		{
			var invoiceGraph = GetOrCreateInvoiceGraph(null);
			var invoices = new List<object>();
			foreach (var item in list)
			{
				ARInvoice invoice = PXSelect<ARInvoice, Where<ARInvoice.docType, Equal<Required<ARInvoice.docType>>, And<ARInvoice.refNbr, Equal<Required<ARInvoice.refNbr>>>>>
					.Select(invoiceGraph, item.DocType, item.RefNbr);
				invoices.Add(invoice);
			}

			if (invoices.Count() > 0)
			{
				PXAdapter adapter = new PXAdapter(new PXView.Dummy(invoiceGraph, invoiceGraph.Document.View.BqlSelect, invoices))
				{
					MassProcess = true,
					Arguments =
					{
						[nameof(PX.SM.IPrintable.PrintWithDeviceHub)] = filter.PrintWithDeviceHub,
						[nameof(PX.SM.IPrintable.DefinePrinterManually)] = filter.DefinePrinterManually,
						[nameof(PX.SM.IPrintable.PrinterID)] = filter.PrinterID,
						[nameof(PX.SM.IPrintable.NumberOfCopies)] = filter.NumberOfCopies
					}
				};

				foreach (var item in invoiceGraph.printInvoice.Press(adapter))
				{
				}
			}
		}

		private static void EmailInvoicesInBatchMode(List<ARRegisterPrintDoc> list, PrintInvoicesFilter filter)
		{
			var invoiceGraph = GetOrCreateInvoiceGraph(null);
			var invoices = new List<object>();
			foreach (var item in list)
			{
				var invoice = ARInvoice.PK.Find(invoiceGraph, item.DocType, item.RefNbr);
				invoices.Add(invoice);
			}

			if (invoices.Count() > 0)
			{
				PXAdapter adapter = new PXAdapter(new PXView.Dummy(invoiceGraph, invoiceGraph.Document.View.BqlSelect, invoices))
				{
					MassProcess = true,
					Arguments =
					{
						[nameof(IMassEmailingAction.AggregateEmails)] = filter.AggregateEmails,
						[nameof(IMassEmailingAction.AggregateAttachments)] = filter.AggregateAttachments,
						[nameof(IMassEmailingAction.AggregatedAttachmentFileName)] = CR.MessagesNoPrefix.SingleEmailAttachmentName_ARInvoice,
					}
				};

				foreach (var item in invoiceGraph.emailInvoice.Press(adapter))
				{
				}
			}
		}

		private PXResult<ARRegisterPrintDoc, Customer, ARInvoice, ARPayment> SetAdditionalFields(PXResult<ARRegisterPrintDoc, Customer, ARInvoice, ARPayment> rec)
		{
			ARInvoice invoice = rec;
			ARPayment payment = rec;
			ARRegisterPrintDoc result = rec;

			if (payment?.RefNbr != null)
			{
				result.PaymentMethodID = payment.PaymentMethodID;
			}
			else if (invoice?.RefNbr != null)
			{
				result.InvoiceNbr = invoice.InvoiceNbr;
				result.PaymentMethodID = invoice.PaymentMethodID;
			}
			this.ARDocumentList.Cache.Hold(result);
			return rec;
		}

		private static ARCashSaleEntry GetOrCreateCashSaleGraph(ARCashSaleEntry graph)
		{
			return graph == null ? PXGraph.CreateInstance<ARCashSaleEntry>() : graph;
		}

		private static ARPaymentEntry GetOrCreatePaymentGraph(ARPaymentEntry graph)
		{
			return graph == null ? PXGraph.CreateInstance<ARPaymentEntry>() : graph;
		}

		private static ARInvoiceEntry GetOrCreateInvoiceGraph(ARInvoiceEntry graph)
		{
			return graph == null ? PXGraph.CreateInstance<ARInvoiceEntry>() : graph;
		}

		private static void ClearGraphsIfNeeded(ARInvoiceEntry invoiceGraph, ARCashSaleEntry cashSaleGraph, ARPaymentEntry paymentGraph, int cnt)
		{
			if (cnt % 100 == 0)
			{
				if (invoiceGraph != null)
				{
					invoiceGraph.Clear();
				}
				if (cashSaleGraph != null)
				{
					cashSaleGraph.Clear();
				}
				if (paymentGraph != null)
				{
					paymentGraph.Clear();
				}
			}
		}

		protected virtual Type GetBQLStatement()
		{
			var action = Filter.Current.Action;

			Type where = TM.OwnedFilter.ProjectionAttribute.ComposeWhere(
				typeof(PrintInvoicesFilter),
				typeof(ARInvoice.workgroupID),
				typeof(ARInvoice.ownerID));

			Type printWhere =
				typeof(Where<ARRegister.hold, Equal<False>, And<ARRegister.scheduled, Equal<False>, And<ARRegister.voided, Equal<False>,
					And<ARRegister.dontPrint, Equal<False>,
					And<ARRegister.printed, NotEqual<True>,
					And<ARInvoice.refNbr, IsNotNull>>>>>>);

			Type markWhere =
					typeof(Where<ARRegister.hold, Equal<False>, And<ARRegister.scheduled, Equal<False>, And<ARRegister.voided, Equal<False>,
					And<ARInvoice.creditHold, Equal<False>,
					And<ARRegister.dontEmail, Equal<False>,
					And<ARRegister.emailed, NotEqual<True>,
					And<ARRegister.docType, In3<ARDocType.invoice, ARDocType.creditMemo, ARDocType.debitMemo,
						ARDocType.finCharge, ARDocType.smallCreditWO>>>>>>>>);


			Type emailInvoiceWhere =
				typeof(Where<ARRegister.hold, Equal<False>, And<ARRegister.scheduled, Equal<False>, And<ARRegister.voided, Equal<False>,
					And<ARInvoice.creditHold, Equal<False>,
					And<ARRegister.dontEmail, Equal<False>,
					And<ARRegister.emailed, NotEqual<True>>>>>>>);


			Type emailPaymentReceiptsWhere =
				typeof(Where<ARRegister.hold, Equal<False>, And<ARRegister.scheduled, Equal<False>,
					And<ARRegister.voided, Equal<False>,
					And<ARRegister.dontEmail, Equal<False>,
					And<ARRegister.emailed, NotEqual<True>,
					And<ARRegister.released, Equal<True>,
					And<Where2<Where<ARPayment.docType, In3<ARDocType.payment, ARDocType.prepayment, ARDocType.voidPayment, ARDocType.refund, ARDocType.voidRefund, ARDocType.cashSale, ARDocType.cashReturn>,
						And<ARPayment.isCCPayment, Equal<False>>>,
					Or2<Where<ARPayment.docType, In3<ARDocType.payment, ARDocType.prepayment, ARDocType.cashSale>, And<ARPayment.isCCPayment, Equal<True>, And<ARPayment.isCCCaptured, Equal<True>>>>,
					Or2<Where<ARPayment.docType, In3<ARDocType.voidPayment, ARDocType.cashReturn>, And<ARPayment.isCCPayment, Equal<True>, And<ARRegister.released, Equal<True>, And<ARPayment.isCCCaptured, Equal<False>, Or<ARPayment.isCCRefunded, Equal<True>>>>>>,
					Or<Where<ARPayment.docType, In3<ARDocType.refund, ARDocType.cashReturn>, And<ARPayment.isCCPayment, Equal<True>, And<ARPayment.isCCRefunded, Equal<True>>>>>>>>>>>>>>>);

			Type dateWhere =
					typeof(Where<ARRegister.docDate, LessEqual<Current<PrintInvoicesFilter.endDate>>,
							And<ARRegister.docDate, GreaterEqual<Current<PrintInvoicesFilter.beginDate>>>>);

			Type customerWhere = typeof(Where<Current<PrintInvoicesFilter.customerID>, IsNull,
				Or<ARRegister.customerID, Equal<Current<PrintInvoicesFilter.customerID>>>>);

			Type aggregateEmailsWhere = typeof(Where<Current<PrintInvoicesFilter.aggregateEmails>, Equal<False>,
				Or<ARRegister.docType, NotIn3<ARDocType.cashSale, ARDocType.cashReturn>>>); // replicating the logic from ProcessDocuments() method

			Type whereAnd;
			if (Filter.Current.ShowAll == true)
			{
				dateWhere = typeof(Where<True, Equal<True>>);
				if (action == PrintARDocumentsAction.None)
				{
					whereAnd = typeof(Where<True, Equal<False>>);
				}
				else if (action == PrintARDocumentsAction.EmailPaymentReceipt)
				{
					whereAnd = typeof(Where<ARRegister.hold, Equal<False>, And<ARRegister.scheduled, Equal<False>,
						And<ARRegister.voided, Equal<False>,
						And<ARRegister.released, Equal<True>,
						And<Where2<Where<ARPayment.docType, In3<ARDocType.payment, ARDocType.prepayment, ARDocType.voidPayment, ARDocType.refund, ARDocType.voidRefund, ARDocType.cashSale, ARDocType.cashReturn>,
							And<ARPayment.isCCPayment, Equal<False>>>,
						Or2<Where<ARPayment.docType, In3<ARDocType.payment, ARDocType.prepayment, ARDocType.cashSale>, And<ARPayment.isCCPayment, Equal<True>, And<ARPayment.isCCCaptured, Equal<True>>>>,
						Or2<Where<ARPayment.docType, In3<ARDocType.voidPayment, ARDocType.cashReturn>, And<ARPayment.isCCPayment, Equal<True>, And<ARRegister.released, Equal<True>, And<ARPayment.isCCCaptured, Equal<False>, Or<ARPayment.isCCRefunded, Equal<True>>>>>>,
						Or<Where<ARPayment.docType, In3<ARDocType.refund, ARDocType.cashReturn>, And<ARPayment.isCCPayment, Equal<True>, And<ARPayment.isCCRefunded, Equal<True>>>>>>>>>>>>>);
				}
				else if (action == PrintARDocumentsAction.MarkNotEmail)
				{
					whereAnd = typeof(Where<ARRegister.hold, Equal<False>, And<ARRegister.scheduled, Equal<False>,
						And<ARRegister.voided, Equal<False>, And<ARInvoice.creditHold, Equal<False>,
						And<ARRegister.docType, In3<ARDocType.invoice, ARDocType.creditMemo, ARDocType.debitMemo,
						ARDocType.finCharge, ARDocType.smallCreditWO>>>>>>);
				}
				else
				{
					whereAnd = typeof(Where<ARRegister.hold, Equal<False>, And<ARRegister.scheduled, Equal<False>,
						And<ARRegister.voided, Equal<False>, And<ARInvoice.creditHold, Equal<False>>>>>);
				}
			}
			else
			{
				switch (action)
				{
					case PrintARDocumentsAction.PrintInvoice:
						whereAnd = printWhere;
						break;
					case PrintARDocumentsAction.EmailInvoice:
						whereAnd = emailInvoiceWhere;
						break;
					case PrintARDocumentsAction.EmailPaymentReceipt:
						whereAnd = emailPaymentReceiptsWhere;
						break;
					case PrintARDocumentsAction.MarkNotEmail:
						whereAnd = markWhere;
						break;
					default:
						whereAnd = typeof(Where<True, Equal<False>>);
						break;
				}
			}

			Type select =
				BqlCommand.Compose(
					typeof(Select2<,,>), typeof(ARRegisterPrintDoc),
					typeof(InnerJoinSingleTable<Customer, On<Customer.bAccountID, Equal<ARRegister.customerID>>,
						LeftJoinSingleTable<ARInvoice, On<ARInvoice.refNbr, Equal<ARRegister.refNbr>, And<ARInvoice.docType, Equal<ARRegister.docType>>>,
						LeftJoinSingleTable<ARPayment, On<ARPayment.refNbr, Equal<ARRegister.refNbr>, And<ARPayment.docType, Equal<ARRegister.docType>>>>>>),
					typeof(Where2<,>),
					typeof(Match<Customer, Current<AccessInfo.userName>>),
					typeof(And2<,>), whereAnd,
					typeof(And2<,>), dateWhere,
					typeof(And2<,>), where,
					typeof(And2<,>), customerWhere,
					typeof(And<>), aggregateEmailsWhere);
			return select;
		}

		public override bool IsDirty => false;

		protected virtual void PrintInvoicesFilter_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			PrintInvoicesFilter filter = (PrintInvoicesFilter)e.Row;

			if (filter != null && !String.IsNullOrEmpty(filter.Action))
			{
				Dictionary<string, object> parameters = Filter.Cache.ToDictionary(e.Row);

				bool showPrintSettings = IsPrintingAllowed(filter);

				PXUIFieldAttribute.SetVisible<PrintInvoicesFilter.printWithDeviceHub>(sender, filter, showPrintSettings);
				PXUIFieldAttribute.SetVisible<PrintInvoicesFilter.definePrinterManually>(sender, filter, showPrintSettings);
				PXUIFieldAttribute.SetVisible<PrintInvoicesFilter.printerID>(sender, filter, showPrintSettings);
				PXUIFieldAttribute.SetVisible<PrintInvoicesFilter.numberOfCopies>(sender, filter, showPrintSettings);

				bool usingEmailAction = filter.Action == PrintARDocuments.PrintARDocumentsAction.EmailInvoice;
				bool? sendConsolidatedEmail = filter?.AggregateEmails;

				PXUIFieldAttribute.SetVisible<PrintInvoicesFilter.aggregateEmails>(sender, null, usingEmailAction);
				PXUIFieldAttribute.SetVisible<PrintInvoicesFilter.aggregateAttachments>(sender, null, usingEmailAction);
				PXUIFieldAttribute.SetEnabled<PrintInvoicesFilter.aggregateAttachments>(sender, null, usingEmailAction && sendConsolidatedEmail == true);

				if (PXContext.GetSlot<AUSchedule>() == null)
				{
					PXUIFieldAttribute.SetEnabled<PrintInvoicesFilter.definePrinterManually>(sender, filter, filter.PrintWithDeviceHub == true);
					PXUIFieldAttribute.SetEnabled<PrintInvoicesFilter.numberOfCopies>(sender, filter, filter.PrintWithDeviceHub == true);
					PXUIFieldAttribute.SetEnabled<PrintInvoicesFilter.printerID>(sender, filter, filter.PrintWithDeviceHub == true && filter.DefinePrinterManually == true);
				}
			}
		}

		protected virtual bool IsPrintingAllowed(PrintInvoicesFilter filter)
		{
			return PXAccess.FeatureInstalled<FeaturesSet.deviceHub>() &&
				filter != null && !String.IsNullOrEmpty(filter.Action) && filter.Action == PrintARDocumentsAction.PrintInvoice;
		}

		protected virtual void PrintInvoicesFilter_Action_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			foreach (ARRegister document in ARDocumentList.Cache.Updated)
			{
				ARDocumentList.Cache.SetDefaultExt<ARRegister.selected>(document);
			}
		}

		public virtual void PrintInvoicesFilter_RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			if ((!sender.ObjectsEqual<PrintInvoicesFilter.action>(e.Row, e.OldRow) || !sender.ObjectsEqual<PrintInvoicesFilter.definePrinterManually>(e.Row, e.OldRow) || !sender.ObjectsEqual<PrintInvoicesFilter.printWithDeviceHub>(e.Row, e.OldRow))
				&& Filter.Current != null && PXAccess.FeatureInstalled<FeaturesSet.deviceHub>() && Filter.Current.PrintWithDeviceHub == true && Filter.Current.DefinePrinterManually == true
				&& (PXContext.GetSlot<AUSchedule>() == null || !(Filter.Current.PrinterID != null && ((PrintInvoicesFilter)e.OldRow).PrinterID == null)))
			{
				Filter.Current.PrinterID = new NotificationUtility(this).SearchPrinter(ARNotificationSource.Customer, ARReports.InvoiceMemoReportID, Accessinfo.BranchID);
			}
		}

		protected virtual void PrintInvoicesFilter_BeginDate_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			e.NewValue = Accessinfo.BusinessDate.Value.AddMonths(-1);
		}

		protected virtual void PrintInvoicesFilter_PrinterName_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			PrintInvoicesFilter row = (PrintInvoicesFilter)e.Row;
			if (row != null)
			{
				if (!IsPrintingAllowed(row))
					e.NewValue = null;
			}
		}
	}

	[Serializable]
	[PXCacheName(Common.Messages.PrintEmailDocumentsFilter)]
	public partial class PrintInvoicesFilter : PXBqlTable, IBqlTable, PX.SM.IPrintable, IMassEmailingAction
	{
		#region CurrentOwnerID
		public abstract class currentOwnerID : PX.Data.BQL.BqlInt.Field<currentOwnerID> { }
		[PXDBInt]
		[CR.CRCurrentOwnerID]
		public virtual int? CurrentOwnerID { get; set; }
		#endregion
		#region OwnerID
		public abstract class ownerID : PX.Data.BQL.BqlInt.Field<ownerID> { }
		protected int? _OwnerID;
		[PX.TM.SubordinateOwner(DisplayName = "Assigned To")]
		public virtual int? OwnerID
		{
			get
			{
				return (_MyOwner == true) ? CurrentOwnerID : _OwnerID;
			}
			set
			{
				_OwnerID = value;
			}
		}
		#endregion
		#region MyOwner
		public abstract class myOwner : PX.Data.BQL.BqlBool.Field<myOwner> { }
		protected Boolean? _MyOwner;
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Me")]
		public virtual Boolean? MyOwner
		{
			get
			{
				return _MyOwner;
			}
			set
			{
				_MyOwner = value;
			}
		}
		#endregion
		#region WorkGroupID
		public abstract class workGroupID : PX.Data.BQL.BqlInt.Field<workGroupID> { }
		protected Int32? _WorkGroupID;
		[PXDBInt]
		[PXUIField(DisplayName = "Workgroup")]
		[PXSelector(typeof(Search<EPCompanyTree.workGroupID,
			Where<EPCompanyTree.workGroupID, IsWorkgroupOrSubgroupOfContact<Current<AccessInfo.contactID>>>>),
		 SubstituteKey = typeof(EPCompanyTree.description))]
		public virtual Int32? WorkGroupID
		{
			get
			{
				return (_MyWorkGroup == true) ? null : _WorkGroupID;
			}
			set
			{
				_WorkGroupID = value;
			}
		}
		#endregion
		#region MyWorkGroup
		public abstract class myWorkGroup : PX.Data.BQL.BqlBool.Field<myWorkGroup> { }
		protected Boolean? _MyWorkGroup;
		[PXDefault(false)]
		[PXDBBool]
		[PXUIField(DisplayName = "My", Visibility = PXUIVisibility.Visible)]
		public virtual Boolean? MyWorkGroup
		{
			get
			{
				return _MyWorkGroup;
			}
			set
			{
				_MyWorkGroup = value;
			}
		}
		#endregion
		#region FilterSet
		public abstract class filterSet : PX.Data.BQL.BqlBool.Field<filterSet> { }
		[PXDefault(false)]
		[PXDBBool]
		public virtual Boolean? FilterSet
		{
			get
			{
				return
					this.OwnerID != null ||
					this.WorkGroupID != null ||
					this.MyWorkGroup == true;
			}
		}
		#endregion
		#region Action
		public abstract class action : PX.Data.BQL.BqlString.Field<action> { }
		protected string _Action;
		[PXString(IsFixed = true)]
		[PXDefault(PrintARDocuments.PrintARDocumentsAction.None, PersistingCheck = PXPersistingCheck.Nothing)]
		[PrintARDocuments.PrintARDocumentsAction.List]
		[PXUIField(DisplayName = "Action")]
		public virtual string Action
		{
			get
			{
				return this._Action;
			}
			set
			{
				this._Action = value;
			}
		}
		#endregion

		#region ShowAll
		public abstract class showAll : PX.Data.BQL.BqlBool.Field<showAll> { }
		protected Boolean? _ShowAll;
		[PXDefault()]
		[PXDBBool]
		[PXUIField(DisplayName = "Show All", Visibility = PXUIVisibility.Visible)]
		public virtual Boolean? ShowAll
		{
			get
			{
				return _ShowAll;
			}
			set
			{
				_ShowAll = value;
			}
		}
		#endregion
		#region BeginDate
		public abstract class beginDate : PX.Data.BQL.BqlDateTime.Field<beginDate> { }
		protected DateTime? _BeginDate;
		[PXDate()]
		[PXUIField(DisplayName = "Start Date", Visibility = PXUIVisibility.Visible)]
		[PXDefault(typeof(AccessInfo.businessDate), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual DateTime? BeginDate
		{
			get
			{
				return this._BeginDate;
			}
			set
			{
				this._BeginDate = value;
			}
		}
		#endregion
		#region EndDate
		public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate> { }
		protected DateTime? _EndDate;
		[PXDate()]
		[PXDefault(typeof(AccessInfo.businessDate), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "End Date", Visibility = PXUIVisibility.Visible)]
		public virtual DateTime? EndDate
		{
			get
			{
				return this._EndDate;
			}
			set
			{
				this._EndDate = value;
			}
		}
		#endregion

		#region PrintWithDeviceHub
		public abstract class printWithDeviceHub : PX.Data.BQL.BqlBool.Field<printWithDeviceHub> { }
		protected bool? _PrintWithDeviceHub;
		[PXDBBool]
		[PXDefault(typeof(FeatureInstalled<FeaturesSet.deviceHub>))]
		[PXUIField(DisplayName = "Print with DeviceHub")]
		public virtual bool? PrintWithDeviceHub
		{
			get
			{
				return _PrintWithDeviceHub;
			}
			set
			{
				_PrintWithDeviceHub = value;
			}
		}
		#endregion
		#region DefinePrinterManually
		public abstract class definePrinterManually : PX.Data.BQL.BqlBool.Field<definePrinterManually> { }
		protected bool? _DefinePrinterManually = false;
		[PXDBBool]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Define Printer Manually")]
		public virtual bool? DefinePrinterManually
		{
			get
			{
				return _DefinePrinterManually;
			}
			set
			{
				_DefinePrinterManually = value;
			}
		}
		#endregion
		#region PrinterID
		public abstract class printerID : PX.Data.BQL.BqlGuid.Field<printerID> { }
		protected Guid? _PrinterID;
		[PX.SM.PXPrinterSelector]
		public virtual Guid? PrinterID
		{
			get
			{
				if (PrintWithDeviceHub != true || DefinePrinterManually != true)
				{
					return null;
				}
				return this._PrinterID;
			}
			set
			{
				this._PrinterID = value;
			}
		}
		#endregion
		#region NumberOfCopies
		public abstract class numberOfCopies : PX.Data.BQL.BqlInt.Field<numberOfCopies> { }
		protected int? _NumberOfCopies;
		[PXDBInt(MinValue = 1)]
		[PXDefault(1)]
		[PXFormula(typeof(Selector<PrintInvoicesFilter.printerID, PX.SM.SMPrinter.defaultNumberOfCopies>))]
		[PXUIField(DisplayName = "Number of Copies", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? NumberOfCopies
		{
			get
			{
				return this._NumberOfCopies;
			}
			set
			{
				this._NumberOfCopies = value;
			}
		}
		#endregion

		#region CustomerID
		public abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }

		/// <summary>
		/// The identifier of the customer.
		/// </summary>
		[Customer]
		public int? CustomerID { get; set; }
		#endregion

		#region AggregateEmails
		public abstract class aggregateEmails : PX.Data.BQL.BqlBool.Field<aggregateEmails> { }

		/// <inheritdoc cref="IMassEmailingAction.AggregateEmails" />
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBBool]
		[PXUIField(DisplayName = "Send Documents in One Email")]
		public bool? AggregateEmails { get; set; }
		#endregion
		#region AggregateAttachments
		public abstract class aggregateAttachments : PX.Data.BQL.BqlBool.Field<aggregateAttachments> { }

		/// <inheritdoc cref="IMassEmailingAction.AggregateAttachments" />
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBBool]
		[PXFormula(typeof(Default<aggregateEmails>))]
		[PXUIField(DisplayName = "Combine into One File")]
		public bool? AggregateAttachments { get; set; }
		#endregion
		#region AggregatedAttachmentFileName
		public abstract class aggregatedAttachmentFileName : PX.Data.BQL.BqlString.Field<aggregatedAttachmentFileName> { }

		/// <inheritdoc cref="IMassEmailingAction.AggregatedAttachmentFileName" />
		[PXDefault(CR.MessagesNoPrefix.SingleEmailAttachmentName_ARInvoice, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBString]
		public string AggregatedAttachmentFileName { get; set; }
		#endregion
	}

}
