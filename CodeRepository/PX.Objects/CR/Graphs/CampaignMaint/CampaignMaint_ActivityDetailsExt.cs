using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR.Extensions;
using PX.Objects.EP;

namespace PX.Objects.CR.CampaignMaint_Extensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CampaignMaint_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<CampaignMaint_ActivityDetailsExt, CampaignMaint, CRCampaign, CRCampaign.noteID>
	{
		protected internal const string _NEW_CAMPAIGNMEMBER_TASK_COMMAND = "NewCampaignMemberTask";
		protected internal const string _NEW_CAMPAIGNMEMBER_EVENT_COMMAND = "NewCampaignMemberEvent";
		protected internal const string _NEW_CAMPAIGNMEMBER_MAILACTIVITY_COMMAND = "NewCampaignMemberMailActivity";

		#region ctor

		public override void Initialize()
		{
			base.Initialize();

			AddCampginMembersActivityQuickActionsAsMenu();
		}

		#endregion

		#region Actions

		public PXAction<CRCampaign> NewCampaignMemberActivity;
		[PXButton(MenuAutoOpen = true, OnClosingPopup = PXSpecialButtonType.Refresh, DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = Messages.AddActivity)]
		public virtual IEnumerable newCampaignMemberActivity(PXAdapter adapter, string type)
		{
			int classID = CRActivityClass.Activity;

			switch (type)
			{
				case _NEW_CAMPAIGNMEMBER_TASK_COMMAND:
					classID = CRActivityClass.Task;
					break;
				case _NEW_CAMPAIGNMEMBER_EVENT_COMMAND:
					classID = CRActivityClass.Event;
					break;
				case _NEW_CAMPAIGNMEMBER_MAILACTIVITY_COMMAND:
					classID = CRActivityClass.Email;
					break;
			}

			CreateCampaignMemberActivity(classID, type);

			return adapter.Get();
		}

		public virtual void AddCampginMembersActivityQuickActionsAsMenu()
		{
			List<PX.Data.EP.ActivityService.IActivityType> types = null;

			try
			{
				types = ActivityService.GetActivityTypes().ToList();
			}
			catch (Exception)
			{
				/* #46997 */
			}

			if (types == null || types.Count <= 0)
				return;

			foreach (PX.Data.EP.ActivityService.IActivityType type in new[]
						{
							new EPActivityType() { Description = Messages.Task, Type = _NEW_CAMPAIGNMEMBER_TASK_COMMAND, IsDefault = false },
							new EPActivityType() { Description = Messages.Event, Type = _NEW_CAMPAIGNMEMBER_EVENT_COMMAND, IsDefault = false },
							new EPActivityType() { Description = Messages.Email, Type = _NEW_CAMPAIGNMEMBER_MAILACTIVITY_COMMAND, IsDefault = false },
						}
						.Union(types))
			{
				var activityByTypeAction =
					AddAction(
						graph: Base,
						actionName: Messages.Add + type.Description?.Replace(" ", ""),
						displayName: PXMessages.LocalizeFormatNoPrefix(Messages.AddTypedActivityFormat, type.Description),
						visible: true,
						handler: adapter => newCampaignMemberActivity(adapter, type.Type),
						defaultAttributes: new PXButtonAttribute()
						{
							CommitChanges = true,
							DisplayOnMainToolbar = false,
							OnClosingPopup = PXSpecialButtonType.Refresh
						});

				NewCampaignMemberActivity.AddMenuAction(activityByTypeAction);
			}
		}

		public virtual void CreateCampaignMemberActivity(int classId, string type)
		{
			var memberCache = Base.Caches<CRCampaignMembers>();
			if (memberCache.Current is CRCampaignMembers currentMember)
			{
				var graph = ActivityDetailsExt.CreateNewActivity(classId, type);

				if (graph == null)
					return;

				PXCache activityCache = null;
				if (classId == CRActivityClass.Email)
				{
					activityCache = graph.Caches<CRSMEmail>();
				}
				else
				{
					activityCache = graph.Caches<CRActivity>();
				}

				var result = SelectFrom<
						Contact>
					.LeftJoin<CRLead>
						.On<CRLead.contactID.IsEqual<Contact.contactID>>
					.LeftJoin<BAccount>
						.On<BAccount.defContactID.IsEqual<Contact.contactID>>
					.Where<
						Contact.contactID.IsEqual<@P.AsInt>>
					.View
					.Select<PXResultset<Contact, CRLead, BAccount>>(Base, currentMember.ContactID);

				var contact = (Contact)result;
				var lead = (CRLead)result;
				var baccount = (BAccount)result;

				if (lead?.ContactID != null)
				{
					activityCache.SetValue<CRActivity.refNoteIDType>(activityCache.Current, typeof(CRLead).FullName);
					activityCache.SetValue<CRActivity.refNoteID>(activityCache.Current, PXNoteAttribute.GetNoteID(graph.Caches[typeof(CRLead)], lead, EntityHelper.GetNoteField(typeof(CRLead))));
					activityCache.SetValue<CRActivity.contactID>(activityCache.Current, lead.RefContactID);
				}
				else if (contact.ContactType == ContactTypesAttribute.Person)
				{
					activityCache.SetValue<CRActivity.refNoteIDType>(activityCache.Current, typeof(Contact).FullName);
					activityCache.SetValue<CRActivity.refNoteID>(activityCache.Current, PXNoteAttribute.GetNoteID(graph.Caches[typeof(Contact)], contact, EntityHelper.GetNoteField(typeof(Contact))));
					activityCache.SetValue<CRActivity.contactID>(activityCache.Current, contact.ContactID);
				}
				else if (contact.ContactType == ContactTypesAttribute.BAccountProperty)
				{
					activityCache.SetValue<CRActivity.refNoteIDType>(activityCache.Current, typeof(BAccount).FullName);
					activityCache.SetValue<CRActivity.refNoteID>(activityCache.Current, PXNoteAttribute.GetNoteID(graph.Caches[typeof(BAccount)], baccount, EntityHelper.GetNoteField(typeof(BAccount))));
					activityCache.SetValue<CRActivity.contactID>(activityCache.Current, baccount.BAccountID);
				}

				var primaryCurrent = Base.Caches[typeof(CRCampaign)].Current as CRCampaign;

				activityCache.SetValue<CRActivity.documentNoteID>(activityCache.Current, primaryCurrent?.NoteID);

				activityCache.SetValue<CRActivity.bAccountID>(activityCache.Current, contact.BAccountID);
				activityCache.SetValue<CRSMEmail.mailTo>(activityCache.Current, contact.EMail);
				activityCache.SetValue<CRSMEmail.mailReply>(activityCache.Current, contact.EMail);

				memberCache.ClearQueryCacheObsolete();
				memberCache.Clear();

				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
			}
		}

		#endregion
	}

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class CampaignMaint_ActivityDetailsExt : ActivityDetailsExt<CampaignMaint, CRCampaign, CRCampaign.noteID>
	{
		#region State

		public override Type GetLinkConditionClause() => typeof(
			Where<
				CRPMTimeActivity.documentNoteID.IsEqual<CRCampaign.noteID.FromCurrent>
				.Or<CRPMTimeActivity.refNoteID.IsEqual<CRCampaign.noteID.FromCurrent>>>);

		#endregion
	}
}
