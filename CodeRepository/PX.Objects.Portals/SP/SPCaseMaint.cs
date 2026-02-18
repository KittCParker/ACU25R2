using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.SP;
using PX.Objects.CR;
using PX.Objects.CR.CRCaseMaint_Extensions;
using PX.Objects.CR.Workflows;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.SM;
using PX.Objects.Portals.SP.Extensions;
using PX.Data.WorkflowAPI;
using System.Linq;

namespace PX.Objects.Portals
{
#nullable disable
	public class SPCaseMaint : CRCaseMaint
	{
	}

	public class SPCaseMaintExt : SPBaseExt<SPCaseMaint, CRCase>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		private const string _activityMessageType = "M    ";

		public override void Initialize()
		{
			base.Initialize();

			foreach (string action in Base.Actions.Keys)
			{
				Base.Actions[action].SetVisible(false);
			}

			openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));
			Base.Case.WhereAnd<Where<CRCase.customerID.IsInSequence<Restriction.PortalCustomers>>>();

			AddComment.SetVisible(true);
			CloseCase.SetVisible(true);
			ReopenCase.SetVisible(true);
			CancelCase.SetVisible(true);
		}

		#region Select

		public PXFilter<NewComment> Comment;

		public PXFilter<CloseCase> CloseCaseFilter;

		public PXFilter<ReopenCase> ReopenCaseFilter;

		#endregion

		#region Actions

		public PXAction<CRCase> Submit;
		[PXUIField(DisplayName = "Submit")]
		[PXButton(Connotation = ActionConnotation.Primary)]
		public virtual void submit()
		{
			Base.Save.Press();
		}


		public PXAction<CRCase> SaveCase;
		[PXUIField(DisplayName = "Save")]
		[PXButton(Connotation = ActionConnotation.Primary)]
		public virtual void saveCase()
		{
			Base.Save.Press();
		}

		public PXAction<CRCase> CancelCase;
		[PXUIField(DisplayName = "Cancel")]
		[PXButton]
		public virtual void cancelCase()
		{
			var isDraft = Base.Case.Cache.GetStatus(Base.Case.Current) == PXEntryStatus.Inserted;
			Base.Cancel.Press();

			if (isDraft)
			{
				var casesGraph = PXGraph.CreateInstance<SPCasesMaint>();
				PXRedirectHelper.TryRedirect(casesGraph, PXRedirectHelper.WindowMode.Same);
			}
		}

		public PXAction<CRCase> CloseCase;
		[PXUIField(DisplayName = "Close Case")]
		[PXButton]
		public virtual void closeCase()
		{
			if (CloseCaseFilter.AskExt((graph, viewname) => { }) != WebDialogResult.OK)
			{
				return;
			}

			var currentCase = Base.Case.Current;
			if (currentCase == null || currentCase.IsActive == false)
			{
				return;
			}

			Base.Caches[typeof(CRPMTimeActivity)].Clear();
			Base.Case.Current.ResolutionDate = DateTime.UtcNow;

			CRCaseMaint graph = PXGraph.CreateInstance<CRCaseMaint>();
			graph.Case.Current = Base.Case.Current;
			graph.CaseCurrent.Current = Base.CaseCurrent.Current;
			graph.GetExtension<CaseWorkflow>().closeCaseFromPortal.Press();

			Base.Case.View.RequestRefresh();
		}

		public PXAction<CRCase> ReopenCase;
		[PXUIField(DisplayName = "Reopen Case")]
		[PXButton]
		public virtual void reopenCase()
		{
			if (ReopenCaseFilter.AskExt((graph, viewname) => { }) != WebDialogResult.OK)
			{
				return;
			}

			OpenCase();
		}

		public PXAction<CRCase> NewCase;
		[PXUIField(DisplayName = "New Case")]
		[PXButton]
		public virtual void newCase()
		{
			SPCaseMaint graph = PXGraph.CreateInstance<SPCaseMaint>();
			var crCase = new CRCase()
			{
				CustomerID = Base.Accessinfo.BAccountID,
				IsActive = true
			};

			graph.Case.Current = crCase;
			graph.Case.Insert(crCase);
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
		}

		public PXAction<CRCase> AddComment;
		[PXUIField(DisplayName = "Send Message")]
		[PXButton]
		public virtual void addComment()
		{
			if (Comment.AskExt((graph, viewname) =>
			{
				Comment.Current.Subject = null;
				Comment.Current.Body = null;
			}) != WebDialogResult.OK)
			{
				return;
			}

			if (!Comment.VerifyRequired())
			{
				throw new PXException(SPMessages.ResovleErrorsAndTryAgain);
			}

			CRCase row = Base.Case.Current;
			PXUIFieldAttribute.SetWarning<NewComment.subject>(Comment.Cache, Comment.Current, null);
			var ext = Base.GetExtension<CRCaseMaint_ActivityDetailsExt>();
			var newCase = ext.Activities.Insert(new CRPMTimeActivity()
			{
				RefNoteID = row.NoteID,
				ClassID = CRActivityClass.Activity,
				Type = _activityMessageType,
				Subject = Comment.Current.Subject,
				Body = Comment.Current.Body,
				UIStatus = ActivityStatusAttribute.Completed,
				IsPrivate = false,
			});

			ext.Activities.Cache.IsDirty = false;
			ext.Activities.Cache.Persist(PXDBOperation.Insert);

			Comment.Cache.Clear();
			ext.Activities.Cache.Clear();
			ext.Activities.View.RequestRefresh();

			if (!row.IsActive.Value)
			{
				OpenCase();
			}

			Base.Case.View.RequestRefresh();

			if (newCase != null)
			{
				SendEmail(row, newCase);
			}
		}

		#endregion

		#region Event Handlers
		protected void _(Events.RowSelected<CRCase> e)
		{
			CRCase row = e.Row;
			if (row == null)
			{
				return;
			}

			var isJustInserted = e.Cache.GetStatus(row) == PXEntryStatus.Inserted;
			var isActive = row.IsActive == true;
			var isReleased = row.Released == true;
			CRCaseClass caseClass = Base.Class.Select(row.CaseClassID);
			bool requireContract = caseClass != null && caseClass.RequireContract.HasValue ? caseClass.RequireContract.Value : false;
			bool requireContact = caseClass != null && caseClass.RequireContact.HasValue ? caseClass.RequireContact.Value : false;

			bool canBeReopened = !isActive && caseClass != null && caseClass.ReopenCaseTimeInDays.HasValue && caseClass.ReopenCaseTimeInDays > 0 && row.ResolutionDate.HasValue
				? row.ResolutionDate.Value.AddDays((double)caseClass.ReopenCaseTimeInDays) >= DateTime.UtcNow : true;

			AddComment.SetEnabled(!isJustInserted && !isReleased && canBeReopened);
			CloseCase.SetEnabled(!isJustInserted && isActive && !isReleased);
			ReopenCase.SetEnabled(!isJustInserted && !isActive && !isReleased && canBeReopened);
			Submit.SetVisible(isJustInserted);
			SaveCase.SetVisible(!isJustInserted);
			NewCase.SetVisible(!isJustInserted);
			AddComment.SetVisible(!isJustInserted);
			CloseCase.SetVisible(!isJustInserted);
			ReopenCase.SetVisible(!isJustInserted);
			SaveCase.SetEnabled(e.Cache.GetStatus(e.Row) != PXEntryStatus.Notchanged);

			PXUIFieldAttribute.SetEnabled<CRCase.ownerID>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<CRCase.caseClassID>(e.Cache, e.Row, isJustInserted && isActive);

			PXUIFieldAttribute.SetEnabled<CRCase.contactID>(e.Cache, e.Row, isActive);
			PXUIFieldAttribute.SetEnabled<CRCase.contractID>(e.Cache, e.Row, isActive);
			PXUIFieldAttribute.SetEnabled<CRCase.severity>(e.Cache, e.Row, isActive);
			PXUIFieldAttribute.SetEnabled<CRCase.subject>(e.Cache, e.Row, isActive);

			PXUIFieldAttribute.SetEnabled<CRCase.caseCD>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<CRCase.customerID>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetDisplayName<CRCase.ownerID>(e.Cache, "Assigned To");

			PXUIFieldAttribute.SetVisible<CRCase.customerID>(e.Cache, e.Row, !isJustInserted);
			PXUIFieldAttribute.SetVisible<CRCase.createdDateTime>(e.Cache, e.Row, !isJustInserted);
			PXUIFieldAttribute.SetVisible<CRCase.lastActivity>(e.Cache, e.Row, !isJustInserted);
			PXUIFieldAttribute.SetVisible<CRCase.ownerID>(e.Cache, e.Row, !isJustInserted);
			PXUIFieldAttribute.SetVisible<CRCase.status>(e.Cache, e.Row, !isJustInserted);
			PXUIFieldAttribute.SetVisible<CRCase.resolution>(e.Cache, e.Row, !isJustInserted);

			PXUIFieldAttribute.SetVisible<CRCase.contractID>(e.Cache, e.Row, !isJustInserted || requireContract);
			PXUIFieldAttribute.SetRequired<CRCase.contractID>(e.Cache, requireContract);
			PXUIFieldAttribute.SetRequired<CRCase.contactID>(e.Cache, requireContact);
		}

		protected void _(Events.RowInserted<CRCase> e)
		{
			CRCase row = e.Row;
			if (row == null)
			{
				return;
			}

			SPPortal portal = Portal.Select();

			row.ContactID = Base.Accessinfo.ContactID;
			if (portal != null && !string.IsNullOrEmpty(portal.CaseClassID))
			{
				row.CaseClassID = portal.CaseClassID;
			}

			Base.Caches[typeof(CSAnswers)].Clear();
			e.Cache.RaiseFieldUpdated<CRCase.caseClassID>(row, null);
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Summary")]
		public void _(Events.CacheAttached<CRCase.subject> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Case Number")]
		public void _(Events.CacheAttached<CRCase.caseCD> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Case Class")]
		[PXSelector(typeof(Search<CRCaseClass.caseClassID, Where<CRCaseClass.isInternal, Equal<False>>>),
			DescriptionField = typeof(CRCaseClass.description),
			CacheGlobal = true)]
		public void _(Events.CacheAttached<CRCase.caseClassID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Reported On")]
		public void _(Events.CacheAttached<CRCase.createdDateTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[PXDefault(CaseWorkflow.States.New)]
		public void _(Events.CacheAttached<CRCase.status> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[PXDefault("AS")]
		public void _(Events.CacheAttached<CRCase.resolution> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXDefault(typeof(AccessInfo.bAccountID))]
		public void _(Events.CacheAttached<CRCase.customerID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<CSAnswers.isRequired> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<CRCase.priority> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Assigned To")]
		public void _(Events.CacheAttached<CRCase.ownerID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Attribute Name")]
		public void _(Events.CacheAttached<CSAnswers.attributeID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Attribute Value")]
		public void _(Events.CacheAttached<CSAnswers.value> e) { }

		#endregion

		private void OpenCase()
		{
			var currentCase = Base.Case.Current;
			if (currentCase == null || currentCase.IsActive.Value)
			{
				return;
			}

			// Doesn't work with Base
			// So we need to run openCase in isolated mode
			var graph = PXGraph.CreateInstance<CRCaseMaint>();
			graph.Case.Current = Base.Case.Current;
			graph.CaseCurrent.Current = Base.CaseCurrent.Current;
			graph.GetExtension<CaseWorkflow>().openCaseFromPortal.Press();
		}

		private void SendEmail(CRCase _case, CRActivity _comment)
		{
			TemplateNotificationGenerator templateSender = null;
			Notification notification = null;

			SPPortal setup = Portal.Select();
			if (setup?.CaseActivityNotificationTemplateID != null)
			{
				notification = PXSelect<Notification,
					Where<Notification.notificationID,
						Equal<Required<Notification.notificationID>>>>.SelectWindowed(Base, 0, 1,
							setup.CaseActivityNotificationTemplateID);
			}

			if (notification != null)
			{
				try
				{
					Base.ActivitiesSelect.Current = _comment;
					templateSender = TemplateNotificationGenerator.Create(Base, _case, notification);
					templateSender.LinkToEntity = false;
				}
				catch (StackOverflowException) { throw; }
				catch (OutOfMemoryException) { throw; }
				catch { }
			}

			if (templateSender != null)
			{
				var activitiesCache = Base.Caches[typeof(SMEmail)];
				SMEmail Activity = (SMEmail)activitiesCache.CreateInstance();

				string MailTo = templateSender.ParseExpression(templateSender.To);
				string MailCc = templateSender.ParseExpression(templateSender.Cc);
				if (String.IsNullOrEmpty(MailTo) && String.IsNullOrEmpty(MailCc))
				{
					return;
				}

				CREmailActivityMaint graph = PXGraph.CreateInstance<CREmailActivityMaint>();
				Activity = (SMEmail)graph.Caches[typeof(SMEmail)].Insert(Activity);

				Activity.Subject = templateSender.ParseExpression(templateSender.Subject);
				Activity.Body = templateSender.ParseExpression(templateSender.Body);
				Activity.IsIncome = false;
				Activity.MailReply = templateSender.ParseExpression(templateSender.Reply);
				Activity.MailTo = MailTo;
				Activity.MailCc = MailCc;
				Activity.MailAccountID = MailAccountManager.GetDefaultEmailAccount()?.EmailAccountID;
				Activity.MPStatus = MailStatusListAttribute.PreProcess;
				graph.Caches[typeof(SMEmail)].Update(Activity);
				graph.Persist();
			}
		}
	}
	#region NewComment
	[PXHidden]
	public class NewComment : PXBqlTable, IBqlTable
	{
		#region Subject
		public abstract class subject : BqlString.Field<subject> { }

		[PXString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Subject")]
		[PXDefault]
		public virtual string Subject { get; set; }
		#endregion

		#region Body
		public abstract class body : BqlString.Field<body> { }

		[PXString(1000, IsUnicode = true)]
		[PXUIField(DisplayName = "Message")]
		public virtual string Body { get; set; }
		#endregion
	}

	[PXHidden]
	public class CloseCase : PXBqlTable, IBqlTable
	{

	}

	[PXHidden]
	public class ReopenCase : PXBqlTable, IBqlTable
	{

	}

	#endregion
#nullable restore
}
