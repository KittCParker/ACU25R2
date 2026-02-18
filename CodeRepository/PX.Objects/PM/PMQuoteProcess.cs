using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.CR.DAC;
using PX.Objects.CS;
using PX.TM;
using System;
using System.Collections;
using PX.Data.Automation;

namespace PX.Objects.PM
{
	public class PMQuoteProcess : PXGraph<PMQuoteProcess>
	{
		#region Views

		public PXCancel<PMQuoteProcessFilter> Cancel;
		public PXAction<PMQuoteProcessFilter> viewDocument;

		public PXFilter<PMQuoteProcessFilter> Filter;

		[PXFilterable]
		public PXFilteredProcessing<PMQuote, PMQuoteProcessFilter> Records;

		public virtual IEnumerable records(PXAdapter adapter)
		{
			if (Filter.Current.Action == PXWorkflowMassProcessingAttribute.Undefined)
				yield break;

			PXSelectBase<PMQuote> select = GetBQLStatement();

			int startRow = PXView.StartRow;
			int totalRows = 0;

			foreach (var document in
					select.View.Select(
						new object[] { Filter.Current },
						PXView.Parameters,
						PXView.Searches,
						PXView.SortColumns,
						PXView.Descendings,
						PXView.Filters,
						ref startRow,
						PXView.MaximumRows,
						ref totalRows))
			{
				yield return document;
			}

			PXView.StartRow = 0;
		}

		public virtual PXSelectBase<PMQuote> GetBQLStatement()
		{
			Type where = PX.TM.OwnedFilter.ProjectionAttribute.ComposeWhere(
				typeof(PMQuoteProcessFilter),
				typeof(PMQuote.workgroupID),
				typeof(PMQuote.ownerID));

			Type emailWhere =
				typeof(Where<Brackets<PMQuote.status.IsEqual<PMQuoteStatusAttribute.approved>.
						Or<PMQuote.status.IsEqual<PMQuoteStatusAttribute.sent>.
						Or<PMQuote.status.IsEqual<PMQuoteStatusAttribute.quoteApproved>>>>>);

			Type printWhere =
				typeof(Where<Brackets<PMQuote.status.IsEqual<PMQuoteStatusAttribute.approved>.
						Or<PMQuote.status.IsEqual<PMQuoteStatusAttribute.sent>.
						Or<PMQuote.status.IsEqual<PMQuoteStatusAttribute.accepted>.
						Or<PMQuote.status.IsEqual<PMQuoteStatusAttribute.converted>.
						Or<PMQuote.status.IsEqual<PMQuoteStatusAttribute.declined>.
						Or<PMQuote.status.IsEqual<PMQuoteStatusAttribute.quoteApproved>>>>>>>>);

			PXSelectBase<PMQuote> cmd = new SelectFrom<PMQuote>.
				LeftJoin<CRContact>.On<CRContact.contactID.IsEqual<PMQuote.opportunityContactID>>.
				LeftJoin<BAccount>.On<BAccount.bAccountID.IsEqual<PMQuote.bAccountID>>.
				Where<Brackets<Match<BAccount, AccessInfo.userName.FromCurrent>>.
									And<PMQuote.documentDate.IsLessEqual<PMQuoteProcessFilter.endDate.FromCurrent>>.
									And<PMQuoteProcessFilter.startDate.FromCurrent.IsNull.
										Or<PMQuote.documentDate.IsGreaterEqual<PMQuoteProcessFilter.startDate.FromCurrent>>>.
									And<PMQuoteProcessFilter.bAccountID.FromCurrent.IsNull.
										Or<PMQuoteProcessFilter.bAccountID.FromCurrent.IsEqual<PMQuote.bAccountID>>>>.View(this);

			if (Filter.Current.Action == WellKnownActions.PMQuoteScreen.EmailQuote)
				cmd.WhereAnd(emailWhere);

			if (Filter.Current.Action == WellKnownActions.PMQuoteScreen.PrintQuote)
				cmd.WhereAnd(printWhere);

			cmd.WhereAnd(where);

			return cmd;
		}

		#endregion

		#region Events

		[PXBool]
		[PXUIField(DisplayName = "Primary", Enabled = false)]
		[PXDBCalced(typeof(Switch<Case<Where<CR.Standalone.CROpportunity.defQuoteID, IsNotNull, And<CR.Standalone.CRQuote.quoteID, Equal<CR.Standalone.CROpportunity.defQuoteID>>>, True>, False>), typeof(bool))]
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		protected virtual void _(Events.CacheAttached<PMQuote.isPrimary> e) { }

		protected virtual void _(Events.RowSelected<PMQuoteProcessFilter> e)
		{
			if (!string.IsNullOrEmpty(e.Row?.Action))
			{
				Records.SetProcessWorkflowAction(e.Row.Action, Filter.Cache.ToDictionary(e.Row));

				bool showPrintSettings = IsPrintingAllowed(e.Row);

				bool usingEmailAction = e.Row.Action == WellKnownActions.PMQuoteScreen.EmailQuote;
				bool? aggregateEmails = e.Row?.AggregateEmails;

				e.Cache.AdjustUI(e.Row)
					.For<PMQuoteProcessFilter.printWithDeviceHub>(ui => ui.Visible = showPrintSettings)
					.For<PMQuoteProcessFilter.definePrinterManually>(ui =>
					{
						ui.Visible = showPrintSettings;
						if (PXContext.GetSlot<PX.SM.AUSchedule>() == null)
						{
							ui.Enabled = e.Row.PrintWithDeviceHub == true;
						}
					})
					.SameFor<PMQuoteProcessFilter.numberOfCopies>()
					.For<PMQuoteProcessFilter.printerID>(ui =>
					{
						ui.Visible = showPrintSettings;
						if (PXContext.GetSlot<PX.SM.AUSchedule>() == null)
						{
							ui.Enabled = e.Row.PrintWithDeviceHub == true && e.Row.DefinePrinterManually == true;
						}
					})
					.For<PrintInvoicesFilter.aggregateEmails>(ui => ui.Visible = usingEmailAction)
					.SameFor<PrintInvoicesFilter.aggregateAttachments>()
					.For<PrintInvoicesFilter.aggregateAttachments>(ui => ui.Enabled = usingEmailAction && aggregateEmails == true);
			}
		}

		protected virtual void _(Events.RowUpdated<PMQuoteProcessFilter> e)
		{
			if (!e.Cache.ObjectsEqual<PMQuoteProcessFilter.action, PMQuoteProcessFilter.definePrinterManually, PMQuoteProcessFilter.printWithDeviceHub>(e.Row, e.OldRow) &&
				PXAccess.FeatureInstalled<FeaturesSet.deviceHub>() && Filter.Current != null && Filter.Current.PrintWithDeviceHub == true && Filter.Current.DefinePrinterManually == true
				&& (PXContext.GetSlot<PX.SM.AUSchedule>() == null || !(Filter.Current.PrinterID != null && e.OldRow.PrinterID == null)))
			{
				Filter.Current.PrinterID = new NotificationUtility(this).SearchPrinter(CRNotificationSource.BAccount, "PM604500", Accessinfo.BranchID);
			}
		}

		protected virtual void _(Events.FieldVerifying<PMQuoteProcessFilter, PMQuoteProcessFilter.printerID> e)
		{
			if (e.Row != null && !IsPrintingAllowed(e.Row))
				e.NewValue = null;
		}

		public virtual bool IsPrintingAllowed(PMQuoteProcessFilter filter)
		{
			return PXAccess.FeatureInstalled<FeaturesSet.deviceHub>() && filter.Action == WellKnownActions.PMQuoteScreen.PrintQuote;
		}

		#endregion

		#region Actions

		[PXEditDetailButton]
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		public virtual IEnumerable ViewDocument(PXAdapter adapter)
		{
			if (Records.Current != null)
			{
				PMQuoteMaint docgraph = PXGraph.CreateInstance<PMQuoteMaint>();
				docgraph.Quote.Current = PMQuote.PK.Find(docgraph, Records.Current.QuoteNbr);
				throw new PXRedirectRequiredException(docgraph, true, "Quote") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
			}
			return adapter.Get();
		}

		#endregion

		public class WellKnownActions
		{
			public class PMQuoteScreen
			{
				public const string ScreenID = "PM304500";

				public const string PrintQuote
					= ScreenID + "$" + nameof(PMQuoteMaint.printQuote);

				public const string EmailQuote
					= ScreenID + "$" + nameof(PMQuoteMaint.sendQuote);

				public class printQuote : PX.Data.BQL.BqlString.Constant<printQuote>
				{
					public printQuote() : base(PrintQuote) {; }
				}

				public class emailQuote : PX.Data.BQL.BqlString.Constant<emailQuote>
				{
					public emailQuote() : base(EmailQuote) {; }
				}
			}
		}
	}

	/// <exclude/>
	[Serializable]
	[PXCacheName(Common.Messages.PrintEmailDocumentsFilter)]
	public class PMQuoteProcessFilter : PXBqlTable, IBqlTable, PX.SM.IPrintable, IMassEmailingAction
	{
		#region Action
		[PX.Data.Automation.PXWorkflowMassProcessing(DisplayName = "Action")]
		public virtual string Action { get; set; }
		public abstract class action : PX.Data.BQL.BqlString.Field<action> { }
		#endregion

		#region CurrentOwnerID
		[PXDBInt]
		[CRCurrentOwnerID]
		public virtual int? CurrentOwnerID { get; set; }
		public abstract class currentOwnerID : PX.Data.BQL.BqlInt.Field<currentOwnerID> { }
		#endregion

		#region MyOwner
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Me")]
		public virtual Boolean? MyOwner { get; set; }
		public abstract class myOwner : PX.Data.BQL.BqlBool.Field<myOwner> { }
		#endregion

		#region OwnerID
		[PX.TM.SubordinateOwner(DisplayName = "Assigned To")]
		public virtual int? OwnerID
		{
			get => (MyOwner == true) ? CurrentOwnerID : _OwnerID;
			set => _OwnerID = value;
		}
		protected int? _OwnerID;
		public abstract class ownerID : PX.Data.BQL.BqlGuid.Field<ownerID> { }
		#endregion

		#region WorkGroupID
		[PXDBInt]
		[PXUIField(DisplayName = "Workgroup")]
		[PXSelector(typeof(Search<EPCompanyTree.workGroupID,
			Where<EPCompanyTree.workGroupID, IsWorkgroupOrSubgroupOfContact<Current<AccessInfo.contactID>>>>),
		 SubstituteKey = typeof(EPCompanyTree.description))]
		public virtual Int32? WorkGroupID
		{
			get => (MyWorkGroup == true) ? null : _WorkGroupID;
			set => _WorkGroupID = value;
		}
		protected Int32? _WorkGroupID;
		public abstract class workGroupID : PX.Data.BQL.BqlInt.Field<workGroupID> { }
		#endregion

		#region MyWorkGroup
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "My", Visibility = PXUIVisibility.Visible)]
		public virtual Boolean? MyWorkGroup { get; set; }
		public abstract class myWorkGroup : PX.Data.BQL.BqlBool.Field<myWorkGroup> { }
		#endregion

		#region FilterSet
		[PXDBBool]
		[PXDefault(false)]
		public virtual Boolean? FilterSet => 
			this.OwnerID != null ||
			this.WorkGroupID != null ||
			this.MyWorkGroup == true;
		public abstract class filterSet : PX.Data.BQL.BqlBool.Field<filterSet> { }
		#endregion

		#region StartDate
		[PXDBDate]
		[PXUIField(DisplayName = "Start Date", Visibility = PXUIVisibility.Visible)]
		public virtual DateTime? StartDate { get; set; }
		public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }
		#endregion

		#region EndDate
		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "End Date", Visibility = PXUIVisibility.Visible)]
		public virtual DateTime? EndDate { get; set; }
		public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate> { }
		#endregion

		#region ShowAll
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Show All")]
		public virtual Boolean? ShowAll { get; set; }
		public abstract class showAll : PX.Data.BQL.BqlBool.Field<showAll> { }
		#endregion

		#region BAccountID
		[CRMBAccount(bAccountTypes: new Type[]
			{
				typeof(BAccountType.prospectType),
				typeof(BAccountType.customerType),
				typeof(BAccountType.combinedType),
			})]
		public virtual Int32? BAccountID { get; set; }
		public abstract class bAccountID : PX.Data.BQL.BqlInt.Field<bAccountID> { }
		#endregion

		#region PrintWithDeviceHub
		[PXDBBool]
		[PXDefault(typeof(FeatureInstalled<FeaturesSet.deviceHub>))]
		[PXUIField(DisplayName = "Print with DeviceHub")]
		public virtual bool? PrintWithDeviceHub { get; set; }
		public abstract class printWithDeviceHub : PX.Data.BQL.BqlBool.Field<printWithDeviceHub> { }
		#endregion

		#region DefinePrinterManually
		[PXDBBool]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Define Printer Manually")]
		public virtual bool? DefinePrinterManually { get; set; } = false;
		public abstract class definePrinterManually : PX.Data.BQL.BqlBool.Field<definePrinterManually> { }
		#endregion

		#region PrinterID
		[PX.SM.PXPrinterSelector]
		[PXFormula(typeof(
			Null.When<
				printWithDeviceHub.IsNotEqual<True>.
				Or<definePrinterManually.IsNotEqual<True>>>.
			Else<printerID>))]
		public virtual Guid? PrinterID { get; set; }
		public abstract class printerID : PX.Data.BQL.BqlGuid.Field<printerID> { }
		#endregion

		#region NumberOfCopies
		[PXDBInt(MinValue = 1)]
		[PXDefault(1)]
		[PXFormula(typeof(Selector<printerID, PX.SM.SMPrinter.defaultNumberOfCopies>))]
		[PXUIField(DisplayName = "Number of Copies", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? NumberOfCopies { get; set; }
		public abstract class numberOfCopies : PX.Data.BQL.BqlInt.Field<numberOfCopies> { }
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
		[PXDefault(CR.MessagesNoPrefix.SingleEmailAttachmentName_PMQuote, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXDBString]
		public string AggregatedAttachmentFileName { get; set; }
		#endregion
	}
}
