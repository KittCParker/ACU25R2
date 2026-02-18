using System;
using System.Collections.Generic;
using System.Collections;
using PX.Data;
using PX.Objects.CA;
using PX.Common;
using PX.Objects.CR.Extensions;

namespace PX.Objects.AR
{
	[PX.Objects.GL.TableAndChartDashboardType]
	public class CCTransactionsHistoryEnq : PXGraph<CCTransactionsHistoryEnq>
	{
		#region Internal Types
		public static class CardSearchOption
		{

			public const string PartialNumber = "P";
			public const string FullNumber = "F";

			public class ListAttribute : PXStringListAttribute
			{
				public ListAttribute()
					: base(
					new string[] { PartialNumber, FullNumber },
					new string[] { Messages.PMInstanceSearchByPartialNumber, Messages.PMInstanceSearchByFullNumber })
				{ }

			}
		}
		[Serializable]
		public partial class CCTransactionsHistoryFilter : PXBqlTable, IBqlTable
		{
			#region PaymentMethodID
			public abstract class paymentMethodID : PX.Data.BQL.BqlString.Field<paymentMethodID> { }
			protected String _PaymentMethodID;
			[PXDBString(10, IsUnicode = true)]
			[PXDefault()]
			//[PXDefault(typeof(Search<PaymentMethod.paymentMethodID, Where<PaymentMethod.paymentType, Equal<PaymentMethodType.creditCard>>>))]
			[PXUIField(DisplayName = "Payment Method")]//, TabOrder =1)]
			[PXSelector(typeof(Search<PaymentMethod.paymentMethodID,
								Where<PaymentMethod.paymentType, Equal<PaymentMethodType.creditCard>,
								Or<PaymentMethod.paymentType, Equal<PaymentMethodType.eft>>>>),
								DescriptionField = typeof(PaymentMethod.descr))]
			public virtual String PaymentMethodID
			{
				get
				{
					return this._PaymentMethodID;
				}
				set
				{
					this._PaymentMethodID = value;
				}
			}
			#endregion
			#region CardType
			public abstract class cardType : PX.Data.BQL.BqlString.Field<cardType> { }

			[PXDBString(3, IsFixed = true)]
			[PXUIField(DisplayName = "Card/Account Type")]
			[CardType.ListWithBlankItem]
			public virtual string CardType
			{
				get;
				set;
			}
			#endregion
			#region CustomerID
			public abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }
			/// <summary>
			/// The identifier of a customer for which the thansaction history must be retrieved.
			/// </summary>
			[PXUIField(DisplayName = "Customer")]
			[Customer(Visibility = PXUIVisibility.SelectorVisible, Required = false, DescriptionField = typeof(Customer.acctName))]
			public virtual Int32? CustomerID
			{
				get;
				set;
			}
			#endregion
			#region StartDate
			public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }

			protected DateTime? _StartDate;

			[PXDBDate()]
			[PXDefault(typeof(AccessInfo.businessDate))]
			[PXUIField(DisplayName = "Start Date")]//,TabOrder = 12)]
			public virtual DateTime? StartDate
			{
				get
				{
					return this._StartDate;
				}
				set
				{
					this._StartDate = value;
				}
			}
			#endregion
			#region EndDate
			public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate> { }
			protected DateTime? _EndDate;
			[PXDBDate()]
			[PXDefault(typeof(AccessInfo.businessDate))]
			[PXUIField(DisplayName = "End Date")]//,TabOrder = 15)]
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
			#region EndDatePlusOne
			public abstract class endDatePlusOne : PX.Data.BQL.BqlDateTime.Field<endDatePlusOne> { }
			[PXDBDate()]
			public virtual DateTime? EndDatePlusOne
			{
				get
				{
					if (this._EndDate.HasValue)
						return this._EndDate.Value.AddDays(1);
					return this._EndDate;
				}
				set
				{
				}
			}
			#endregion
			#region Amount
			public abstract class amount : PX.Data.BQL.BqlDecimal.Field<amount> { }

			protected Decimal? _Amount;
			[PXDBDecimal(4)]
			[PXUIField(DisplayName = "Amount")]//,TabOrder = 18)]
			public virtual Decimal? Amount
			{
				get
				{
					return this._Amount;
				}
				set
				{
					this._Amount = value;
				}
			}
			#endregion
			#region ProcessingCenterID
			public abstract class processingCenterID : PX.Data.BQL.BqlString.Field<processingCenterID> { }
			protected String _ProcessingCenterID;
			[PXDBString(10, IsUnicode = true)]
			[PXSelector(typeof(Search<CCProcessingCenter.processingCenterID>))]
			[PXUIField(DisplayName = "Proc. Center ID")]//,TabOrder=20)]
			public virtual String ProcessingCenterID
			{
				get
				{
					return this._ProcessingCenterID;
				}
				set
				{
					this._ProcessingCenterID = value;
				}
			}
			#endregion
			#region PMInstanceID
			public abstract class pMInstanceID : PX.Data.BQL.BqlInt.Field<pMInstanceID> { }
			/// <summary>
			/// The identifier of a customer payment method for which the thansaction history must be retrieved.
			/// </summary>
			[PXDBInt]
			[PXSelector(typeof(Search2<CustomerPaymentMethod.pMInstanceID,
								InnerJoin<Customer, On<Customer.bAccountID, Equal<CustomerPaymentMethod.bAccountID>>>,
								Where<CustomerPaymentMethod.paymentMethodID, Equal<Current<CCTransactionsHistoryFilter.paymentMethodID>>,
								And<CustomerPaymentMethod.isActive, Equal<True>,
								And2<Where<CustomerPaymentMethod.cCProcessingCenterID, Equal<Current<CCTransactionsHistoryFilter.processingCenterID>>,
									Or<Current<CCTransactionsHistoryFilter.processingCenterID>, IsNull>>,
								And2<Where<Customer.bAccountID, Equal<Current<CCTransactionsHistoryFilter.customerID>>,
									Or<Current<CCTransactionsHistoryFilter.customerID>, IsNull>>,
								And<Where<CustomerPaymentMethod.cardType, Equal<Current<CCTransactionsHistoryFilter.cardType>>,
									Or<Current<CCTransactionsHistoryFilter.cardType>, IsNull>>
								>>>>>>), new Type[] {
									typeof(CustomerPaymentMethod.descr),
									typeof(Customer.acctCD),
									typeof(Customer.acctName)
								})]
			[PXUIField(DisplayName = "Card/Account Nbr.")]//,TabOrder = 14)]
			public virtual Int32? PMInstanceID
			{
				get;
				set;
			}
			#endregion
		}
		#endregion

		#region Ctor + Member Declaration
		public PXFilter<CCTransactionsHistoryFilter> Filter;
		public PXCancel<CCTransactionsHistoryFilter> Cancel;
		// CCProcTran.PMInstanceID can be null. In this case, we gather the necessary information
		// from the ExternalTransaction and ARPayment. Ignore ARPayment if CPM exists.
		[PXFilterable]
		public PXSelectJoin<
			CCProcTran,
			InnerJoin<ExternalTransaction,
				On<ExternalTransaction.transactionID, Equal<CCProcTran.transactionID>>,
			LeftJoin<CustomerPaymentMethod,
				On<CustomerPaymentMethod.pMInstanceID, Equal<CCProcTran.pMInstanceID>>,
			LeftJoin<ARPayment,
				On<ARPayment.docType, Equal<CCProcTran.docType>,
				And<ARPayment.refNbr, Equal<CCProcTran.refNbr>>>,
			LeftJoin<Customer,
				On<IsNull<CustomerPaymentMethod.bAccountID, ARPayment.customerID>, Equal<Customer.bAccountID>>>>>>>
			CCTrans;

		public PXSetup<ARSetup> ARSetup;
		public PXAction<CCTransactionsHistoryFilter> ViewDocument;
		public PXAction<CCTransactionsHistoryFilter> ViewCustomer;
		public PXAction<CCTransactionsHistoryFilter> ViewPaymentMethod;
		public PXAction<CCTransactionsHistoryFilter> ViewExternalTransaction;

		protected string CardNumber_DetailID = string.Empty;
		protected string NameOnCard_DetailID = string.Empty;
		public CCTransactionsHistoryEnq()
		{
			ARSetup setup = ARSetup.Current;
			this.CCTrans.Cache.AllowInsert = false;
			this.CCTrans.Cache.AllowUpdate = false;
			this.CCTrans.Cache.AllowDelete = false;

			PXUIFieldAttribute.SetRequired<ARPayment.customerID>(Caches[typeof(ARPayment)], false);
			PXUIFieldAttribute.SetRequired<Customer.acctName>(Caches[typeof(Customer)], false);
			PXUIFieldAttribute.SetRequired<CCProcTran.processingCenterID>(CCTrans.Cache, false);
			PXUIFieldAttribute.SetRequired<CCProcTran.startTime>(CCTrans.Cache, false);
		}
		#endregion

		#region Selection Delegates
		public virtual IEnumerable cCTrans()
		{
			List<PXResult<CCProcTran, ExternalTransaction, CustomerPaymentMethod, ARPayment, Customer>> res =
				new List<PXResult<CCProcTran, ExternalTransaction, CustomerPaymentMethod, ARPayment, Customer>>();

			CCTransactionsHistoryFilter filter = (CCTransactionsHistoryFilter)this.Filter.Current;

			if (filter != null && string.IsNullOrEmpty(filter.PaymentMethodID) == false &&
				filter.StartDate.HasValue && filter.EndDate.HasValue)
			{
				GetInternalData(filter.PaymentMethodID);

				var ccTransView = new PXView(this, true, CCTrans.View.BqlSelect);

				ccTransView.WhereAnd<
					Where<IsNull<CustomerPaymentMethod.paymentMethodID, ARPayment.paymentMethodID>,
						Equal<Current<CCTransactionsHistoryFilter.paymentMethodID>>>>();
				ccTransView.WhereAnd<Where<CCProcTran.startTime, GreaterEqual<Current<CCTransactionsHistoryFilter.startDate>>>>();
				ccTransView.WhereAnd<Where<CCProcTran.startTime, LessEqual<Current<CCTransactionsHistoryFilter.endDatePlusOne>>>>();

				if (string.IsNullOrEmpty(filter.ProcessingCenterID) == false)
				{
					ccTransView.WhereAnd<Where<CCProcTran.processingCenterID, Equal<Current<CCTransactionsHistoryFilter.processingCenterID>>>>();
				}
				if (filter.PMInstanceID.HasValue)
				{
					ccTransView.WhereAnd<Where<CustomerPaymentMethod.pMInstanceID, Equal<Current<CCTransactionsHistoryFilter.pMInstanceID>>>>();
				}
				if (string.IsNullOrEmpty(filter.CardType) == false)
				{
					ccTransView.WhereAnd<
						Where<IsNull<CustomerPaymentMethod.cardType, ExternalTransaction.cardType>,
							Equal<Current<CCTransactionsHistoryFilter.cardType>>>>();
				}
				if (string.IsNullOrEmpty(filter.ProcessingCenterID) == false)
				{
					ccTransView.WhereAnd<
						Where<IsNull<CustomerPaymentMethod.cCProcessingCenterID, CCProcTran.processingCenterID>,
							Equal<Current<CCTransactionsHistoryFilter.processingCenterID>>>>();
				}
				if (filter.CustomerID.HasValue)
				{
					ccTransView.WhereAnd<Where<Customer.bAccountID, Equal<Current<CCTransactionsHistoryFilter.customerID>>>>();
				}

				foreach (PXResult<CCProcTran, ExternalTransaction, CustomerPaymentMethod, ARPayment, Customer> it in ccTransView.SelectWithViewContext())
				{
					ARPayment payment = it;
					CCProcTran ccTran = it;
					if (ccTran.TranType.IsIn(CCTranTypeCode.Credit, CCTranTypeCode.VoidTran, CCTranTypeCode.Rejection))
					{
						ARPayment voiding = PXSelect<ARPayment, Where<ARPayment.refNbr, Equal<Required<ARPayment.refNbr>>,
														And<ARPayment.docType, Equal<ARDocType.voidPayment>>>>.Select(this, payment.RefNbr);
						if (voiding != null)
						{
							((ARPayment)it).DocType = ARDocType.VoidPayment;
							((CCProcTran)it).DocType = ARDocType.VoidPayment;
						}
					}
					yield return it;
				}
			}
			yield break;
		}

		private void GetInternalData(string paymentMethodID)
		{
			PaymentMethodDetail paymentMethodDetail = PXSelectReadonly<PaymentMethodDetail,
				Where<PaymentMethodDetail.paymentMethodID, Equal<Required<PaymentMethodDetail.paymentMethodID>>,
					And<PaymentMethodDetail.useFor, Equal<PaymentMethodDetailUsage.useForARCards>,
					And<PaymentMethodDetail.isIdentifier, Equal<True>>>>>.Select(this, paymentMethodID);
			if (paymentMethodDetail != null)
			{
				CardNumber_DetailID = paymentMethodDetail.DetailID;
				//CardNumber_IsEncrypted = (paymentMethodDetail.IsEncrypted == true);
			}

			paymentMethodDetail = PXSelectReadonly<PaymentMethodDetail,
				Where<PaymentMethodDetail.paymentMethodID, Equal<Required<PaymentMethodDetail.paymentMethodID>>,
					And<PaymentMethodDetail.useFor, Equal<PaymentMethodDetailUsage.useForARCards>,
					And<PaymentMethodDetail.isOwnerName, Equal<True>>>>>.Select(this, paymentMethodID);
			if (paymentMethodDetail != null)
			{
				NameOnCard_DetailID = paymentMethodDetail.DetailID;
				//NameOnCard_IsEncrypted = (paymentMethodDetail.IsEncrypted == true);
			}
		}

		#endregion

		#region Actions

		[PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewDocument(PXAdapter adapter)
		{
			CCProcTran tran = this.CCTrans.Current;
			if (tran != null)
			{
				PXGraph target = FindSourceDocumentGraph(tran.DocType, tran.RefNbr, tran.OrigDocType, tran.OrigRefNbr);
				if (target != null)
					throw new PXRedirectRequiredException(target, true, Messages.ViewDocument) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
			}
			return adapter.Get();
		}

		[PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewCustomer(PXAdapter adapter)
		{
			if (this.CCTrans.Current != null)
			{
				int? customerID = null;
				CCProcTran row = this.CCTrans.Current;
				// Trying to get customer ID from either the CustomerPaymentMethod or the ARPayment
				if (row.PMInstanceID != null)
				{
					CustomerPaymentMethod pmInstance = PXSelect<
						CustomerPaymentMethod,
						Where<CustomerPaymentMethod.pMInstanceID, Equal<Required<CustomerPaymentMethod.pMInstanceID>>>>
						.Select(this, row.PMInstanceID);
					customerID = pmInstance?.BAccountID;
				}
				else
				{
					ARPayment paymentInstance = PXSelect<
						ARPayment,
						Where<ARPayment.docType, Equal<Required<ARPayment.docType>>,
							And<ARPayment.refNbr, Equal<Required<ARPayment.docType>>>>>
						.Select(this, row.DocType, row.RefNbr);
					customerID = paymentInstance?.CustomerID;
				}

				if (customerID != null)
				{
					CustomerMaint graph = PXGraph.CreateInstance<CustomerMaint>();
					graph.BAccount.Current = graph.BAccount.Search<Customer.bAccountID>(customerID);
					if (graph.BAccount.Current != null)
					{
						throw new PXRedirectRequiredException(graph, true, Messages.ViewCustomer) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
					}
				}
			}
			return adapter.Get();
		}

		[PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewPaymentMethod(PXAdapter adapter)
		{
			if (this.CCTrans.Current != null)
			{
				CustomerPaymentMethod payMethod = PXSelect<CustomerPaymentMethod,
					Where<CustomerPaymentMethod.pMInstanceID, Equal<Required<CustomerPaymentMethod.pMInstanceID>>>>
					.Select(this, this.CCTrans.Current.PMInstanceID);
				CustomerPaymentMethodMaint graph = PXGraph.CreateInstance<CustomerPaymentMethodMaint>();
				graph.CustomerPaymentMethod.Current = payMethod;
				throw new PXRedirectRequiredException(graph, true, Messages.ViewPaymentMethod) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
			}
			return adapter.Get();
		}
		#endregion

		#region Filter Events Handler

		public virtual void CCTransactionsHistoryFilter_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			if (e.Row == null) return;

			CCTransactionsHistoryFilter row = (CCTransactionsHistoryFilter)e.Row;

			PXUIFieldAttribute.SetEnabled<CCTransactionsHistoryFilter.pMInstanceID>(sender, e.Row, !string.IsNullOrEmpty(row.PaymentMethodID));
			PXUIFieldAttribute.SetEnabled<CCTransactionsHistoryFilter.customerID>(sender, e.Row, !string.IsNullOrEmpty(row.PaymentMethodID));
			PXUIFieldAttribute.SetEnabled<CCTransactionsHistoryFilter.cardType>(sender, e.Row, !string.IsNullOrEmpty(row.PaymentMethodID));
		}

		public virtual void CCTransactionsHistoryFilter_PaymentMethodID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CCTransactionsHistoryFilter row = (CCTransactionsHistoryFilter)e.Row;
			row.PMInstanceID = null;
			row.CardType = null;
		}

		public virtual void CCTransactionsHistoryFilter_CardType_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CCTransactionsHistoryFilter row = (CCTransactionsHistoryFilter)e.Row;
			row.PMInstanceID = null;
		}

		public virtual void CCTransactionsHistoryFilter_CustomerID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CCTransactionsHistoryFilter row = (CCTransactionsHistoryFilter)e.Row;
			row.PMInstanceID = null;
		}

		#endregion

		public static PXGraph FindSourceDocumentGraph(string docType, string refNbr, string origDocType, string origRefNbr)
		{
			PXGraph target = null;
			if (docType == ARDocType.Payment || docType == ARDocType.Prepayment || docType == ARDocType.VoidPayment || docType == ARDocType.Refund)
			{
				ARPaymentEntry graph = PXGraph.CreateInstance<ARPaymentEntry>();
				graph.Document.Current = graph.Document.Search<ARPayment.refNbr>(refNbr, docType);
				if (graph.Document.Current != null)
					target = graph;
			}
			if (docType == ARDocType.CashSale)
			{
				ARCashSaleEntry graph = PXGraph.CreateInstance<ARCashSaleEntry>();
				graph.Document.Current = graph.Document.Search<Standalone.ARCashSale.refNbr>(refNbr, docType);
				if (graph.Document.Current != null)
					target = graph;
			}
			if (docType == ARDocType.Invoice)
			{
				SO.SOInvoiceEntry graph = PXGraph.CreateInstance<SO.SOInvoiceEntry>();
				graph.Document.Current = graph.Document.Search<ARInvoice.refNbr>(refNbr, docType);
				if (graph.Document.Current != null)
					target = graph;
			}
			if (target == null && !string.IsNullOrEmpty(origRefNbr))
			{
				SO.SOOrderEntry graph = PXGraph.CreateInstance<SO.SOOrderEntry>();
				graph.Document.Current = graph.Document.Search<SO.SOOrder.orderNbr>(origRefNbr, origDocType);
				if (graph.Document.Current != null)
					target = graph;
			}
			return target;
		}
	}
}
