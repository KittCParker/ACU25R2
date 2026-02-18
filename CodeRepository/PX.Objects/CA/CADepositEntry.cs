using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.Common;
using PX.Objects.AR;
using PX.Objects.AP;
using PX.Objects.CM.Extensions;
using PX.Objects.GL;
using PX.Objects.CS;
using PX.Objects.Extensions.MultiCurrency;
using BAccount = PX.Objects.CA.Light.BAccount;
using Location = PX.Objects.CA.Light.Location;
using static PX.Data.BQL.BqlPlaceholder;

namespace PX.Objects.CA
{
	[Serializable]
	public class CADepositEntry : PXGraph<CADepositEntry, CADeposit>
	{
		#region Internal defintions

		public class MultiCurrency : MultiCurrencyGraph<CADepositEntry, CADeposit>
		{
			protected override string Module => GL.BatchModule.CA;

			protected override CurySourceMapping GetCurySourceMapping()
			{
				return new CurySourceMapping(typeof(CashAccount))
				{
					CuryID = typeof(CashAccount.curyID),
					CuryRateTypeID = typeof(CashAccount.curyRateTypeID)
				};
			}

			protected override DocumentMapping GetDocumentMapping()
			{
				return new DocumentMapping(typeof(CADeposit))
				{
					DocumentDate = typeof(CADeposit.tranDate),
					BAccountID = typeof(CADeposit.cashAccountID)
				};
			}

			protected override PXSelectBase[] GetChildren()
			{
				return new PXSelectBase[]
				{
					Base.Document,
					Base.DepositPayments,
					Base.Charges,
					Base.cATransHeaderAndDetails
				};
			}
		}

		[Serializable]
		public partial class PaymentFilter : PXBqlTable, IBqlTable
		{
			#region PaymentMethodID
			public abstract class paymentMethodID : PX.Data.BQL.BqlString.Field<paymentMethodID>
			{
			}

			[PXDBString(10)]
			[PXSelector(typeof(Search<PaymentMethod.paymentMethodID, Where<PaymentMethod.useForAR, Equal<True>>>))]
			[PXUIField(DisplayName = "Payment Method", Enabled = true)]
			public virtual string PaymentMethodID
			{
				get;
				set;
			}
			#endregion
			#region CashAccountID
			public abstract class cashAccountID : PX.Data.BQL.BqlInt.Field<cashAccountID>
			{
			}

			[CashAccount(null, typeof(Search5<CashAccount.cashAccountID,
										InnerJoin<CashAccountDeposit, On<CashAccountDeposit.depositAcctID, Equal<CashAccount.cashAccountID>>>,
										Where<CashAccountDeposit.cashAccountID, Equal<Current<CADeposit.cashAccountID>>,
										And<Match<Current<AccessInfo.userName>>>>, Aggregate<GroupBy<CashAccount.cashAccountID>>>), DisplayName = "Clearing Account")]
			public virtual int? CashAccountID
			{
				get;
				set;
			}
			#endregion
			#region StartDate
			public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate>
			{
			}

			[PXDBDate]
			[PXDefault(typeof(CADeposit.tranDate))]
			[PXUIField(DisplayName = "Start Date")]
			public virtual DateTime? StartDate
			{
				get;
				set;
			}
			#endregion
			#region EndDate
			public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate>
			{
			}

			[PXDBDate]
			[PXDefault(typeof(CADeposit.tranDate))]
			[PXUIField(DisplayName = "End Date")]
			public virtual DateTime? EndDate
			{
				get;
				set;
			}
			#endregion
			#region SelectionTotal
			public abstract class selectionTotal : PX.Data.BQL.BqlDecimal.Field<selectionTotal> { }
			[PXDecimal]
			[PXUnboundDefault(TypeCode.Decimal, "0.0")]
			[PXUIField(DisplayName = "Selection Total", Enabled = false)]
			public virtual Decimal? SelectionTotal
			{
				get;
				set;
			}
			#endregion
			#region NumberOfDocuments
			public abstract class numberOfDocuments : PX.Data.BQL.BqlDecimal.Field<numberOfDocuments> { }
			[PXInt]
			[PXUnboundDefault(TypeCode.Int32, "0")]
			[PXUIField(DisplayName = "Number of Documents", Enabled = false)]
			public virtual int? NumberOfDocuments
			{
				get;
				set;
			}
			#endregion
		}

		[Serializable]
		public partial class ARPaymentUpdate : Light.ARPayment
		{
			#region DocType
			public abstract new class docType : PX.Data.BQL.BqlString.Field<docType>
			{
			}
			#endregion
			#region RefNbr
			public abstract new class refNbr : PX.Data.BQL.BqlString.Field<refNbr>
			{
			}
			#endregion
			#region DepositDate
			public abstract new class depositDate : PX.Data.BQL.BqlDateTime.Field<depositDate>
			{
			}
			#endregion
			#region DepositType
			public abstract new class depositType : PX.Data.BQL.BqlString.Field<depositType>
			{
			}
			#endregion
			#region DepositNbr
			public abstract new class depositNbr : PX.Data.BQL.BqlString.Field<depositNbr>
			{
			}
			#endregion
			#region Deposited
			public abstract new class deposited : PX.Data.BQL.BqlBool.Field<deposited>
			{
			}
			#endregion
			#region Methods
			public virtual void SetReferenceTo(CADeposit doc)
			{
				this.DepositType = doc.TranType;
				this.DepositNbr = doc.RefNbr;
			}
			public virtual void ClearDepositReference()
			{
				this.DepositType = null;
				this.DepositNbr = null;
			}
			#endregion
			#region CustomerCD
			public abstract class customerCD : PX.Data.BQL.BqlInt.Field<customerCD>
			{
			}

			/// <summary>
			/// Identifier of the <see cref="BAccount"/> of the Customer.
			/// </summary>
			/// <value>
			/// Corresponds to the <see cref="BAccount.AcctCD"/> field.
			/// </value>
			[PXString]
			[PXDBScalar(typeof(Search<BAccount.acctCD, Where<BAccount.bAccountID, Equal<ARRegister.customerID>>>))]
			public virtual string CustomerCD
			{
				get;
				set;
			}
			#endregion
			#region CustomerAcctName
			public abstract class customerAcctName : PX.Data.BQL.BqlInt.Field<customerAcctName>
			{
			}

			/// <summary>
			/// Identifier of the <see cref="BAccount"/> of the Customer.
			/// </summary>
			/// <value>
			/// Corresponds to the <see cref="BAccount.AcctName"/> field.
			/// </value>
			[PXString]
			[PXDBScalar(typeof(Search<BAccount.acctName, Where<BAccount.bAccountID, Equal<ARRegister.customerID>>>))]
			public virtual string CustomerAcctName
			{
				get;
				set;
			}
			#endregion
			#region CustomerLocationCD
			public abstract class customerLocationCD : PX.Data.BQL.BqlInt.Field<ARRegister.customerID>
			{
			}

			/// <summary>
			/// Identifier of the <see cref="Location"/> of the Customer.
			/// </summary>
			/// <value>
			/// Corresponds to the <see cref="Location.LocationCD"/> field.
			/// </value>
			[PXString]
			[PXDBScalar(typeof(Search<Location.locationCD, Where<Location.locationID, Equal<ARRegister.customerLocationID>>>))]
			public virtual string CustomerLocationCD
			{
				get;
				set;
			}
			#endregion
		}

		[Serializable]
		public partial class APPaymentUpdate : Light.APPayment
		{
			#region DocType
			public abstract new class docType : PX.Data.BQL.BqlString.Field<docType>
			{
			}
			#endregion
			#region RefNbr
			public abstract new class refNbr : PX.Data.BQL.BqlString.Field<refNbr>
			{
			}
			#endregion
			#region DepositDate
			public abstract new class depositDate : PX.Data.BQL.BqlDateTime.Field<depositDate>
			{
			}
			#endregion
			#region DepositType
			public abstract new class depositType : PX.Data.BQL.BqlString.Field<depositType>
			{
			}
			#endregion
			#region DepositNbr
			public abstract new class depositNbr : PX.Data.BQL.BqlString.Field<depositNbr>
			{
			}
			#endregion
			#region Deposited
			public abstract new class deposited : PX.Data.BQL.BqlBool.Field<deposited>
			{
			}
			#endregion
			#region Methods
			public virtual void SetReferenceTo(CADeposit doc)
			{
				this.DepositType = doc.TranType;
				this.DepositNbr = doc.RefNbr;
			}
			public virtual void ClearDepositReference()
			{
				this.DepositType = null;
				this.DepositNbr = null;
			}
			#endregion
			#region VendorCD
			public abstract class vendorCD : PX.Data.BQL.BqlInt.Field<vendorCD>
			{
			}

			/// <summary>
			/// Identifier of the <see cref="BAccount"/> of the Vendor.
			/// </summary>
			/// <value>
			/// Corresponds to the <see cref="BAccount.AcctCD"/> field.
			/// </value>
			[PXString]
			[PXDBScalar(typeof(Search<BAccount.acctCD, Where<BAccount.bAccountID, Equal<APRegister.vendorID>>>))]
			public virtual string VendorCD
			{
				get;
				set;
			}
			#endregion
			#region VendorAcctName
			public abstract class vendorAcctName : PX.Data.BQL.BqlInt.Field<vendorAcctName>
			{
			}

			/// <summary>
			/// Identifier of the <see cref="BAccount"/> of the Vendor.
			/// </summary>
			/// <value>
			/// Corresponds to the <see cref="BAccount.AcctName"/> field.
			/// </value>
			[PXString]
			[PXDBScalar(typeof(Search<BAccount.acctName, Where<BAccount.bAccountID, Equal<APRegister.vendorID>>>))]
			public virtual string VendorAcctName
			{
				get;
				set;
			}
			#endregion
			#region VendorLocationCD
			public abstract class vendorLocationCD : PX.Data.BQL.BqlInt.Field<vendorLocationCD>
			{
			}

			/// <summary>
			/// Identifier of the <see cref="Location"/> of the Vendor.
			/// </summary>
			/// <value>
			/// Corresponds to the <see cref="Location.LocationCD"/> field.
			/// </value>
			[PXString]
			[PXDBScalar(typeof(Search<Location.locationCD, Where<Location.locationID, Equal<APRegister.vendorLocationID>>>))]
			public virtual string VendorLocationCD
			{
				get;
				set;
			}
			#endregion
		}

		// Acuminator disable once PX1094 NoPXHiddenOrPXCacheNameOnDac [Works the same in APPaymentUpdate and ARPaymentUpdate]
		[Serializable]
		public partial class CAAdjUpdate : Light.CAAdj
		{
			#region AdjTranType
			public abstract new class adjTranType : PX.Data.BQL.BqlString.Field<adjTranType> { }
			#endregion
			#region AdjRefNbr
			public abstract new class adjRefNbr : PX.Data.BQL.BqlString.Field<adjRefNbr> { }
			#endregion
			#region DepositDate
			public abstract new class depositDate : PX.Data.BQL.BqlDateTime.Field<depositDate>
			{
			}
			#endregion
			#region DepositType
			public abstract new class depositType : PX.Data.BQL.BqlString.Field<depositType>
			{
			}
			#endregion
			#region DepositNbr
			public abstract new class depositNbr : PX.Data.BQL.BqlString.Field<depositNbr>
			{
			}
			#endregion
			#region Deposited
			public abstract new class deposited : PX.Data.BQL.BqlBool.Field<deposited>
			{
			}
			#endregion
			#region Methods
			// Acuminator disable once PX1031 InstanceMethodInDac [Works the same APPaymentUpdate and ARPaymentUpdate]
			public virtual void SetReferenceTo(CADeposit doc)
			{
				this.DepositType = doc.TranType;
				this.DepositNbr = doc.RefNbr;
			}
			// Acuminator disable once PX1031 InstanceMethodInDac [Works the same APPaymentUpdate and ARPaymentUpdate]
			public virtual void ClearDepositReference()
			{
				this.DepositType = null;
				this.DepositNbr = null;
			}
			#endregion
		}
		#endregion

		#region Worflow Buttons
		public PXInitializeState<CADeposit> initializeState;

		public PXAction<CADeposit> putOnHold;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Hold", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable PutOnHold(PXAdapter adapter) => adapter.Get();

		public PXAction<CADeposit> releaseFromHold;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Remove Hold", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable ReleaseFromHold(PXAdapter adapter) => adapter.Get();

		public PXAction<CADeposit> printDepositSlip;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = "Print Deposit Slip", MapEnableRights = PXCacheRights.Select)]
		public virtual IEnumerable PrintDepositSlip(PXAdapter adapter, string reportID = null) => Report(adapter, reportID ?? "CA656500", false);

		public PXWorkflowEventHandler<CADeposit> OnReleaseDocument;
		public PXWorkflowEventHandler<CADeposit> OnVoidDocument;
		public PXWorkflowEventHandler<CADeposit> OnUpdateStatus;
		#endregion

		#region Buttons
		public PXAction<CADeposit> Release;
		[PXUIField(DisplayName = Messages.Release, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXProcessButton]
		public virtual IEnumerable release(PXAdapter adapter)
		{
			Save.Press();
			List<CADeposit> list = new List<CADeposit>();
			CADeposit doc = this.Document.Current;
			if (doc.Released == false && doc.Hold == false)
			{
				list.Add(doc);

				CheckIfUnreleasedVoidedEntries();

				PXLongOperation.StartOperation(this, delegate () {
					CADepositEntry.ReleaseDoc(doc);
				});
				return list;
			}

			return adapter.Get();
		}

		protected virtual void CheckIfUnreleasedVoidedEntries()
		{
			var errorFound = false;
			var graph = PXGraph.CreateInstance<CAReleaseProcess>();
			bool voidedEntryWithoutPairExists = false;
			bool unreleasedVoidingEntryExist = false;
			foreach (CADepositDetail iDet in this.DepositPayments.Select())
			{
				try
				{
					CheckIfUnreleasedVoidingEntryExist(iDet);
				}
				catch(PXException e)
				{
					DepositPayments.Cache.RaiseExceptionHandling<CADepositDetail.origModule>(iDet, iDet.OrigModule, new PXSetPropertyException<CADepositDetail.origModule>(e.Message, PXErrorLevel.RowError));
					errorFound = true;
					unreleasedVoidingEntryExist = true;
				}

				if (!string.IsNullOrEmpty(iDet.OrigRefNbr)
					&& iDet.OrigModule == BatchModule.AR
					&& iDet.DetailType == CADepositDetailType.VoidCheckDeposit)
				{
					if (graph.IsVoidedEntryWithoutPair(iDet))
					{
						DepositPayments.Cache.RaiseExceptionHandling<CADepositDetail.origModule>(iDet, iDet.OrigModule, new PXSetPropertyException<CADepositDetail.origModule>(Messages.VoidedDepositCannotBeReleasedDueToInvalidStatusOfPayment, PXErrorLevel.RowError));
						errorFound = true;
						voidedEntryWithoutPairExists = true;
					}
				}
			}

			if(errorFound)
			{
				if(Document.Current.DocType == CATranType.CADeposit)
				{
					throw new PXException(Messages.DepositCannotBeReleasedDueToIncludedPaymentHasUnreleasedVoidingEntry);
				}
				else
				{
					if (unreleasedVoidingEntryExist)
					{
						throw new PXException(Messages.VoidedDepositCannotBeReleasedDueToIncludedPaymentHasUnreleasedVoidingEntry);
					}

					if (voidedEntryWithoutPairExists)
					{
						throw new PXException(Messages.VoidedDepositCannotBeReleasedDueToInvalidStatusOfIncludedPayments);
					}
				}
			}
		}

		protected virtual void CheckIfUnreleasedVoidingEntryExist(CADepositDetail detail)
		{
			var exist = false;
			var isVoidingEntry = false;

			switch (detail.OrigModule)
			{
				case BatchModule.AR:
					{
						isVoidingEntry = ARPaymentType.AllVoidingTypes.Contains(detail.OrigDocType);
						var tranType = isVoidingEntry ? detail.OrigDocType : ARPaymentType.GetVoidingARDocType(detail.OrigDocType);
						if (string.IsNullOrEmpty(tranType)) break;
						exist = PXSelect<ARRegister,
							   Where<ARRegister.released, NotEqual<True>,
							   And<ARRegister.docType, Equal<Required<ARRegister.docType>>,
							   And<ARRegister.refNbr, Equal<Required<ARRegister.refNbr>>
							   >>>>.Select(this, tranType, detail.OrigRefNbr).Any();
						break;
					}
				case BatchModule.AP:
					{
						isVoidingEntry = APPaymentType.AllVoidingTypes.Contains(detail.OrigDocType);
						var tranType = isVoidingEntry ? detail.OrigDocType : APPaymentType.GetVoidingAPDocType(detail.OrigDocType);
						if (string.IsNullOrEmpty(tranType)) break;
						exist = PXSelect<APRegister,
							   Where<APRegister.released, NotEqual<True>,
							   And<APRegister.docType, Equal<Required<APRegister.docType>>,
							   And<APRegister.refNbr, Equal<Required<APRegister.refNbr>>
							   >>>>.Select(this, tranType, detail.OrigRefNbr).Any();
						break;
					}
			}

			if (exist)
			{
				switch (detail.OrigModule)
				{
					case BatchModule.AR:
						switch (detail.OrigDocType)
						{
							case ARDocType.Refund:
								if (!isVoidingEntry)
									throw new PXException(Messages.UnreleasedVoidingEntryExistForRefundToDeleteVoiding, detail.OrigRefNbr);
								else
									throw new PXException(Messages.UnreleasedVoidingEntryExistForRefundToDeleteVoided, detail.OrigRefNbr);
							default:
								if (!isVoidingEntry)
									throw new PXException(Messages.UnreleasedVoidingEntryExistForPaymentToDeleteVoiding, detail.OrigRefNbr);
								else
									throw new PXException(Messages.UnreleasedVoidingEntryExistForPaymentToDeleteVoided, detail.OrigRefNbr);
						}
					case BatchModule.AP:
						switch (detail.OrigDocType)
						{
							case APDocType.Refund:
								if (!isVoidingEntry)
									throw new PXException(Messages.UnreleasedVoidingEntryExistForRefundToDeleteVoiding, detail.OrigRefNbr);
								else
									throw new PXException(Messages.UnreleasedVoidingEntryExistForRefundToDeleteVoided, detail.OrigRefNbr);
							default:
								if (!isVoidingEntry)
									throw new PXException(Messages.UnreleasedVoidingEntryExistForPaymentToDeleteVoiding, detail.OrigRefNbr);
								else
									throw new PXException(Messages.UnreleasedVoidingEntryExistForPaymentToDeleteVoided, detail.OrigRefNbr);
						}
				}
			}
		}

		public PXAction<CADeposit> VoidDocument;
		[PXUIField(DisplayName = Messages.Void, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXProcessButton]
		public virtual IEnumerable voidDocument(PXAdapter adapter)
		{
			CADeposit doc = this.Document.Current;
			if (doc != null && doc.Released == true && doc.TranType == CATranType.CADeposit)
			{
				try
				{
					this._IsVoidCheckInProgress = true;
					this.VoidDepositProc(doc);
					List<CADeposit> rs = new List<CADeposit>();
					rs.Add(Document.Current);
					return rs;
				}
				finally
				{
					this._IsVoidCheckInProgress = false;
				}
			}
			return adapter.Get();
		}

		public PXAction<CADeposit> addPayment;
		[PXUIField(DisplayName = Messages.AddARPayment, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
		[PXLookupButton]
		public virtual IEnumerable AddPayment(PXAdapter adapter)
		{
			if (this.Document.Current != null &&
				 this.Document.Current.TranType == CATranType.CADeposit &&
				  this.Document.Current.Released != true)
			{
				if (this.filter.Current != null)
				{
					this.filter.Cache.RaiseRowSelected(this.filter.Current);
					this.filter.Current.SelectionTotal = 0;
					this.filter.Current.NumberOfDocuments = 0;
				}
				bool needRefresh = false;
				if (this.AvailablePayments.AskExt() == WebDialogResult.OK)
				{
					this.AvailablePayments.Cache.AllowInsert = true;
					IEnumerable<PaymentInfo> toAdd = AvailablePayments.Cache.Inserted.Cast<PaymentInfo>().Where(payment => payment.Selected == true);
					AddPaymentInfoBatch(toAdd);
					foreach (PaymentInfo it in toAdd)
					{
						it.Selected = false;
						needRefresh = true;
					}
				}
				else
				{
					foreach (PaymentInfo it in this.AvailablePayments.Cache.Inserted)
						it.Selected = false;
				}
				this.AvailablePayments.Cache.AllowInsert = false;
				this.AvailablePayments.Cache.Clear();
				if (needRefresh)
					this.DepositPayments.View.RequestRefresh();
			}
			return adapter.Get();
		}

		public PXAction<CADeposit> viewBatch;
		[PXUIField(DisplayName = Messages.ViewBatch, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXLookupButton]
		public virtual IEnumerable ViewBatch(PXAdapter adapter)
		{
			if (this.Document.Current != null)
			{
				string BatchNbr = (string)this.Document.GetValueExt<CADeposit.tranID_CATran_batchNbr>(this.Document.Current);
				if (BatchNbr != null)
				{
					JournalEntry graph = PXGraph.CreateInstance<JournalEntry>();
					graph.Clear();
					Batch newBatch = new Batch();
					graph.BatchModule.Current = PXSelect<GL.Batch,
							Where<GL.Batch.module, Equal<GL.BatchModule.moduleCA>,
							And<GL.Batch.batchNbr, Equal<Required<GL.Batch.batchNbr>>>>>
							.Select(this, BatchNbr);
					throw new PXRedirectRequiredException(graph, "Batch Record");
				}
			}
			return adapter.Get();
		}

		protected virtual IEnumerable Report(PXAdapter adapter,
			[PXString(8, InputMask = "CC.CC.CC.CC")]
			string reportID,
			[PXBool]
			bool refresh
			)
		{
			if (!String.IsNullOrEmpty(reportID))
			{

				Dictionary<string, string> parameters = new Dictionary<string, string>();
				foreach (CADeposit order in adapter.Get<CADeposit>())
				{
					parameters["TranType"] = order.TranType;
					parameters["RefNbr"] = order.RefNbr;
					if (refresh)
						this.Document.Search<CADeposit.refNbr>(order.TranType, order.RefNbr);

				}
				throw new PXReportRequiredException(parameters, reportID, "Report " + reportID);
			}
			return adapter.Get();
		}

		public PXAction<Document> viewBAccount;

		[PXUIField(DisplayName = "View Business Account", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void ViewBAccount()
		{
			CADepositDetail currentPayment = DepositPayments.Current;

			foreach (PXResult<CADepositDetail, PaymentInfo, CA.Light.BAccount, CA.Light.Location> deposit in DepositPayments.Select())
			{
				PaymentInfo paymentInfo = (PaymentInfo)deposit;
				if (paymentInfo.DocType == currentPayment.OrigDocType && paymentInfo.RefNbr == currentPayment.OrigRefNbr)
				{
					CR.BAccount bAccount = CR.BAccount.PK.Find(this, ((CA.Light.BAccount)deposit).BAccountID);
					PXRedirectHelper.TryRedirect(this.Caches[typeof(CR.BAccount)], bAccount, "Business Account", PXRedirectHelper.WindowMode.NewWindow);
					return;
				}
			}
		}

		public PXAction<CADeposit> viewDocument;
		[PXUIField(DisplayName = Messages.ViewDocument, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton()]
		public virtual IEnumerable ViewDocument(PXAdapter adapter)
		{
			if (this.DepositPayments.Current != null)
			{
				CADepositDetail row = (CADepositDetail)this.DepositPayments.Current;
				IDocGraphCreator creator = null;
				switch (row.OrigModule)
				{
					case PX.Objects.GL.BatchModule.AP:
						creator = new APDocGraphCreator(); break;
					case PX.Objects.GL.BatchModule.AR:
						creator = new ARDocGraphCreator(); break;
					case PX.Objects.GL.BatchModule.CA:
						creator = new CADocGraphCreator(); break;
				}
				if (creator != null)
				{
					PXGraph graph = creator.Create(row.OrigDocType, row.OrigRefNbr, null);
					if (graph != null)
					{
						throw new PXRedirectRequiredException(graph, true, "ViewDocument") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
					}
				}
				throw new PXException(Messages.CanNotRedirectToDocumentThisType);
			}
			return adapter.Get();
		}
		#endregion

		#region Ctor + Selects

		public CADepositEntry()
		{
			CASetup setup = casetup.Current;
			OpenPeriodAttribute.SetValidatePeriod<CADeposit.finPeriodID>(Document.Cache, null, PeriodValidation.DefaultSelectUpdate);
			RowUpdated.AddHandler<CADeposit>(ParentFieldUpdated);
			this.AvailablePayments.Cache.AllowDelete = false;
			this.AvailablePayments.Cache.AllowInsert = false;
			PXUIFieldAttribute.SetEnabled(this.AvailablePayments.Cache, null, false);
			PXUIFieldAttribute.SetEnabled<ARPayment.selected>(this.AvailablePayments.Cache, null, true);

			this.FieldSelecting.AddHandler<CADeposit.tranID_CATran_batchNbr>(CADeposit_TranID_CATran_BatchNbr_FieldSelecting);
		}

		public PXSelect<ARRegister> dummy_for_correct_navigation; //Must be first - otherwise CashSales are  not redirected correctly
		public PXSelect<CADeposit, Where<CADeposit.tranType, Equal<Optional<CADeposit.tranType>>>> Document;

		public PXSelect<CADeposit, Where<CADeposit.tranType, Equal<Current<CADeposit.tranType>>,
								And<CADeposit.refNbr, Equal<Current<CADeposit.refNbr>>>>> DocumentCurrent;

		public PXSelect<CADepositDetail, Where<CADepositDetail.refNbr, Equal<Current<CADeposit.refNbr>>,
									 And<CADepositDetail.tranType, Equal<Current<CADeposit.tranType>>>>> Details;

		public PXSelect<CADepositDetail, Where<CADepositDetail.tranType, Equal<Required<CADeposit.tranType>>,
									 And<CADepositDetail.refNbr, Equal<Required<CADeposit.refNbr>>,
									 And<CADepositDetail.origModule, Equal<Required<CADepositDetail.origModule>>,
									 And<CADepositDetail.origDocType, Equal<Required<CADepositDetail.origDocType>>,
									 And<CADepositDetail.origRefNbr, Equal<Required<CADepositDetail.origRefNbr>>>>>>>> CADepositDetail_OrigModuleDocTypeRefNbr;

		public PXSelectJoin<CADepositDetail, LeftJoin<PaymentInfo, On<CADepositDetail.origDocType, Equal<PaymentInfo.docType>,
							And<CADepositDetail.origRefNbr, Equal<PaymentInfo.refNbr>>>,
						InnerJoin<CA.Light.BAccount, On<CA.Light.BAccount.bAccountID, Equal<PaymentInfo.bAccountID>>,
						InnerJoin<CA.Light.Location, On<CA.Light.Location.locationID, Equal<PaymentInfo.locationID>>>>>,
						Where<CADepositDetail.refNbr, Equal<Current<CADeposit.refNbr>>,
							And<CADepositDetail.tranType, Equal<Current<CADeposit.tranType>>>>> DepositPayments;

		public PXFilter<PaymentFilter> filter;

		public PXSelectJoin<PaymentInfo,
							LeftJoin<CA.Light.BAccount, On<CA.Light.BAccount.bAccountID, Equal<PaymentInfo.bAccountID>>,
							LeftJoin<CA.Light.Location, On<CA.Light.Location.locationID, Equal<PaymentInfo.locationID>>,
							LeftJoin<CADepositDetail, On<CADepositDetail.origDocType, Equal<PaymentInfo.docType>,
											And<CADepositDetail.origRefNbr, Equal<PaymentInfo.refNbr>,
											And<CADepositDetail.origModule, Equal<PaymentInfo.module>>>>,
							InnerJoin<CashAccountDeposit, On<CashAccountDeposit.depositAcctID, Equal<PaymentInfo.cashAccountID>,
								And<Where<CashAccountDeposit.paymentMethodID, Equal<PaymentInfo.paymentMethodID>,
									Or<CashAccountDeposit.paymentMethodID, Equal<BQLConstants.EmptyString>>>>>>>>>,
							Where<CashAccountDeposit.cashAccountID, Equal<Current<CADeposit.cashAccountID>>,
								And<PaymentInfo.depositNbr, IsNull,
								And<PaymentInfo.depositAfter, LessEqual<Current<CADeposit.tranDate>>,
								And<CADepositDetail.refNbr, IsNull,
								And<Where<PaymentInfo.paymentMethodID, Equal<Current<PaymentFilter.paymentMethodID>>,
									Or<Current<PaymentFilter.paymentMethodID>, IsNull>>>>>>>> AvailablePayments;

		public PXSelect<ARPaymentUpdate, Where<ARPaymentUpdate.docType, Equal<Required<ARPaymentUpdate.docType>>,
										And<ARPaymentUpdate.refNbr, Equal<Required<ARPaymentUpdate.refNbr>>>>> paymentUpdate;

		public PXSelect<APPaymentUpdate, Where<APPaymentUpdate.docType, Equal<Required<APPaymentUpdate.docType>>,
										And<APPaymentUpdate.refNbr, Equal<Required<APPaymentUpdate.refNbr>>>>> paymentUpdateAP;

		public PXSelect<CAAdjUpdate, Where<CAAdjUpdate.adjTranType, Equal<Required<CAAdjUpdate.adjTranType>>,
								And<CAAdjUpdate.adjRefNbr, Equal<Required<CAAdjUpdate.adjRefNbr>>>>> paymentUpdateCA;

		public PXSelect<CCBatch, Where<CCBatch.depositNbr, Equal<Current<CADeposit.refNbr>>,
								And<Current<CADeposit.tranType>, Equal<CCBatch.depositType>>>> ccBatch;

		public PXSelect<CADepositCharge, Where<CADepositCharge.tranType, Equal<Current<CADeposit.tranType>>,
							And<CADepositCharge.refNbr, Equal<Current<CADeposit.refNbr>>>>> Charges;
		public PXSelect<CashAccount, Where<CashAccount.cashAccountID, Equal<Optional<CADeposit.cashAccountID>>>> cashAccount;

		public PXSetup<CASetup> casetup;

		public PXSelect<CATran, Where<CATran.origModule, Equal<BatchModule.moduleCA>,
					And<CATran.origTranType, Equal<Current<CADeposit.tranType>>,
					And<CATran.origRefNbr, Equal<Current<CADeposit.refNbr>>>>>> cATransHeaderAndDetails;

		public PXSelect<CA.Light.BAccount> bAccountDummy;
		public PXSelect<CA.Light.Location> locationDummy;
		#endregion

		#region Select Delegate

		public virtual IEnumerable availablePayments()
		{
			PXCache cache = this.Caches[typeof(PaymentInfo)];

			foreach (PaymentInfo item in GetAvailablePayments())
			{
				item.Selected = ((PaymentInfo)cache.Locate(item) ?? item).Selected;
				cache.Hold(item);

				yield return item;
			}
		}

		protected virtual IEnumerable GetAvailablePayments()
		{
			PaymentFilter flt = this.filter.Current;
			CADeposit doc = this.Document.Current;
			if (doc == null || doc.CashAccountID == null || doc.Released == true)
				yield break;
			if (!filter.Current.StartDate.HasValue || !filter.Current.EndDate.HasValue)
				yield break;

			PXCache cache = this.Caches[typeof(PaymentInfo)];

			PXSelectBase<ARPaymentUpdate> paymentSelect = CreateARPaymentsQuery(flt);
			foreach (PaymentInfo paymentInfo in ProcessARPaymentRecords(cache, paymentSelect))
			{
				yield return paymentInfo;
			}

			PXSelectBase<APPaymentUpdate> apPaymentSelect = CreateAPPaymentsQuery(flt);
			foreach (PaymentInfo paymentInfo in ProcessAPPaymentRecords(cache, apPaymentSelect))
			{
				yield return paymentInfo;
			}
			PXSelectBase<CAAdjUpdate> CAAdjSelect = CreateCAPaymentsQuery(flt);
			foreach(PaymentInfo paymentInfo in ProcesCAPaymentRecords(cache, CAAdjSelect))
			{
				yield return paymentInfo;
			}
		}

		protected virtual IEnumerable<PaymentInfo> ProcessARPaymentRecords(PXCache cache, PXSelectBase<ARPaymentUpdate> query)
		{
			ARPaymentUpdate last = null;
			foreach (PXResult<ARPaymentUpdate, CADepositDetail, CADeposit, CashAccountDeposit, PaymentMethod> it in query.Select())
			{
				ARPaymentUpdate payment = it;
				CADepositDetail detail = it;
				PaymentMethod pmDef = it;
				if (pmDef.ARVoidOnDepositAccount == false && (payment.Voided == true || ARPaymentType.AllVoidingTypes.Contains(payment.DocType))) continue; //Skip voided and voiding Documents
				bool exist = false;
				if (last != null && last.DocType == payment.DocType && last.RefNbr == payment.RefNbr) continue; //Skip duplicates 
				last = payment;

				//Add filter for CashAccountDeposit.paymentMethodID according to priorities
				foreach (CADepositDetail iDet in this.Details.Select())
				{
					if (iDet.OrigDocType == payment.DocType && iDet.OrigRefNbr == payment.RefNbr
						&& iDet.OrigModule == GL.BatchModule.AR)
					{
						exist = true;
						break;
					}
				}
				if (exist) continue;

				PaymentInfo paymentInfo = Copy(payment, new PaymentInfo());
				try
				{
					cache.Insert(paymentInfo);
				}
				catch (PXException ex)
				{
					cache.SetStatus(paymentInfo, PXEntryStatus.Inserted);
					cache.RaiseExceptionHandling<PaymentInfo.refNbr>(paymentInfo, paymentInfo.Selected, new PXSetPropertyException(ex.Message, PXErrorLevel.RowWarning));
				}
				yield return paymentInfo;
			}
		}

		protected virtual IEnumerable<PaymentInfo> ProcessAPPaymentRecords(PXCache cache, PXSelectBase<APPaymentUpdate> query)
		{
			APPaymentUpdate last = null;
			foreach (PXResult<APPaymentUpdate, CADepositDetail, CADeposit, CashAccountDeposit, PaymentMethod> it in query.Select())
			{
				APPaymentUpdate payment = it;
				CADepositDetail detail = it;
				PaymentMethod pmDef = it;
				if (payment.DocType != APPaymentType.Refund && payment.DocType != APPaymentType.VoidRefund && payment.DocType != APDocType.CashReturn) continue;

				bool exist = false;
				if (last != null && last.DocType == payment.DocType && last.RefNbr == payment.RefNbr) continue; //Skip duplicates 
				last = payment;

				//Add filter for CashAccountDeposit.paymentMethodID according to priorities
				foreach (CADepositDetail iDet in this.Details.Select())
				{
					if (iDet.OrigDocType == payment.DocType && iDet.OrigRefNbr == payment.RefNbr
						&& iDet.OrigModule == GL.BatchModule.AP)
					{
						exist = true;
						break;
					}
				}
				if (exist) continue;

				PaymentInfo paymentInfo = Copy(payment, new PaymentInfo());
				try
				{
					cache.Insert(paymentInfo);
				}
				catch (PXException ex)
				{
					cache.SetStatus(paymentInfo, PXEntryStatus.Inserted);
					cache.RaiseExceptionHandling<PaymentInfo.refNbr>(paymentInfo, paymentInfo.Selected, new PXSetPropertyException(ex.Message, PXErrorLevel.RowWarning));
				}
				yield return paymentInfo;
			}
		}

		protected virtual IEnumerable<PaymentInfo> ProcesCAPaymentRecords(PXCache cache, PXSelectBase<CAAdjUpdate> query)
		{
			CAAdjUpdate last = null;
			foreach (PXResult<CAAdjUpdate, CADepositDetail, CADeposit, CashAccountDeposit> it in query.Select())
			{
				CAAdjUpdate payment = it;
				CADepositDetail detail = it;

				bool exist = false;
				if (last != null && last.AdjTranType == payment.AdjTranType && last.AdjRefNbr == payment.AdjRefNbr) continue; //Skip duplicates 
				last = payment;

				//Add filter for CashAccountDeposit.paymentMethodID according to priorities
				foreach (CADepositDetail iDet in this.Details.Select())
				{
					if (iDet.OrigDocType == payment.AdjTranType && iDet.OrigRefNbr == payment.AdjRefNbr
						&& iDet.OrigModule == GL.BatchModule.CA)
					{
						exist = true;
						break;
					}
				}
				if (exist) continue;

				PaymentInfo paymentInfo = Copy(payment, new PaymentInfo());
				try
				{
					cache.Insert(paymentInfo);
				}
				catch (PXException ex)
				{
					cache.SetStatus(paymentInfo, PXEntryStatus.Inserted);
					cache.RaiseExceptionHandling<PaymentInfo.refNbr>(paymentInfo, paymentInfo.Selected, new PXSetPropertyException(ex.Message, PXErrorLevel.RowWarning));
				}
				yield return paymentInfo;
			}
		}

		protected virtual PXSelectBase<ARPaymentUpdate> CreateARPaymentsQuery(PaymentFilter filter)
		{
			PXSelectBase<ARPaymentUpdate> paymentSelect = new PXSelectJoin<ARPaymentUpdate,
												LeftJoin<CADepositDetail, On<CADepositDetail.origDocType, Equal<ARPaymentUpdate.docType>,
													And<CADepositDetail.origRefNbr, Equal<ARPaymentUpdate.refNbr>,
													And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAR>,
													And<CADepositDetail.tranType, Equal<CATranType.cADeposit>>>>>,
												LeftJoin<CADeposit, On<CADeposit.tranType, Equal<CADepositDetail.tranType>,
													And<CADeposit.refNbr, Equal<CADepositDetail.refNbr>>>,
												InnerJoin<CashAccountDeposit, On<CashAccountDeposit.depositAcctID, Equal<ARPaymentUpdate.cashAccountID>,
												And<Where<CashAccountDeposit.paymentMethodID, Equal<ARPaymentUpdate.paymentMethodID>,
													Or<CashAccountDeposit.paymentMethodID, Equal<BQLConstants.EmptyString>>>>>,
												InnerJoin<PaymentMethod, On<PaymentMethod.paymentMethodID, Equal<ARPaymentUpdate.paymentMethodID>>>>>>,
												Where<CashAccountDeposit.cashAccountID, Equal<Current<CADeposit.cashAccountID>>,
												And<ARPaymentUpdate.released, Equal<boolTrue>,
												And<ARPaymentUpdate.curyOrigDocAmt, NotEqual<Zero>,
												And<ARPaymentUpdate.depositAsBatch, Equal<boolTrue>,
												And<ARPaymentUpdate.depositNbr, IsNull,
												And<Where<CADepositDetail.refNbr, IsNull, Or<CADeposit.voided, Equal<boolTrue>>>>>>>>>,
												OrderBy<Asc<ARPaymentUpdate.docType, Asc<ARPaymentUpdate.refNbr, Desc<CashAccountDeposit.paymentMethodID>>>>>(this);
			if (filter.CashAccountID.HasValue)
				paymentSelect.WhereAnd<Where<ARPaymentUpdate.cashAccountID, Equal<Current<PaymentFilter.cashAccountID>>>>();
			if (!String.IsNullOrEmpty(filter.PaymentMethodID))
				paymentSelect.WhereAnd<Where<ARPaymentUpdate.paymentMethodID, Equal<Current<PaymentFilter.paymentMethodID>>>>();

			if (filter.EndDate.HasValue)
				paymentSelect.WhereAnd<Where<ARPaymentUpdate.depositAfter, LessEqual<Current<PaymentFilter.endDate>>>>();
			if (filter.StartDate.HasValue)
				paymentSelect.WhereAnd<Where<ARPaymentUpdate.depositAfter, GreaterEqual<Current<PaymentFilter.startDate>>>>();
			return paymentSelect;
		}

		protected virtual PXSelectBase<APPaymentUpdate> CreateAPPaymentsQuery(PaymentFilter filter)
		{
			PXSelectBase<APPaymentUpdate> apPaymentSelect = new PXSelectJoin<APPaymentUpdate,
												LeftJoin<CADepositDetail, On<CADepositDetail.origDocType, Equal<APPaymentUpdate.docType>,
													And<CADepositDetail.origRefNbr, Equal<APPaymentUpdate.refNbr>,
													And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAP>,
													And<CADepositDetail.tranType, Equal<CATranType.cADeposit>>>>>,
												LeftJoin<CADeposit, On<CADeposit.tranType, Equal<CADepositDetail.tranType>,
													And<CADeposit.refNbr, Equal<CADepositDetail.refNbr>>>,
												InnerJoin<CashAccountDeposit, On<CashAccountDeposit.depositAcctID, Equal<APPaymentUpdate.cashAccountID>,
												And<Where<CashAccountDeposit.paymentMethodID, Equal<APPaymentUpdate.paymentMethodID>,
													Or<CashAccountDeposit.paymentMethodID, Equal<BQLConstants.EmptyString>>>>>,
												InnerJoin<PaymentMethod, On<PaymentMethod.paymentMethodID, Equal<APPaymentUpdate.paymentMethodID>>>>>>,
												Where<CashAccountDeposit.cashAccountID, Equal<Current<CADeposit.cashAccountID>>,
												And<APPaymentUpdate.docType, In3<APDocType.refund, APDocType.voidRefund, APDocType.cashReturn>,
												And<APPaymentUpdate.released, Equal<boolTrue>,
												And<APPaymentUpdate.docType, In3<APDocType.refund, APDocType.voidRefund, APDocType.cashReturn>,
												And<APPaymentUpdate.curyOrigDocAmt, NotEqual<Zero>,
												And<APPaymentUpdate.depositAsBatch, Equal<boolTrue>,
												And<APPaymentUpdate.depositNbr, IsNull,
												And<Where<CADepositDetail.refNbr, IsNull, Or<CADeposit.voided, Equal<boolTrue>>>>>>>>>>>,
												OrderBy<Asc<APPaymentUpdate.docType, Asc<APPaymentUpdate.refNbr, Desc<CashAccountDeposit.paymentMethodID>>>>>(this);
			if (filter.CashAccountID.HasValue)
				apPaymentSelect.WhereAnd<Where<APPaymentUpdate.cashAccountID, Equal<Current<PaymentFilter.cashAccountID>>>>();
			if (!String.IsNullOrEmpty(filter.PaymentMethodID))
				apPaymentSelect.WhereAnd<Where<APPaymentUpdate.paymentMethodID, Equal<Current<PaymentFilter.paymentMethodID>>>>();
			if (filter.EndDate.HasValue)
				apPaymentSelect.WhereAnd<Where<APPaymentUpdate.depositAfter, LessEqual<Current<PaymentFilter.endDate>>>>();
			if (filter.StartDate.HasValue)
				apPaymentSelect.WhereAnd<Where<APPaymentUpdate.depositAfter, GreaterEqual<Current<PaymentFilter.startDate>>>>();
			return apPaymentSelect;
		}

		protected virtual PXSelectBase<CAAdjUpdate> CreateCAPaymentsQuery(PaymentFilter filter)
		{
			PXSelectBase<CAAdjUpdate> CAAdjSelect = new PXSelectJoin<CAAdjUpdate,
								LeftJoin<CADepositDetail, On<CADepositDetail.origDocType, Equal<CAAdjUpdate.adjTranType>,
									And<CADepositDetail.origRefNbr, Equal<CAAdjUpdate.adjRefNbr>,
									And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleCA>,
									And<CADepositDetail.tranType, Equal<CATranType.cADeposit>>>>>,
								LeftJoin<CADeposit, On<CADeposit.tranType, Equal<CADepositDetail.tranType>,
									And<CADeposit.refNbr, Equal<CADepositDetail.refNbr>>>,
								InnerJoin<CashAccountDeposit, On<CashAccountDeposit.depositAcctID, Equal<CAAdjUpdate.cashAccountID>>>>>,
								Where<CashAccountDeposit.cashAccountID, Equal<Current<CADeposit.cashAccountID>>,
								And<CAAdjUpdate.adjTranType, Equal<CATranType.cAAdjustment>,
								And<CAAdjUpdate.released, Equal<boolTrue>,
								And<CAAdjUpdate.curyTranAmt, NotEqual<Zero>,
								And<CAAdjUpdate.depositAsBatch, Equal<boolTrue>,
								And<CAAdjUpdate.depositNbr, IsNull,
								And<Where<CADepositDetail.refNbr, IsNull, Or<CADeposit.voided, Equal<boolTrue>>>>>>>>>>,
								OrderBy<Asc<CAAdj.adjRefNbr, Desc<CashAccountDeposit.paymentMethodID>>>>(this);
			if (filter.CashAccountID.HasValue)
				CAAdjSelect.WhereAnd<Where<CAAdjUpdate.cashAccountID, Equal<Current<PaymentFilter.cashAccountID>>>>();
			if (filter.EndDate.HasValue)
				CAAdjSelect.WhereAnd<Where<CAAdjUpdate.depositAfter, LessEqual<Current<PaymentFilter.endDate>>>>();
			if (filter.StartDate.HasValue)
				CAAdjSelect.WhereAnd<Where<CAAdjUpdate.depositAfter, GreaterEqual<Current<PaymentFilter.startDate>>>>();
			return CAAdjSelect;
		}

		public virtual IEnumerable depositPayments()
		{
			foreach (PXResult<CADepositDetail, Light.ARPayment, CA.Light.BAccount, CA.Light.Location> it in PXSelectJoin<CADepositDetail,
							LeftJoin<Light.ARPayment, On<CADepositDetail.origDocType, Equal<Light.ARPayment.docType>,
								And<CADepositDetail.origRefNbr, Equal<Light.ARPayment.refNbr>,
								And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAR>>>>,
							InnerJoin<CA.Light.BAccount, On<CA.Light.BAccount.bAccountID, Equal<Light.ARPayment.customerID>>,
							InnerJoin<CA.Light.Location, On<CA.Light.Location.locationID, Equal<Light.ARPayment.customerLocationID>>>>>,
							Where<CADepositDetail.refNbr, Equal<Current<CADeposit.refNbr>>,
									And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAR>,
									And<CADepositDetail.tranType, Equal<Current<CADeposit.tranType>>>>>>.Select(this))
			{
				CADepositDetail detail = it;
				Light.ARPayment paymentAR = it;
				PaymentInfo pmInfo = new PaymentInfo();
				CA.Light.BAccount bAccount = it;
				CA.Light.Location location = it;
				if (string.IsNullOrEmpty(paymentAR.RefNbr) == false)
				{
					pmInfo = Copy(paymentAR, bAccount, location, pmInfo);
				}
				PXResult<CADepositDetail, PaymentInfo, CA.Light.BAccount, CA.Light.Location> result = new PXResult<CADepositDetail, PaymentInfo, CA.Light.BAccount, CA.Light.Location>(detail, pmInfo, bAccount, location);
				yield return result;
			}

			foreach (PXResult<CADepositDetail, Light.APPayment, CA.Light.BAccount, CA.Light.Location> it in PXSelectJoin<CADepositDetail,
							LeftJoin<Light.APPayment, On<CADepositDetail.origDocType, Equal<Light.APPayment.docType>,
								And<CADepositDetail.origRefNbr, Equal<Light.APPayment.refNbr>,
								And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAP>>>>,
							InnerJoin<CA.Light.BAccount, On<CA.Light.BAccount.bAccountID, Equal<Light.APPayment.vendorID>>,
							InnerJoin<CA.Light.Location, On<CA.Light.Location.locationID, Equal<Light.APPayment.vendorLocationID>>>>>,
							Where<CADepositDetail.refNbr, Equal<Current<CADeposit.refNbr>>,
								And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAP>,
								 And<CADepositDetail.tranType, Equal<Current<CADeposit.tranType>>>>>>.Select(this))
			{
				CADepositDetail detail = it;
				Light.APPayment paymentAP = it;
				PaymentInfo pmInfo = new PaymentInfo();
				CA.Light.BAccount bAccount = it;
				CA.Light.Location location = it;
				if (string.IsNullOrEmpty(paymentAP.RefNbr) == false)
				{
					pmInfo = Copy(paymentAP, bAccount, location, pmInfo);
				}
				PXResult<CADepositDetail, PaymentInfo, CA.Light.BAccount, CA.Light.Location> result = new PXResult<CADepositDetail, PaymentInfo, CA.Light.BAccount, CA.Light.Location>(detail, pmInfo, bAccount, location);
				yield return result;
			}

			foreach (PXResult<CADepositDetail, Light.CAAdj> it in PXSelectJoin<CADepositDetail,
							LeftJoin<Light.CAAdj, On<CADepositDetail.origDocType, Equal<Light.CAAdj.adjTranType>,
								And<CADepositDetail.origRefNbr, Equal<Light.CAAdj.adjRefNbr>,
								And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleCA>>>>>,
							Where<CADepositDetail.refNbr, Equal<Current<CADeposit.refNbr>>,
									And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleCA>,
									And<CADepositDetail.tranType, Equal<Current<CADeposit.tranType>>>>>>.Select(this))
			{
				CADepositDetail detail = it;
				Light.CAAdj caadj = it;
				PaymentInfo pmInfo = new PaymentInfo();
				if (string.IsNullOrEmpty(caadj.AdjRefNbr) == false)
				{
					pmInfo = Copy(caadj, pmInfo);
				}
				PXResult<CADepositDetail, PaymentInfo, CA.Light.BAccount, CA.Light.Location> result = new PXResult<CADepositDetail, PaymentInfo, CA.Light.BAccount, CA.Light.Location>(detail, pmInfo, null, null);
				yield return result;
			}
		}

		public override IEnumerable ExecuteSelect(string viewName, object[] parameters, object[] searches, string[] sortcolumns, bool[] descendings, PXFilterRow[] filters, ref int startRow, int maximumRows, ref int totalRows)
		{
			//Disable Currency Rate edit form for VoidDeposits
			if (viewName == "_CADeposit_CurrencyInfo_")
			{
				if (this.Views[viewName].IsReadOnly == false)
				{
					CADeposit doc = this.Document.Current;
					if (doc != null && doc.TranType == CATranType.CAVoidDeposit)
					{
						this.Views[viewName].IsReadOnly = true;
					}
				}
			}
			return base.ExecuteSelect(viewName, parameters, searches, sortcolumns, descendings, filters, ref startRow, maximumRows, ref totalRows);
		}
		#endregion

		#region Events

		#region CATran Envents
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Batch Number", Enabled = false)]
		[PXSelector(typeof(Search<Batch.batchNbr, Where<Batch.module, Equal<BatchModule.moduleCA>>>))]
		public virtual void CATran_BatchNbr_CacheAttached(PXCache sender)
		{
		}
		#endregion

		#region CADeposit Events
		protected virtual void CADeposit_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			CADeposit row = e.Row as CADeposit;
			if (row == null) return;
			bool isVoiding = (row.DocType == CATranType.CAVoidDeposit);

			bool released = (row.Released == true);
			if (this._IsVoidCheckInProgress == false)
			{
				this.Details.Cache.AllowInsert = false;
				this.Details.Cache.AllowUpdate = false;
				this.Details.Cache.AllowDelete = !released && !isVoiding;

				this.Charges.Cache.AllowInsert = !released && !isVoiding;
				this.Charges.Cache.AllowUpdate = !released && !isVoiding;
				this.Charges.Cache.AllowDelete = !released && !isVoiding;
			}

			PXUIFieldAttribute.SetEnabled(sender, row, false);
			PXUIFieldAttribute.SetEnabled<CADeposit.refNbr>(sender, row, true);
			PXUIFieldAttribute.SetEnabled<CADeposit.tranType>(sender, row, true);

			PXUIFieldAttribute.SetRequired<CADeposit.extRefNbr>(sender, casetup.Current.RequireExtRefNbr == true);

			sender.AllowUpdate = !released;
			sender.AllowDelete = !released;

			CashAccount cashaccount = (CashAccount)PXSelectorAttribute.Select<CADeposit.cashAccountID>(sender, row);
			bool requireControlTotal = (bool)casetup.Current.RequireControlTotal;
			bool clearEnabled = (row.Released != true) && (cashaccount != null) && (cashaccount.Reconcile == true);
			bool allowExtraCash = (row.ExtraCashAccountID != null);
			if (!released)
			{
				if (!isVoiding)
				{
					PXUIFieldAttribute.SetEnabled<CADeposit.hold>(sender, row, !released);
					bool hasDetails = this.Details.Any();
					PXUIFieldAttribute.SetEnabled<CADeposit.cashAccountID>(sender, row, !(row.CashAccountID.HasValue && hasDetails));
					PXUIFieldAttribute.SetEnabled<CADeposit.extRefNbr>(sender, row);
					PXUIFieldAttribute.SetEnabled<CADeposit.tranDate>(sender, row, !released);
					PXUIFieldAttribute.SetEnabled<CADeposit.finPeriodID>(sender, row);
					PXUIFieldAttribute.SetEnabled<CADeposit.tranDesc>(sender, row);
					PXUIFieldAttribute.SetEnabled<CADeposit.curyControlAmt>(sender, row, requireControlTotal);
					PXUIFieldAttribute.SetEnabled<CADeposit.cleared>(sender, row, clearEnabled);
					PXUIFieldAttribute.SetEnabled<CADeposit.clearDate>(sender, row, clearEnabled && (row.Cleared == true));
					PXUIFieldAttribute.SetEnabled<CADeposit.chargesSeparate>(sender, row);
					PXUIFieldAttribute.SetEnabled<CADeposit.extraCashAccountID>(sender, row);
					PXUIFieldAttribute.SetEnabled<CADeposit.curyExtraCashTotal>(sender, row, allowExtraCash);
				}
				else
				{
					PXUIFieldAttribute.SetEnabled<CADeposit.hold>(sender, row, !released);
					PXUIFieldAttribute.SetEnabled<CADeposit.tranDesc>(sender, row, !released);
					PXUIFieldAttribute.SetEnabled<CADeposit.curyControlAmt>(sender, row, !released);
				}

			}

			PXUIFieldAttribute.SetVisible<CADeposit.curyControlAmt>(sender, null, requireControlTotal);
			PXUIFieldAttribute.SetRequired<CADeposit.curyControlAmt>(sender, requireControlTotal);
		}

		protected virtual void CADeposit_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			var row = (CADeposit)e.Row;

			PXDefaultAttribute.SetPersistingCheck<CADeposit.extRefNbr>(sender, row, casetup.Current.RequireExtRefNbr == true ? PXPersistingCheck.NullOrBlank : PXPersistingCheck.Nothing);

			if(row?.CashAccountID == null)
			{
				throw new PXRowPersistingException(typeof(CADeposit.cashAccountID).Name, null, ErrorMessages.FieldIsEmpty);
			}

			if (row?.TranDate == null)
			{
				throw new PXRowPersistingException(typeof(CADeposit.tranDate).Name, null, ErrorMessages.FieldIsEmpty);
			}
		}

		protected virtual void CADeposit_RowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			CADeposit row = e.Row as CADeposit;
			if (row != null && this.filter.Current != null)
			{
				this.filter.Cache.SetValue<PaymentFilter.endDate>(this.filter.Current.EndDate, row.TranDate);
			}
		}

		protected virtual void CADeposit_TranDate_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CADeposit row = e.Row as CADeposit;
			if (row == null) return;

			filter.Cache.SetDefaultExt<PaymentFilter.startDate>(filter.Current);
			filter.Cache.SetDefaultExt<PaymentFilter.endDate>(filter.Current);
		}

		protected virtual void CADeposit_CashAccountID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CADeposit row = (CADeposit)e.Row;
			row.Cleared = false;
			row.ClearDate = null;
			if (cashAccount.Current == null || cashAccount.Current.CashAccountID != row.CashAccountID)
			{
				cashAccount.Current = (CashAccount)PXSelectorAttribute.Select<CADeposit.cashAccountID>(sender, row);
				this.AvailablePayments.Cache.Clear();
				this.paymentUpdate.Cache.Clear();
				this.paymentUpdateAP.Cache.Clear();
				this.paymentUpdateCA.Cache.Clear();
			}

			if (cashAccount.Current != null && cashAccount.Current.Reconcile != true)
			{
				row.Cleared = true;
				row.ClearDate = row.TranDate;
			}
		}

		protected virtual void CADeposit_ExtraCashAccountID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CADeposit row = (CADeposit)e.Row;
			if (row.ExtraCashAccountID == null)
			{
				sender.SetDefaultExt<CADeposit.curyExtraCashTotal>(row);
			}
		}

		protected virtual void CADeposit_RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			CADeposit row = (CADeposit)e.Row;
			if (row.Released == false)
			{
				if (!this.casetup.Current.RequireControlTotal == true)
				{
					if (row.CuryControlAmt != row.CuryTranAmt)
					{
						if (row.CuryTranAmt != null && row.CuryTranAmt != 0)
							sender.SetValueExt<CADeposit.curyControlAmt>(e.Row, row.CuryTranAmt);
						else
							sender.SetValueExt<CADeposit.curyControlAmt>(e.Row, 0m);
					}
				}

				if ((bool)row.Hold == false)
				{
					if (row.CuryControlAmt != row.CuryTranAmt)
					{
						sender.RaiseExceptionHandling<CADeposit.curyControlAmt>(e.Row, row.CuryControlAmt, new PXSetPropertyException(Messages.DocumentOutOfBalance));
					}
					else
					{
						sender.RaiseExceptionHandling<CADeposit.curyControlAmt>(e.Row, row.CuryControlAmt, null);
					}
				}
			}
		}

		protected virtual void CADeposit_RowDeleted(PXCache sender, PXRowDeletedEventArgs e)
		{
			CADeposit row = (CADeposit)e.Row;

			if (row == null) return;

			if (row.TranType == CATranType.CADeposit)
			{
				CCBatch ccBatchDoc = PXSelect<CCBatch, Where<CCBatch.depositType, Equal<Required<CCBatch.depositType>>,
							And<CCBatch.depositNbr, Equal<Required<CCBatch.depositNbr>>>>>.Select(this, row.TranType, row.RefNbr);
				if (ccBatchDoc?.BatchID != null)
				{
					ccBatchDoc.DepositType = null;
					ccBatchDoc.DepositNbr = null;
					ccBatchDoc.Status = CCBatchStatusCode.Processed;
					this.ccBatch.Update(ccBatchDoc);
				}
			}
		}

		protected virtual void CADeposit_ChargesSeparate_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			CADeposit row = (CADeposit)e.Row;
			sender.RaiseFieldUpdated<CADeposit.chargeMult>(e.Row, Decimal.MinusOne);
		}

		protected virtual void CADeposit_RefNbr_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (_IsVoidCheckInProgress)
			{
				e.Cancel = true;
			}
		}

		protected virtual void CADeposit_FinPeriodID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (_IsVoidCheckInProgress)
			{
				e.Cancel = true;
			}
		}

		protected virtual void CADeposit_TranID_CATran_BatchNbr_FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			if (e.Row == null || e.IsAltered)
			{
				string ViewName = null;
				PXCache cache = sender.Graph.Caches[typeof(CATran)];
				PXFieldState state = cache.GetStateExt<CATran.batchNbr>(null) as PXFieldState;
				if (state != null)
				{
					ViewName = state.ViewName;
				}

				e.ReturnState = PXFieldState.CreateInstance(e.ReturnState, null, false, false, 0, 0, null, null, null, null, null, null, PXErrorLevel.Undefined, false, true, true, PXUIVisibility.Visible, ViewName, null, null);
			}
		}
		#endregion

		#region CADeposit Detail events

		private bool _isMassDelete = false;
		private bool _IsVoidCheckInProgress = false;

		protected virtual void CADepositDetail_RowDeleted(PXCache sender, PXRowDeletedEventArgs e)
		{
			CADepositDetail row = (CADepositDetail)e.Row;
			if (row.DetailType == CADepositDetailType.CheckDeposit && row.OrigModule == GL.BatchModule.AR)
			{
				if (!String.IsNullOrEmpty(row.OrigDocType) && !String.IsNullOrEmpty(row.OrigRefNbr))
				{
					ARPaymentUpdate pmt = this.paymentUpdate.Select(row.OrigDocType, row.OrigRefNbr);

					if (pmt != null)
					{
						pmt.ClearDepositReference();
						this.paymentUpdate.Cache.Update(pmt);
					}
				}
			}

			if (row.DetailType == CADepositDetailType.CheckDeposit && row.OrigModule == GL.BatchModule.AP)
			{
				if (!String.IsNullOrEmpty(row.OrigDocType) && !String.IsNullOrEmpty(row.OrigRefNbr))
				{
					APPaymentUpdate pmt = this.paymentUpdateAP.Select(row.OrigDocType, row.OrigRefNbr);

					if (pmt != null)
					{
						pmt.ClearDepositReference();
						this.paymentUpdateAP.Cache.Update(pmt);
					}
				}
			}
			if (row.DetailType == CADepositDetailType.CheckDeposit && row.OrigModule == GL.BatchModule.CA)
			{
				if (!String.IsNullOrEmpty(row.OrigDocType) && !String.IsNullOrEmpty(row.OrigRefNbr))
				{
					CAAdjUpdate adj = this.paymentUpdateCA.Select(row.OrigDocType, row.OrigRefNbr);

					if (adj != null)
					{
						adj.ClearDepositReference();
						this.paymentUpdateCA.Cache.Update(adj);
					}
				}
			}
			if (this._IsVoidCheckInProgress == false)
			{
				if ((!this._isMassDelete) && (!String.IsNullOrEmpty(row.ChargeEntryTypeID)))
				{
					CADepositCharge charge = null;
					foreach (CADepositCharge it in this.Charges.Select())
					{
						if (row.ChargeEntryTypeID == it.EntryTypeID && row.CashAccountID == it.DepositAcctID
									&& row.PaymentMethodID == it.PaymentMethodID)
						{
							charge = it;
							break;
						}
					}

					if (charge != null)
					{
						CADepositCharge copy = (CADepositCharge)this.Charges.Cache.CreateCopy(charge);
						copy.CuryChargeableAmt -= row.CuryTranAmt;
						if (copy.CuryChargeableAmt == Decimal.Zero)
						{
							this.Charges.Delete(charge);
						}
						else
						{
							charge = this.Charges.Update(copy);
						}
					}
				}
			}
		}

		protected virtual void CADepositDetail_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			CADepositDetail row = (CADepositDetail)e.Row;
			if (string.IsNullOrEmpty(row.OrigDocType) || string.IsNullOrEmpty(row.OrigRefNbr)) return;

			if (row.DetailType == CADepositDetailType.CheckDeposit && (e.Operation & PXDBOperation.Command) == PXDBOperation.Insert)
			{
				if (row.OrigModule == GL.BatchModule.AR)
				{
					ARPaymentUpdate pmt = this.paymentUpdate.Select(row.OrigDocType, row.OrigRefNbr);
					CADeposit deposit = this.Document.Current;
					if (pmt != null)
					{
						pmt.SetReferenceTo(deposit);
						this.paymentUpdate.Cache.Update(pmt);
					}
				}

				if (row.OrigModule == GL.BatchModule.AP)
				{
					APPaymentUpdate pmt = this.paymentUpdateAP.Select(row.OrigDocType, row.OrigRefNbr);
					CADeposit deposit = this.Document.Current;
					if (pmt != null)
					{
						pmt.SetReferenceTo(deposit);
						this.paymentUpdateAP.Cache.Update(pmt);
					}
				}

				if (row.OrigModule == GL.BatchModule.CA)
				{
					CAAdjUpdate adj = this.paymentUpdateCA.Select(row.OrigDocType, row.OrigRefNbr);
					CADeposit deposit = this.Document.Current;
					if (adj != null)
					{
						adj.SetReferenceTo(deposit);
						this.paymentUpdateCA.Cache.Update(adj);
					}
				}
			}
		}

		protected virtual void CADepositDetail_RowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			CADepositDetail row = (CADepositDetail)e.Row;
			if (this._IsVoidCheckInProgress == false)
			{
				if (!String.IsNullOrEmpty(row.ChargeEntryTypeID))
				{
					CADepositCharge charge = null;
					foreach (CADepositCharge it in this.Charges.Select())
					{
						if (row.ChargeEntryTypeID == it.EntryTypeID && row.CashAccountID == it.DepositAcctID
									&& row.PaymentMethodID == it.PaymentMethodID)
						{
							charge = it;
							break;
						}
					}
					if (charge == null)
					{
						charge = new CADepositCharge();

						charge.EntryTypeID = row.ChargeEntryTypeID;
						charge.DepositAcctID = row.CashAccountID;
						charge.PaymentMethodID = row.PaymentMethodID;
						charge.CuryChargeableAmt = row.CuryTranAmt;
						charge = this.Charges.Insert(charge);
					}
					else
					{
						CADepositCharge copy = (CADepositCharge)this.Charges.Cache.CreateCopy(charge);
						copy.CuryChargeableAmt += row.CuryTranAmt;
						charge = this.Charges.Update(copy);
					}
				}
			}
		}

		protected virtual void CADepositDetail_RowUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			CADepositDetail row = (CADepositDetail)e.Row;
			CADepositDetail oldRow = (CADepositDetail)e.OldRow;
			if (this._IsVoidCheckInProgress == false)
			{
				if (row.ChargeEntryTypeID != oldRow.ChargeEntryTypeID)
				{
					CADepositCharge charge = null;
					CADepositCharge oldCharge = null;
					foreach (CADepositCharge it in this.Charges.Select())
					{
						if (row.ChargeEntryTypeID == it.EntryTypeID && row.CashAccountID == it.DepositAcctID
									&& row.PaymentMethodID == it.PaymentMethodID)
						{
							charge = it;
						}
						if (oldRow.ChargeEntryTypeID == it.EntryTypeID
							&& oldRow.CashAccountID == it.DepositAcctID
									&& oldRow.PaymentMethodID == it.PaymentMethodID)
						{
							oldCharge = it;
						}
					}
					if (charge == null)
					{
						charge = new CADepositCharge();
						charge.EntryTypeID = row.ChargeEntryTypeID;
						charge.DepositAcctID = row.CashAccountID;
						charge.PaymentMethodID = row.PaymentMethodID;
						charge.CuryChargeableAmt = row.CuryTranAmt;
						charge = this.Charges.Insert(charge);
					}
					else
					{
						charge.CuryChargeableAmt += row.CuryTranAmt;
						charge = this.Charges.Update(charge);
					}

					if (oldCharge != null)
					{
						oldCharge.CuryChargeableAmt -= row.CuryTranAmt;
						if (oldCharge.CuryChargeableAmt == Decimal.Zero)
						{
							this.Charges.Delete(oldCharge);
						}
						else
						{
							charge = this.Charges.Update(charge);
						}
					}
				}
			}
		}

		protected virtual void CADepositDetail_PaymentMethodID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}

		protected virtual void CADepositCharge_ChargeRate_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			CADepositCharge row = (CADepositCharge)e.Row;
			CADeposit doc = this.Document.Current;
			if (doc != null && doc.CashAccountID != null)
			{
				if (row.DepositAcctID != null)
				{
					CashAccountDeposit setting = PXSelect<CashAccountDeposit, Where<CashAccountDeposit.cashAccountID, Equal<Required<CashAccountDeposit.cashAccountID>>,
														   And<CashAccountDeposit.depositAcctID, Equal<Required<CashAccountDeposit.depositAcctID>>,
														   And<CashAccountDeposit.paymentMethodID, Equal<Required<CashAccountDeposit.paymentMethodID>>>>>>.Select(this, doc.CashAccountID, row.DepositAcctID, row.PaymentMethodID);
					if (setting != null)
					{
						e.NewValue = setting.ChargeRate;
						e.Cancel = true;
					}
				}
			}
		}

		protected virtual void CADepositCharge_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			CADepositCharge item = e.Row as CADepositCharge;

			if (item == null)
			{
				return;
			}

			string errorPaymentMethodID = PXUIFieldAttribute.GetError<CADepositCharge.paymentMethodID>(sender, item);
			string errorEntryTypeID = PXUIFieldAttribute.GetError<CADepositCharge.entryTypeID>(sender, item);

			if (!string.IsNullOrEmpty(errorPaymentMethodID))
			{
				sender.RaiseExceptionHandling<CADepositCharge.paymentMethodID>(item, item.PaymentMethodID, new PXSetPropertyException(errorPaymentMethodID, PXErrorLevel.Error));
			}

			if (!string.IsNullOrEmpty(errorEntryTypeID))
			{
				sender.RaiseExceptionHandling<CADepositCharge.entryTypeID>(item, item.EntryTypeID, new PXSetPropertyException(errorEntryTypeID, PXErrorLevel.Error));
			}
		}
		#endregion

		#region PaymentInfo events
		protected virtual void PaymentInfo_RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			e.Cancel = true;
		}

		protected virtual void PaymentInfo_BAccountID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}

		protected virtual void PaymentInfo_LocationID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}

		protected virtual void PaymentInfo_PMInstanceID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}

		protected virtual void PaymentInfo_CashAccountID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}

		protected virtual void PaymentInfo_CashSubID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}
		protected virtual void PaymentInfo_PaymentMethodID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}

		protected virtual void PaymentInfo_CuryID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.Cancel = true;
		}
		#endregion

		#region PaymentUpdate events
		protected virtual void ARPaymentUpdate_RowSelecting(PXCache sender, PXRowSelectingEventArgs e)
		{
			ARPaymentUpdate pmt = (ARPaymentUpdate)e.Row;

			if (pmt != null)
			{
				this.paymentUpdate.Cache.Hold(pmt);
			}
		}

		protected virtual void APPaymentUpdate_RowSelecting(PXCache sender, PXRowSelectingEventArgs e)
		{
			APPaymentUpdate pmt = (APPaymentUpdate)e.Row;

			if (pmt != null)
			{
				this.paymentUpdateAP.Cache.Hold(pmt);
			}
		}

		protected virtual void CAAdjUpdate_RowSelecting(PXCache sender, PXRowSelectingEventArgs e)
		{
			CAAdjUpdate pmt = (CAAdjUpdate)e.Row;

			if (pmt != null)
			{
				this.paymentUpdateCA.Cache.Hold(pmt);
			}
		}
		#endregion

		#region PaymentFilterEvents
		protected virtual void PaymentFilter_StartDate_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			if (Document.Current != null && Document.Current.TranDate.HasValue)
				e.NewValue = Document.Current.TranDate.Value.AddDays(-7);
		}
		#endregion

		#region CA.Light.BAccount Events
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Customer/Vendor", Visibility = PXUIVisibility.Visible)]
		protected virtual void _(Events.CacheAttached<CA.Light.BAccount.acctCD> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Account Name", Visibility = PXUIVisibility.Visible)]
		protected virtual void _(Events.CacheAttached<CA.Light.BAccount.acctName> e) { }
		#endregion

		#region CA.Light.Location Events
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBString(InputMask = "", IsUnicode = true)]
		[PXUIField(DisplayName = CR.Messages.Location, Visibility = PXUIVisibility.Visible)]
		protected virtual void _(Events.CacheAttached<CA.Light.Location.locationCD> e) { }
		#endregion
		#endregion

		#region Methods
		public virtual PaymentInfo Copy(ARPaymentUpdate source, PaymentInfo destination)
		{
			destination.Module = GL.BatchModule.AR;
			destination.DocType = source.DocType;
			destination.RefNbr = source.RefNbr;
			destination.BAccountID = source.CustomerID;
			destination.BAccountCD = source.CustomerCD;
			destination.BAccountName = source.CustomerAcctName;
			destination.LocationID = source.CustomerLocationID;
			destination.LocationCD = source.CustomerLocationCD;
			destination.ExtRefNbr = source.ExtRefNbr;
			destination.Status = source.Status;
			destination.PaymentMethodID = source.PaymentMethodID;
			destination.CuryID = source.CuryID;
			destination.CuryInfoID = source.CuryInfoID;
			destination.CuryGrossPaymentAmount = source.CuryOrigDocAmt;
			destination.GrossPaymentAmount = source.OrigDocAmt;
			destination.CuryOrigDocAmt = source.CuryOrigDocAmt - source.CuryChargeAmt;
			destination.OrigDocAmt = source.OrigDocAmt - source.ChargeAmt;
			destination.CuryChargeTotal = source.CuryChargeAmt;
			destination.ChargeTotal = source.ChargeAmt;
			destination.DocDate = source.DocDate;
			destination.DepositAfter = source.DepositAfter;
			destination.CashAccountID = source.CashAccountID;
			destination.DrCr = ARPaymentType.DrCr(source.DocType);
			destination.PMInstanceID = source.PMInstanceID;
			return destination;
		}

		public virtual PaymentInfo Copy(Light.ARPayment source, CA.Light.BAccount bAccount, CA.Light.Location location, PaymentInfo destination)
		{
			destination.Module = GL.BatchModule.AR;
			destination.DocType = source.DocType;
			destination.RefNbr = source.RefNbr;
			destination.BAccountID = source.CustomerID;
			destination.BAccountCD = bAccount.AcctCD;
			destination.BAccountName = bAccount.AcctName;
			destination.LocationID = source.CustomerLocationID;
			destination.LocationCD = location.LocationCD;
			destination.ExtRefNbr = source.ExtRefNbr;
			destination.Status = source.Status;
			destination.PaymentMethodID = source.PaymentMethodID;
			destination.CuryID = source.CuryID;
			destination.CuryInfoID = source.CuryInfoID;
			destination.CuryGrossPaymentAmount = source.CuryOrigDocAmt;
			destination.GrossPaymentAmount = source.OrigDocAmt;
			destination.CuryOrigDocAmt = source.CuryOrigDocAmt - source.CuryChargeAmt;
			destination.OrigDocAmt = source.OrigDocAmt - source.ChargeAmt;
			destination.CuryChargeTotal = source.CuryChargeAmt;
			destination.ChargeTotal = source.ChargeAmt;
			destination.DocDate = source.DocDate;
			destination.DepositAfter = source.DepositAfter;
			destination.CashAccountID = source.CashAccountID;
			destination.DrCr = ARPaymentType.DrCr(source.DocType);
			destination.PMInstanceID = source.PMInstanceID;
			return destination;
		}

		public virtual PaymentInfo Copy(APPaymentUpdate source, PaymentInfo destination)
		{
			destination.Module = GL.BatchModule.AP;
			destination.DocType = source.DocType;
			destination.RefNbr = source.RefNbr;
			destination.BAccountID = source.VendorID;
			destination.BAccountCD = source.VendorCD;
			destination.BAccountName = source.VendorAcctName;
			destination.LocationID = source.VendorLocationID;
			destination.LocationCD = source.VendorLocationCD;
			destination.ExtRefNbr = source.ExtRefNbr;
			destination.Status = source.Status;
			destination.PaymentMethodID = source.PaymentMethodID;
			destination.CuryID = source.CuryID;
			destination.CuryInfoID = source.CuryInfoID;
			destination.CuryOrigDocAmt = source.CuryOrigDocAmt;
			destination.OrigDocAmt = source.OrigDocAmt;
			destination.DocDate = source.DocDate;
			destination.DepositAfter = source.DepositAfter;
			destination.CashAccountID = source.CashAccountID;
			destination.DrCr = APPaymentType.DrCr(source.DocType);
			destination.PMInstanceID = null;
			return destination;
		}

		public virtual PaymentInfo Copy(Light.APPayment source, CA.Light.BAccount bAccount, CA.Light.Location location, PaymentInfo destination)
		{
			destination.Module = GL.BatchModule.AP;
			destination.DocType = source.DocType;
			destination.RefNbr = source.RefNbr;
			destination.BAccountID = source.VendorID;
			destination.BAccountCD = bAccount.AcctCD;
			destination.BAccountName = bAccount.AcctName;
			destination.LocationID = source.VendorLocationID;
			destination.LocationCD = location.LocationCD;
			destination.ExtRefNbr = source.ExtRefNbr;
			destination.Status = source.Status;
			destination.PaymentMethodID = source.PaymentMethodID;
			destination.CuryID = source.CuryID;
			destination.CuryInfoID = source.CuryInfoID;
			destination.CuryOrigDocAmt = source.CuryOrigDocAmt;
			destination.OrigDocAmt = source.OrigDocAmt;
			destination.DocDate = source.DocDate;
			destination.DepositAfter = source.DepositAfter;
			destination.CashAccountID = source.CashAccountID;
			destination.DrCr = APPaymentType.DrCr(source.DocType);
			destination.PMInstanceID = null;
			return destination;
		}
		
		public virtual PaymentInfo Copy(Light.CAAdj source, PaymentInfo destination)
		{
			destination.Module = GL.BatchModule.CA;
			destination.DocType = source.AdjTranType;
			destination.RefNbr = source.AdjRefNbr;
			destination.ExtRefNbr = source.ExtRefNbr;
			destination.Status = ConvertCAStatusToDepositStatus(source.Status);
			destination.CuryID = source.CuryID;
			destination.CuryInfoID = source.CuryInfoID;
			destination.CuryGrossPaymentAmount = source.CuryTranAmt;
			destination.GrossPaymentAmount = source.TranAmt;
			destination.CuryOrigDocAmt = source.CuryTranAmt;
			destination.OrigDocAmt = source.TranAmt;
			destination.DocDate = source.TranDate;
			destination.DepositAfter = source.DepositAfter;
			destination.CashAccountID = source.CashAccountID;
			destination.DrCr = source.DrCr;
			return destination;
		}

		protected virtual string ConvertCAStatusToDepositStatus(string status)
		{
			switch (status)
			{
				case (CATransferStatus.Released):
					return CADepositDetailsStatus.Released;
				case (CATransferStatus.Rejected):
					return CADepositDetailsStatus.Rejected;
				default: return status;
			}
		}
		public virtual int AddPaymentInfoBatch(IEnumerable<PaymentInfo> payments)
		{
			var addedPaymentsCount = 0;
			var existingDetails = DepositPayments.Select();
			HashSet<string> existingDetailsHash = new HashSet<string>();
			foreach (CADepositDetail detail in existingDetails)
			{
				existingDetailsHash.Add(detail.OrigModule + detail.OrigDocType + detail.OrigRefNbr);
			}
			foreach (PaymentInfo payment in payments)
			{
				CashAccountDeposit settings = GetCashAccountDepositSettings(payment);

				if (settings == null)
				{
					continue;
				}
				if (!existingDetailsHash.Contains(payment.Module + payment.DocType + payment.RefNbr))
				{
					try
					{ 
						AddPaymentInfo(payment, settings, true);
						addedPaymentsCount++;
					}
					catch (PXException ex)
					{
						ThrowWithoutRollback(ex);
					}
				}
			}
			return addedPaymentsCount;
		}

		protected virtual CashAccountDeposit GetCashAccountDepositSettings(PaymentInfo payment)
		{
			CashAccountDeposit settings = null;
			if (payment.Module == GL.BatchModule.AP || payment.Module == GL.BatchModule.AR)
			{
				settings = PXSelect<CashAccountDeposit,
							Where<CashAccountDeposit.cashAccountID, Equal<Current<CADeposit.cashAccountID>>,
								And<CashAccountDeposit.depositAcctID, Equal<Required<CashAccountDeposit.depositAcctID>>,
								And<Where<CashAccountDeposit.paymentMethodID, Equal<BQLConstants.EmptyString>,
									   Or<CashAccountDeposit.paymentMethodID, Equal<Required<CashAccountDeposit.paymentMethodID>>>>>>>,
							OrderBy<Desc<CashAccountDeposit.paymentMethodID>>>.Select(this, payment.CashAccountID, payment.PaymentMethodID);
			}
			else if (payment.Module == GL.BatchModule.CA)
			{
				settings = PXSelect<CashAccountDeposit,
										Where<CashAccountDeposit.cashAccountID, Equal<Current<CADeposit.cashAccountID>>,
										  And<CashAccountDeposit.depositAcctID, Equal<Required<CashAccountDeposit.depositAcctID>>,
										  And<CashAccountDeposit.paymentMethodID, Equal<BQLConstants.EmptyString>>>>,
										OrderBy<Desc<CashAccountDeposit.paymentMethodID>>>.Select(this, payment.CashAccountID);

				if (settings == null)
				{
					settings = new CashAccountDeposit();
					settings.CashAccountID = DocumentCurrent.Current.CashAccountID;
				}
			}

			return settings;
		}


		public virtual CADepositDetail AddPaymentInfo(PaymentInfo aPayment, CashAccountDeposit settings, bool skipCheck)
		{
			if (!skipCheck)
			{
				foreach (CADepositDetail iDel in this.DepositPayments.Select())
				{
					if (iDel.OrigDocType == aPayment.DocType && iDel.OrigRefNbr == aPayment.RefNbr)
					{
						return iDel;
					}
				}
			}

			CADepositDetail detail = new CADepositDetail();
			Copy(detail, aPayment);
			Copy(detail, settings);
			detail = this.Details.Insert(detail);
			return detail;
		}

		protected void Copy(CADepositDetail aDest, PaymentInfo aPayment)
		{
			aDest.OrigModule = aPayment.Module;
			aDest.OrigDocType = aPayment.DocType;
			aDest.OrigRefNbr = aPayment.RefNbr;
			aDest.OrigCuryID = aPayment.CuryID;
			aDest.OrigCuryInfoID = aPayment.CuryInfoID;
			aDest.OrigDrCr = aPayment.DrCr;
			aDest.CuryOrigAmt = aPayment.CuryOrigDocAmt;
			aDest.OrigAmt = aPayment.OrigDocAmt;
			aDest.CashAccountID = aPayment.CashAccountID;
			aDest.CuryTranAmt = aDest.CuryOrigAmtSigned; //Check Later - for the case when currencies are different
			aDest.TranAmt = aDest.OrigAmtSigned;
		}
		protected static void Copy(CADepositDetail aDest, CashAccountDeposit aSettings)
		{
			aDest.ChargeEntryTypeID = aSettings.ChargeEntryTypeID;
			aDest.PaymentMethodID = aSettings.PaymentMethodID;
		}

		protected virtual void ParentFieldUpdated(PXCache sender, PXRowUpdatedEventArgs e)
		{
			if (!sender.ObjectsEqual<CADeposit.tranDate, CADeposit.finPeriodID, CADeposit.curyID>(e.Row, e.OldRow))
			{
				foreach (CADepositDetail tran in this.Details.Select())
				{
					this.Details.Cache.MarkUpdated(tran);
				}
				foreach (CADepositCharge tran in this.Charges.Select())
				{
					this.Charges.Cache.MarkUpdated(tran);
				}
			}

		}

		public override void Persist()
		{
			base.Persist();
		}

		#endregion

		#region Release & Voiding
		/// <summary>
		/// Releases CADeposit and optionally posts it dependong on <see cref="CASetup.AutoPostOption" />.
		/// </summary>
		/// <param name="doc">Deposit to release.</param>
		/// <param name="externalPostList">List of Batches to post. 
		/// If this parameter is not null batches will not be posted. 
		/// These batches will be included to the list instead. </param>
		public static void ReleaseDoc(CADeposit doc, List<Batch> externalPostList = null)
		{
			bool skipPosting = externalPostList != null;

			CAReleaseProcess rg = PXGraph.CreateInstance<CAReleaseProcess>();
			JournalEntry je = PXGraph.CreateInstance<JournalEntry>();
			List<Batch> batches = new List<Batch>();
			rg.Clear();
			rg.ReleaseDeposit(je, ref batches, doc);

			UpdateCCBatch(doc);

			if (rg.AutoPost)
			{
				if (!skipPosting)
				{
					PostGraph pg = PXGraph.CreateInstance<PostGraph>();
					List<int> batchbind = new List<int>();

					for (int i = batchbind.Count; i < batches.Count; i++)
					{
						batchbind.Add(i);
					}

					for (int i = 0; i < batches.Count; i++)
					{
						Batch batch = batches[i];
						try
						{
							pg.Clear();
							pg.TimeStamp = batch.tstamp;
							pg.PostBatchProc(batch);

						}
						catch (Exception e)
						{
							throw new PX.Objects.Common.PXMassProcessException(batchbind[i], e);
						}
					}
				}
				else
				{
					foreach (Batch batch in batches)
					{
						externalPostList.Add(batch);
					}
				}
			}

		}

		public virtual void VoidDepositProc(CADeposit doc)
		{
			if (doc.Released == false) throw new PXException(Messages.NotVoidedUnreleased);
			PXResult<CADeposit, CurrencyInfo> orig = (PXResult<CADeposit, CurrencyInfo>)PXSelectReadonly2<CADeposit, InnerJoin<CurrencyInfo, On<CurrencyInfo.curyInfoID, Equal<CADeposit.curyInfoID>>>,
									Where<CADeposit.tranType, Equal<Required<CADeposit.tranType>>,
									And<CADeposit.refNbr, Equal<Required<CADeposit.refNbr>>>>>.Select(this, doc.DocType, doc.RefNbr);

			this.Clear();
			this.Details.Cache.AllowUpdate = true;
			this.Details.Cache.AllowInsert = true;
			this.Details.Cache.AllowDelete = true;

			this.Charges.Cache.AllowInsert = true;
			this.Charges.Cache.AllowUpdate = true;
			this.Charges.Cache.AllowDelete = true;

			CADeposit newdoc = (CADeposit)this.Document.Cache.CreateCopy((CADeposit)orig);
			newdoc.NoteID = null;
			newdoc.TranType = CATranType.CAVoidDeposit;
			newdoc.TranID = null;
			newdoc.CashTranID = null;
			newdoc.ChargeTranID = null;
			newdoc.CuryInfoID = null;
			newdoc.Released = false;
			newdoc.Hold = true;
			newdoc.ClearDate = null;
			newdoc.Cleared = false;
			newdoc.LineCntr = 0;
			newdoc.DrCr = doc.DrCr == CADrCr.CADebit ? CADrCr.CACredit : CADrCr.CADebit;
			CurrencyInfo newInfo = GetExtension<MultiCurrency>().CloneCurrencyInfo(orig);						
			newdoc.CuryInfoID = newInfo.CuryInfoID;
			newdoc.CuryDetailTotal = Decimal.Zero;
			newdoc.CuryChargeTotal = Decimal.Zero;
			newdoc.CuryTranAmt = Decimal.Zero;
			if (newdoc.ExtraCashAccountID != null && newdoc.ExtraCashAccountID == newdoc.CashAccountID)
			{
				newdoc.ExtraCashAccountID = null;
			}
			newdoc = this.Document.Insert(newdoc);

			this.Document.Current = newdoc;
			foreach (PXResult<CADepositDetail, ARPayment, APPayment> iDet in PXSelectReadonly2<CADepositDetail, LeftJoin<ARPayment, On<ARPayment.docType, Equal<CADepositDetail.origDocType>,
																And<ARPayment.refNbr, Equal<CADepositDetail.origRefNbr>,
																And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAR>>>>,
															LeftJoin<APPayment, On<APPayment.docType, Equal<CADepositDetail.origDocType>,
																And<APPayment.refNbr, Equal<CADepositDetail.origRefNbr>,
																And<CADepositDetail.origModule, Equal<GL.BatchModule.moduleAP>>>>>>,
																Where<CADepositDetail.tranType, Equal<Required<CADepositDetail.tranType>>,
																	And<CADepositDetail.refNbr, Equal<Required<CADepositDetail.refNbr>>>>,
															OrderBy<
																Asc<Switch<Case<Where<ARPayment.docType, Equal<ARDocType.voidPayment>>, int0>, int1>,
																Asc<Switch<Case<Where<APPayment.docType, Equal<APDocType.voidCheck>>, int0>, int1>,
																Asc<CADepositDetail.tranType, Asc<CADepositDetail.refNbr, Asc<CADepositDetail.lineNbr>>>>>>>.Select(this, doc.DocType, doc.RefNbr))
			{
				CADepositDetail detail = iDet;
				ARPayment pmt = iDet;
				APPayment pmtAP = iDet;
				if (!String.IsNullOrEmpty(pmt.RefNbr) && pmt.Voided == true)
				{
					var voidingEntry = CADepositDetail_OrigModuleDocTypeRefNbr.SelectSingle(CATranType.CADeposit, doc.RefNbr, BatchModule.AR, ARPaymentType.GetVoidingARDocType(pmt.DocType), pmt.RefNbr);
					if (voidingEntry?.CashAccountID != pmt.CashAccountID)
						continue; //Skip paymnets, which are already voided
				}
				if (!String.IsNullOrEmpty(pmtAP.RefNbr) && pmtAP.Voided == true)
				{
					var voidingEntry = CADepositDetail_OrigModuleDocTypeRefNbr.SelectSingle(CATranType.CADeposit, doc.RefNbr, BatchModule.AP, APPaymentType.GetVoidingAPDocType(pmtAP.DocType), pmtAP.RefNbr);
					if (voidingEntry?.CashAccountID != pmtAP.CashAccountID)
						continue; //Skip paymnets, which are already voided
				}

				CADepositDetail newDetail = (CADepositDetail)this.Details.Cache.CreateCopy(detail);
				newDetail.TranType = newdoc.TranType;
				newDetail.DetailType = detail.DetailType == CADepositDetailType.CheckDeposit ? CADepositDetailType.VoidCheckDeposit :
										(detail.DetailType == CADepositDetailType.CashDeposit ? CADepositDetailType.VoidCashDeposit : string.Empty);
				if (string.IsNullOrEmpty(newDetail.DetailType))
					throw new PXException(Messages.UnknownDetailType, detail.DetailType);
				newDetail.DrCr = (detail.DrCr == CADrCr.CADebit ? CADrCr.CACredit : CADrCr.CADebit);
				newDetail.CuryInfoID = newInfo.CuryInfoID;
				newDetail.TranID = null;
				newDetail = this.Details.Insert(newDetail);
			}

			foreach (CADepositCharge iCharge in PXSelectReadonly<CADepositCharge, Where<CADepositCharge.tranType, Equal<Required<CADepositCharge.tranType>>,
																And<CADepositCharge.refNbr, Equal<Required<CADepositCharge.refNbr>>>>>.Select(this, doc.DocType, doc.RefNbr))
			{
				CADepositCharge newCharge = (CADepositCharge)this.Charges.Cache.CreateCopy(iCharge);
				newCharge.TranType = newdoc.TranType;
				newCharge.DrCr = (iCharge.DrCr == CADrCr.CADebit ? CADrCr.CACredit : CADrCr.CADebit);
				newCharge.CuryInfoID = newInfo.CuryInfoID;
				newCharge = this.Charges.Insert(newCharge);
			}

			this.Document.View.RequestRefresh();

		}

		private static void UpdateCCBatch(CADeposit doc)
		{
			switch (doc?.TranType)
			{
				case CATranType.CADeposit:
					{
						var graph = CreateInstance<CADepositEntry>();
						graph.Document.Current = doc;
						foreach (CCBatch ccBatch in graph.ccBatch.Select())
						{
							ccBatch.Status = CCBatchStatusCode.Deposited;
							graph.ccBatch.Update(ccBatch);
						}
						graph.Save.Press();
						break;
					}
				case CATranType.CAVoidDeposit:
					{
						var graph = CreateInstance<CADepositEntry>();
						var origDoc = CADeposit.PK.Find(graph, CATranType.CADeposit, doc.RefNbr);
						graph.Document.Current = origDoc;
						foreach (CCBatch ccBatch in graph.ccBatch.Select())
						{
							ccBatch.Status = CCBatchStatusCode.Processed;
							ccBatch.DepositType = null;
							ccBatch.DepositNbr = null;
							graph.ccBatch.Update(ccBatch);
						}
						graph.Save.Press();
						break;
					}
			}
		}
		#endregion
	}
}
