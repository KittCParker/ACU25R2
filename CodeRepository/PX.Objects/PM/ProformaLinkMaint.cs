using System;
using System.Collections;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CA;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PM.DAC;
using PX.Objects.PO;

using PMOffsetAccountGroup = PX.Objects.PM.PostGraphExt.OffsetPMAccountGroup;

namespace PX.Objects.PM
{
	public class ProformaLinkMaint : PXGraph<ProformaLinkMaint>
	{
		#region DAC Attributes Override

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Pro Forma Invoice Ref. Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<PMProforma.refNbr> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Pro Forma Invoice Line Nbr.")]
		protected virtual void _(Events.CacheAttached<PMProformaLine.lineNbr> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Pro Forma Invoice Line Nbr.")]
		protected virtual void _(Events.CacheAttached<PMTran.proformaLineNbr> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Orig. Source")]
		protected virtual void _(Events.CacheAttached<PMTran.tranType> _) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Orig. Doc. Nbr.")]
		protected virtual void _(Events.CacheAttached<PMTran.origRefNbr> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Orig. Doc. Line Nbr.")]
		protected virtual void _(Events.CacheAttached<PMTran.origLineNbr> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Vendor")]
		protected virtual void _(Events.CacheAttached<PMTran.bAccountID> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Financial Period")]
		protected virtual void _(Events.CacheAttached<PMTran.finPeriodID> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(Search<PMRegister.refNbr>))]
		protected virtual void _(Events.CacheAttached<PMTran.refNbr> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Account Group", Visible = false)]
		protected virtual void _(Events.CacheAttached<PMTran.accountGroupID> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Quantity", Visible = false)]
		protected virtual void _(Events.CacheAttached<PMTran.qty> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Billable Quantity", Visible = false)]
		protected virtual void _(Events.CacheAttached<PMTran.billableQty> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Unit Rate", Visible = false)]
		protected virtual void _(Events.CacheAttached<PMTran.tranCuryUnitRate> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Billable", Visible = false)]
		protected virtual void _(Events.CacheAttached<PMTran.billable> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Branch", Visible = false)]
		protected virtual void _(Events.CacheAttached<PMTran.branchID> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "UOM", Visible = false)]
		protected virtual void _(Events.CacheAttached<PMTran.uOM> e) {}

		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		protected virtual void _(Events.CacheAttached<PMCostCode.isProjectOverride> e) {}

		#endregion

		public PXFilter<ProformaLinkFilter> Filter;
		public PXCancel<ProformaLinkFilter> Cancel;
		public PXSave<ProformaLinkFilter> Save;

		[PXViewName(Messages.Transaction)]
		public SelectFrom<PMTran>
			.LeftJoin<PMRegister>
				.On<
					PMRegister.module.IsEqual<PMTran.tranType>
					.And<PMRegister.refNbr.IsEqual<PMTran.refNbr>>>
			.LeftJoin<APRegister>
				.On<
					APRegister.docType.IsEqual<PMTran.origTranType>
					.And<APRegister.refNbr.IsEqual<PMTran.origRefNbr>>
					.And<APRegister.batchNbr.IsEqual<PMTran.batchNbr>>>
			.LeftJoin<PMAccountGroup>
				.On<PMAccountGroup.groupID.IsEqual<PMTran.accountGroupID>>
			.LeftJoin<PMOffsetAccountGroup>
				.On<PMOffsetAccountGroup.groupID.IsEqual<PMTran.offsetAccountGroupID>>
			.Where<
				PMTran.proformaRefNbr.IsEqual<ProformaLinkFilter.refNbr.FromCurrent>
				.And<Brackets<
					PMAccountGroup.type.IsEqual<AccountType.expense>
					.Or<PMOffsetAccountGroup.type.IsEqual<AccountType.expense>>>>
				.And<Brackets<
					PMTran.tranType.IsNotEqual<BatchModule.moduleAP>
					.Or<APRegister.refNbr.IsNotNull>>>
				.And<Brackets<
					ProformaLinkFilter.lineNbr.FromCurrent.IsNull
					.Or<PMTran.proformaLineNbr.IsEqual<ProformaLinkFilter.lineNbr.FromCurrent>>>>
				.And<Brackets<
					ProformaLinkFilter.module.FromCurrent.IsEqual<PMTranModules.allModules>
					.Or<PMTran.tranType.IsEqual<ProformaLinkFilter.module.FromCurrent>>>>>
			.OrderBy<PMTran.proformaLineNbr.Asc>
			.View
			Transactions;

		public PXFilter<TranFilter> AvailableTransactionsFilter;

		public PXSetupOptional<PMProforma, Where<PMProforma.refNbr, Equal<Current<ProformaLinkFilter.refNbr>>,
			And<PMProforma.corrected, NotEqual<True>>>> Proforma;

		[PXHidden]
		[PXFilterable]
		[PXCopyPasteHiddenView]
		public SelectFrom<PMTran>
			.LeftJoin<PMRegister>
				.On<
					PMRegister.module.IsEqual<PMTran.tranType>
					.And<PMRegister.refNbr.IsEqual<PMTran.refNbr>>>
			.LeftJoin<APRegister>
				.On<
					APRegister.docType.IsEqual<PMTran.origTranType>
					.And<APRegister.refNbr.IsEqual<PMTran.origRefNbr>>
					.And<APRegister.batchNbr.IsEqual<PMTran.batchNbr>>>
			.LeftJoin<PMAccountGroup>
				.On<PMAccountGroup.groupID.IsEqual<PMTran.accountGroupID>>
			.LeftJoin<PMOffsetAccountGroup>
				.On<PMOffsetAccountGroup.groupID.IsEqual<PMTran.offsetAccountGroupID>>
			.Where<
				PMTran.proformaRefNbr.IsNull
				.And<Brackets<
					PMAccountGroup.type.IsEqual<AccountType.expense>
					.Or<PMOffsetAccountGroup.type.IsEqual<AccountType.expense>>>>
				.And<PMTran.projectID.IsEqual<ProformaLinkFilter.projectID.FromCurrent>>
				.And<Brackets<
					PMTran.tranType.IsNotEqual<BatchModule.moduleAP>
					.Or<APRegister.refNbr.IsNotNull>>>
				.And<Brackets<
					TranFilter.projectTaskID.FromCurrent.IsNull
					.Or<PMTran.taskID.IsEqual<TranFilter.projectTaskID.FromCurrent>>>>
				.And<Brackets<
					TranFilter.costCodeID.FromCurrent.IsNull
					.Or<PMTran.costCodeID.IsEqual<TranFilter.costCodeID.FromCurrent>>>>
				.And<Brackets<
					TranFilter.vendorID.FromCurrent.IsNull
					.Or<PMTran.bAccountID.IsEqual<TranFilter.vendorID.FromCurrent>>>>
				.And<Brackets<
					TranFilter.module.FromCurrent.IsEqual<PMTranModules.allModules>
					.Or<PMTran.tranType.IsEqual<TranFilter.module.FromCurrent>>>>
				.And<Brackets<
					TranFilter.origDocType.FromCurrent.IsNull
					.Or<PMRegister.origDocType.IsEqual<TranFilter.origDocType.FromCurrent>>>>
				.And<Brackets<
					TranFilter.origRefNbr.FromCurrent.IsNull
					.Or<PMTran.origRefNbr.IsEqual<TranFilter.origRefNbr.FromCurrent>>>>
				.And<PMTran.date.IsBetween<TranFilter.dateFrom.FromCurrent, TranFilter.dateTo.FromCurrent>>>
			.OrderBy<PMTran.date.Asc>
			.View
			AvailableTransactions;

		public PXAction<ProformaLinkFilter> addTransactions;
		[PXUIField(DisplayName = "Add Transactions", MapEnableRights = PXCacheRights.Insert)]
		[PXButton]
		public IEnumerable AddTransactions(PXAdapter adapter)
		{
			if (AvailableTransactions.View.AskExt() == WebDialogResult.OK)
			{
				AddSelectedLines();
			}

			return adapter.Get();
		}

		public PXAction<ProformaLinkFilter> appendTransactions;
		[PXUIField(DisplayName = "Add", MapEnableRights = PXCacheRights.Insert)]
		[PXButton()]
		public IEnumerable AppendTransactions(PXAdapter adapter)
		{
			AddSelectedLines();

			return adapter.Get();
		}

		public PXAction<ProformaLinkFilter> removeTransaction;
		[PXUIField(DisplayName = "Remove Transactions", MapEnableRights = PXCacheRights.Delete)]
		[PXButton()]
		public IEnumerable RemoveTransaction(PXAdapter adapter)
		{			
			if (Transactions.Current != null && Transactions.Current.Billed != true)
			{
				Transactions.Current.ProformaRefNbr = null;
				Transactions.Current.ProformaLineNbr = null;
				Transactions.Current.Selected = false;
				Transactions.UpdateCurrent();
			}

			return adapter.Get();
		}


		public PXAction<ProformaLinkFilter> viewDocument;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Enabled = false)]
		[PXButton]
		public virtual IEnumerable ViewDocument(PXAdapter adapter)
		{
			RegisterEntry graph = CreateInstance<RegisterEntry>();
			graph.Document.Current = graph.Document.Search<PMRegister.refNbr>(Transactions.Current.RefNbr, Transactions.Current.TranType);
			throw new PXRedirectRequiredException(graph, "") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
		}

		public PXAction<ProformaLinkFilter> viewBill;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Enabled = false)]
		[PXButton]
		public virtual IEnumerable ViewBill(PXAdapter adapter)
		{
			PMRegister document = SelectFrom<PMRegister>
				.Where<PMRegister.refNbr.IsEqual<PMTran.refNbr.FromCurrent>>
				.View.Select(this);
			var noteID = document?.OrigNoteID;
			var helper = new EntityHelper(this);

			if (noteID != null)
			{
				helper.NavigateToRow(noteID, PXRedirectHelper.WindowMode.NewWindow);
				return adapter.Get();
			}

			PMTran transaction = SelectFrom<PMTran>
				.Where<
					PMTran.projectID.IsEqual<PMTran.projectID.FromCurrent>
					.And<PMTran.tranID.IsEqual<PMTran.tranID.FromCurrent>>>
				.View.Select(this);
			if (transaction == null)
				return adapter.Get();

			if (transaction.OrigModule == BatchModule.CA)
			{
				CAAdj caTran = SelectFrom<CAAdj>
					.Where<
						CAAdj.adjTranType.IsEqual<P.AsString>
						.And<CAAdj.adjRefNbr.IsEqual<P.AsString>>>
					.View
					.Select(this, transaction.OrigTranType, transaction.OrigRefNbr);
				noteID = caTran?.NoteID;
			}
			else if (transaction.OrigModule == BatchModule.IN)
			{
				INRegister inRegister = SelectFrom<INRegister>
					.InnerJoin<INTran>.On<
						INTran.docType.IsEqual<INRegister.docType>
						.And<INTran.refNbr.IsEqual<INRegister.refNbr>>>
					.Where<
						INTran.tranType.IsEqual<P.AsString>
						.And<INTran.refNbr.IsEqual<P.AsString>>>
					.View
					.Select(this, transaction.OrigTranType, transaction.OrigRefNbr);
				noteID = inRegister?.NoteID;
			}

			if (noteID != null)
			{
				helper.NavigateToRow(noteID, PXRedirectHelper.WindowMode.NewWindow);
			}

			return adapter.Get();
		}

		public PXAction<TranFilter> viewVendor;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable ViewVendor(PXAdapter adapter)
		{
			VendorMaint graph = CreateInstance<VendorMaint>();
			graph.BAccount.Current = PXSelect<VendorR, Where<VendorR.bAccountID, Equal<Current<PMTran.bAccountID>>>>.Select(this);
			throw new PXRedirectRequiredException(graph, true, "") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
		}

		public PXAction<TranFilter> viewTransaction;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable ViewTransaction(PXAdapter adapter)
		{
			var graph = CreateInstance<TransactionInquiry>();
			PMTran transaction = SelectFrom<PMTran>
				.Where<
					PMTran.projectID.IsEqual<PMTran.projectID.FromCurrent>
					.And<PMTran.tranID.IsEqual<PMTran.tranID.FromCurrent>>>
				.View.Select(this);
			if (transaction == null)
				return adapter.Get();

			graph.Filter.Current.ProjectID = transaction.ProjectID;
			graph.Filter.Current.TranID = transaction.TranID;

			throw new PXRedirectRequiredException(graph, true, string.Empty)
			{
				Mode = PXBaseRedirectException.WindowMode.NewWindow
			};
		}

		protected virtual void _(Events.RowSelected<ProformaLinkFilter> e)
		{
			if (e.Row != null)
			{
				bool isEditable = e.Row.IsEditable == true;
				bool isTimeMaterial = e.Row.LineType == "T";

				addTransactions.SetEnabled(isEditable && !isTimeMaterial);
				removeTransaction.SetEnabled(isEditable && !isTimeMaterial);

				PXUIFieldAttribute.SetEnabled<ProformaLinkFilter.refNbr>(e.Cache, e.Row, e.Row.ProjectID != null);
				PXUIFieldAttribute.SetEnabled<ProformaLinkFilter.lineNbr>(e.Cache, e.Row, e.Row.RefNbr != null);
			}
		}

		protected virtual void _(Events.FieldUpdated<ProformaLinkFilter, ProformaLinkFilter.projectID> e)
		{
			e.Row.RefNbr = null;
			e.Row.LineNbr = null;
		}

		protected virtual void _(Events.FieldUpdated<ProformaLinkFilter, ProformaLinkFilter.refNbr> e)
		{
			e.Row.LineNbr = null;
		}

		protected virtual void _(Events.FieldVerifying<TranFilter, TranFilter.dateTo> e)
		{
			DateTime? date = e.NewValue as DateTime?;
			if (date != null && e.Row.DateFrom != null && date.Value.Date < e.Row.DateFrom)
			{
				throw new PXSetPropertyException<TranFilter.dateTo>(Messages.ToDateLessThanFrom, e.Row.DateFrom);
			}
		}

		protected virtual void _(Events.FieldVerifying<TranFilter, TranFilter.dateFrom> e)
		{
			DateTime? date = e.NewValue as DateTime?;
			if (date != null && Proforma.Current != null && date.Value.Date > Proforma.Current.InvoiceDate)
			{
				throw new PXSetPropertyException<TranFilter.dateFrom>(Messages.ToDateGreaterThanProforma, Proforma.Current.InvoiceDate);
			}
		}

		protected virtual void _(Events.FieldUpdated<TranFilter, TranFilter.dateFrom> e)
		{
			DateTime? date = e.NewValue as DateTime?;
			if (e.Row.DateFrom != null && e.Row.DateTo != null &&
				AvailableTransactionsFilter.Current.DateTo.Value.Date < e.Row.DateFrom.Value.Date)
			{
				AvailableTransactionsFilter.Current.DateTo = e.Row.DateFrom;
			}
		}

		protected virtual void AddSelectedLines()
		{
			foreach (PMTran tran in AvailableTransactions.Select())
			{
				if (tran.Selected == true)
				{
					tran.ProformaRefNbr = Filter.Current.RefNbr;
					if (Filter.Current.LineNbr != null)
					{
						tran.ProformaLineNbr = Filter.Current.LineNbr;
					}
					Transactions.UpdateCurrent();
				}
			}
		}

		/// <summary>
		/// Filter used in the header of the form to filter out the proforma and any line of the proforma for the selected Project.
		/// </summary>
		[PXCacheName(Messages.ProformaLink)]
		[Serializable]
		public class ProformaLinkFilter : PXBqlTable, IBqlTable
		{
			#region ProjectID
			public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

			/// <summary>The project ID.</summary>
			[PXDefault]
			[Project(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, Equal<False>>>), WarnIfCompleted = false)]
			public virtual Int32? ProjectID
			{
				get;
				set;
			}
			#endregion
			#region RefNbr
			public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr>
			{
			}

			/// <summary>
			/// The reference number of the pro forma invoice.
			/// </summary>
			[PXDBString(PMProforma.refNbr.Length, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
			[PXDefault]
			[PXSelector(typeof(Search<PMProforma.refNbr, Where<PMProforma.projectID, Equal<Current<projectID>>,
				And<PMProforma.corrected, NotEqual<True>>>,
				OrderBy<Desc<PMProforma.refNbr>>>), DescriptionField = typeof(PMProforma.description))]
			[PXUIField(DisplayName = "Pro Forma Invoice Ref. Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
			public virtual string RefNbr
			{
				get;
				set;
			}
			#endregion
			#region LineNbr
			public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }

			/// <summary>
			/// The original sequence number of the line among all the pro forma invoice lines.
			/// </summary>
			/// <remarks>The sequence of line numbers of the pro forma invoice lines belonging to a single document can include gaps.</remarks>
			[PXSelector(typeof(Search<PMProformaLine.lineNbr, Where<PMProformaLine.refNbr, Equal<Current<refNbr>>,
				And<PMProformaLine.corrected, NotEqual<True>>>>), typeof(PMProformaLine.lineNbr)
				, typeof(PMProformaLine.description)
				, typeof(PMProformaLine.taskID)
				, typeof(PMProformaLine.costCodeID)
				, typeof(PMProformaLine.inventoryID)
				, typeof(PMProformaLine.uOM)
				, typeof(PMProformaLine.qty)
				, typeof(PMProformaLine.curyLineTotal), DescriptionField = typeof(PMProformaLine.description)
				)]
			[PXUIField(DisplayName = "Pro Forma Invoice Line Nbr.")]
			[PXDBInt()]
			public virtual Int32? LineNbr
			{
				get; set;
			}
			#endregion

			#region IsEditable
			public abstract class isEditable : PX.Data.BQL.BqlBool.Field<isEditable>
			{
			}

			/// <summary>
			/// Returns true if Proforma is on hold. Transactions can be linked or unlinked only for a Proforma with an 'On Hold' status.
			/// </summary>
			[PXFormula(typeof(Selector<ProformaLinkFilter.refNbr, PMProforma.hold>))]
			[PXBool]
			public virtual bool? IsEditable
			{
				get;
				set;
			}
			#endregion
			#region LineType
			public abstract class lineType : PX.Data.BQL.BqlString.Field<lineType>
			{
			}

			/// <summary>
			/// Returns the line type of the selected line. Can be either 'P' for Progressive or 'T' for Transactional.
			/// </summary>
			[PXFormula(typeof(Selector<ProformaLinkFilter.lineNbr, PMProformaLine.type>))]
			[PXString]
			public virtual string LineType
			{
				get;
				set;
			}
			#endregion

			#region Module

			/// <summary>
			/// The identifier of the functional area to which the GL batch that spawned the transaction belongs.
			/// </summary>
			[PXString(2, IsFixed = true)]
			[PXUIField(DisplayName = "Source")]
			[PMTranModules.StringListWithAll]
			[PXUnboundDefault(PMTranModules.AllModules)]
			public virtual string Module { get; set; }
			public abstract class module : BqlString.Field<module> {}

			#endregion
		}

		[PXHidden]
		[Serializable]
		public class TranFilter : PXBqlTable, IBqlTable
		{
			#region ProjectID
			public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
			[PXDefault(typeof(ProformaLinkFilter.projectID))]
			[Project(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, Equal<False>>>), WarnIfCompleted = false, Enabled = false)]
			public virtual Int32? ProjectID
			{
				get;
				set;
			}
			#endregion
			#region ProjectTaskID
			public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
			[ProjectTask(typeof(TranFilter.projectID))]
			public virtual Int32? ProjectTaskID
			{
				get;
				set;
			}
			#endregion
			#region AccountGroupID
			public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }
			[AccountGroup(typeof(Where<Match<PMAccountGroup, Current<AccessInfo.userName>>>))]
			public virtual int? AccountGroupID
			{
				get;
				set;
			}
			#endregion
			#region CostCodeID
			public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }
			[CostCode(Filterable = false, SkipVerification = true)]
			public virtual Int32? CostCodeID
			{
				get;
				set;
			}
			#endregion
			
			#region DateFrom
			public abstract class dateFrom : PX.Data.BQL.BqlDateTime.Field<dateFrom> { }
			[PXDefault(typeof(Search<PMProject.startDate, Where<PMProject.contractID, Equal<Current<projectID>>>>))]
			[PXDBDate()]
			[PXUIField(DisplayName = "From Date", Required = false)]
			public virtual DateTime? DateFrom
			{
				get;
				set;
			}
			#endregion
			#region DateTo
			public abstract class dateTo : PX.Data.BQL.BqlDateTime.Field<dateTo> { }
			[PXDefault(typeof(Search<PMProforma.invoiceDate, Where<PMProforma.refNbr, Equal<Current<ProformaLinkFilter.refNbr>>>>))]
			[PXDBDate()]
			[PXUIField(DisplayName = "To Date", Required = false)]
			public virtual DateTime? DateTo
			{
				get;
				set;
			}
			#endregion
			#region VendorID
			public abstract class vendorID : BqlInt.Field<vendorID> { }
			[POVendor(Visibility = PXUIVisibility.SelectorVisible, DescriptionField = typeof(Vendor.acctName))]
			public virtual int? VendorID { get; set; }
			#endregion

			#region OrigDocType

			[PXDBString(3, IsFixed = true)]
			[PXUIField(DisplayName = "Orig. Doc. Type")]
			[PMOrigDocType.List]
			public virtual string OrigDocType { get; set; }
			public abstract class origDocType : BqlString.Field<origDocType> {}

			#endregion

			#region OrigRefNbr

			[PXDBString(15, IsUnicode = true)]
			[PXUIField(DisplayName = "Orig. Doc. Nbr.")]
			public virtual string OrigRefNbr { get; set; }
			public abstract class origRefNbr : BqlString.Field<origRefNbr> {}

			#endregion

			#region Module

			/// <summary>
			/// The identifier of the functional area to which the GL batch that spawned the transaction belongs.
			/// </summary>
			[PXString(2, IsFixed = true)]
			[PXUIField(DisplayName = "Source")]
			[PMTranModules.StringListWithAll]
			[PXUnboundDefault(PMTranModules.AllModules)]
			public virtual string Module { get; set; }
			public abstract class module : BqlString.Field<module> {}

			#endregion
		}
	}
}
