using System.Collections;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using PX.SM;
using static PX.Data.PXUIFieldAttribute;


namespace PX.Objects.Portals
{
#nullable disable
	public class SPCasesMaint : PXGraph<SPCasesMaint>
	{
		#region Select

		[PXCopyPasteHiddenView]
		public SelectFrom<SPCRCase>
			.LeftJoin<CRCaseClass>.On<CRCaseClass.caseClassID.IsEqual<SPCRCase.caseClassID>>
			.LeftJoin<Contact>.On<Contact.contactID.IsEqual<SPCRCase.contactID>>
			.LeftJoin<CRContactClass>.On<Contact.classID.IsEqual<CRContactClass.classID>>
			.LeftJoin<Users>.On<Users.pKID.IsEqual<CR.Contact.userID>>
			.LeftJoin<SPCRActivity>.On<SPCRActivity.refNoteID.IsEqual<SPCRCase.noteID>
				.And<SPCRActivity.isPrivate.IsNotEqual<True>>>
			.LeftJoin<SMEmailBody>.On<SMEmailBody.refNoteID.IsEqual<SPCRActivity.noteID>>
			.Where<SPCRCase.customerID.IsInSequence<Restriction.PortalCustomers>
			.And<Brackets<CRCaseClass.isInternal.IsEqual<False>.Or<CRCaseClass.isInternal.IsNull>>>
			.And<Brackets<CRContactClass.isInternal.IsEqual<False>.Or<CRContactClass.isInternal.IsNull>>>
			.And<Not<Exists<SelectFrom<SPCRActivityAlias>
				.Where<SPCRActivityAlias.refNoteID.IsEqual<SPCRCase.noteID>
				.And<SPCRActivityAlias.isPrivate.IsNotEqual<True>>
				.And<SPCRActivityAlias.lastModifiedDateTime.IsGreater<SPCRActivity.lastModifiedDateTime>>>>>>>
			.OrderBy<SPCRCase.lastModifiedDateTime.Desc> // TODO: change order to combination of SPCRActivity.lastModifiedDateTime and SPCRCase.lastModifiedDateTime
			.View Cases;

		protected virtual IEnumerable cases()
		{
			var view = new PXView(this, false, Cases.View.BqlSelect);
			var cases = view.SelectWithViewContext();


			foreach (PXResult<SPCRCase, CRCaseClass, Contact, CRContactClass, Users, SPCRActivity, SMEmailBody> row in cases)
			{
				SPCRCase cRCase = row;
				SPCRActivity activity = row;
				CRCaseClass caseClass = row;
				Users userContact = row;
				SMEmailBody email = row;

				var message = cRCase.Description;
				if (activity.RefNoteID != null)
				{
					message = (activity.ClassID == CRActivityClass.Email) ? email.Body : activity.Body;
				}

				cRCase.LastMessage = PX.Data.Search.SearchService.Html2PlainText(message);

				SetVisible<SPCRCase.contactID>(Cases.Cache, cRCase, userContact.Username != this.Accessinfo.UserName);
			}

			return cases;
		}

		#endregion

		#region Action

		public PXAction<SPCRCase> ViewCase;
		[PXUIField(DisplayName = "View Case", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewCase(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<SPCaseMaint>();

			var current = new SelectFrom<CRCase>
				.Where<CRCase.caseCD.IsEqual<SPCRCase.caseCD.FromCurrent>>
				.View(this).SelectSingle();
			graph.CaseCurrent.Current = current;
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			return adapter.Get();
		}

		public PXAction<SPCRCase> NewCase;
		[PXUIField(DisplayName = "New Case", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable newCase(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<SPCaseMaint>();
			graph.Clear();
			var crCase = new CRCase
			{
				CustomerID = Accessinfo.BAccountID,
				IsActive = true
			};

			graph.Case.Current = crCase;
			graph.Case.Insert(crCase);
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			return adapter.Get();
		}
		#endregion

		#region CacheAttached

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Assigned To", IsReadOnly = true)]
		public void _(Events.CacheAttached<SPCRCase.ownerID> e) { }

		#endregion
	}

	public class SPCasesMaintExt : SPBaseExt<SPCasesMaint, SPCRCase>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}
	}
#nullable restore
}
