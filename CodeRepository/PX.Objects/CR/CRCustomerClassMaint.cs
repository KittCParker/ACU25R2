using PX.Data;
using PX.Data.BQL;
using PX.Objects.CA;
using PX.Objects.CR.DAC;
using PX.Objects.CS;
using PX.SM;

namespace PX.Objects.CR
{
	/// <exclude/>
	public class CRCustomerClassMaint : PXGraph<CRCustomerClassMaint, CRCustomerClass>
	{
		[PXViewName(Messages.CustomerClass)]
		public PXSelect<CRCustomerClass> CustomerClass;

		[PXHidden]
		public PXSelect<CRCustomerClass,
				Where<CRCustomerClass.cRCustomerClassID, Equal<Current<CRCustomerClass.cRCustomerClassID>>>>
			CustomerClassCurrent;

		[PXViewName(Messages.Attributes)]
        public CSAttributeGroupList<CRCustomerClass, BAccount> Mapping;

        public CRClassNotificationSourceList<CRCustomerClass.cRCustomerClassID, CRNotificationSource.bAccount> NotificationSources;

        public PXSelect<NotificationRecipient,
            Where<NotificationRecipient.refNoteID, IsNull,
              And<NotificationRecipient.sourceID, Equal<Optional<NotificationSource.sourceID>>>>> NotificationRecipients;

        [PXHidden]
		public PXSelect<CRSetup> Setup;

        #region Cache Attached

        #region NotificationSource

        [PXSelector(typeof(Search<NotificationSetup.setupID,
            Where<NotificationSetup.sourceCD, Equal<CRNotificationSource.bAccount>>>),
			DescriptionField = typeof(NotificationSetup.notificationCD),
			SelectorMode = PXSelectorMode.DisplayModeText | PXSelectorMode.NoAutocomplete)]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        protected virtual void NotificationSource_SetupID_CacheAttached(PXCache sender)
        {
        }

        [PXDefault(typeof(CRCustomerClass.cRCustomerClassID))]
        [PXParent(typeof(Select2<CRCustomerClass,
            InnerJoin<NotificationSetup, On<NotificationSetup.setupID, Equal<Current<NotificationSource.setupID>>>>,
            Where<CRCustomerClass.cRCustomerClassID, Equal<Current<NotificationSource.classID>>>>))]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        protected virtual void NotificationSource_ClassID_CacheAttached(PXCache sender)
        {
        }

        [PXSelector(typeof(Search<SiteMap.screenID,
			Where<SiteMap.screenID.IsLike<PXModule.cr_>.And<Brackets<SiteMap.url.IsLike<urlReports>.Or<SiteMap.url.IsLike<PX.Objects.Common.urlReportsInNewUi>>>>>,
			OrderBy<Asc<SiteMap.screenID>>>), typeof(SiteMap.screenID), typeof(SiteMap.title),
			Headers = new string[] { CA.Messages.ReportID, CA.Messages.ReportName },
            DescriptionField = typeof(SiteMap.title))]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        protected virtual void NotificationSource_ReportID_CacheAttached(PXCache sender)
        {
        }

        #endregion

        #region NotificationRecipient

        [PXDefault]
        [CRMContactType.List]
        [PXCheckDistinct(typeof(NotificationRecipient.contactID),
            Where = typeof(Where<NotificationRecipient.refNoteID, IsNull, And<NotificationRecipient.sourceID, Equal<Current<NotificationRecipient.sourceID>>>>))]
        [PXMergeAttributes(Method = MergeMethod.Merge)]
        protected virtual void NotificationRecipient_ContactType_CacheAttached(PXCache sender)
        {
        }

        #endregion

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Currency")]
		protected virtual void _(Events.CacheAttached<CRCustomerClass.curyID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Attribute")]
		protected virtual void _(Events.CacheAttached<CSAttributeGroup.attributeID> e) { }

		#endregion

        protected virtual void CRCustomerClass_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			var row = e.Row as CRCustomerClass;
			if (row == null) return;
			
			Delete.SetEnabled(CanDelete(row));
		}

		protected virtual void _(Events.FieldVerifying<CRCustomerClass, CRCustomerClass.defaultOwner> e)
		{
			var row = e.Row;
			if (row == null) return;

			if (e.NewValue == null)
				e.NewValue = row.DefaultOwner ?? CRDefaultOwnerAttribute.DoNotChange;
		}

		protected virtual void _(Events.FieldUpdated<CRCustomerClass, CRCustomerClass.defaultOwner> e)
		{
			var row = e.Row;
			if (row == null || e.NewValue == e.OldValue)
				return;

			row.DefaultAssignmentMapID = null;
		}

		protected virtual void CRCustomerClass_RowDeleted(PXCache sender, PXRowDeletedEventArgs e)
		{
			var row = e.Row as CRCustomerClass;
			if (row == null) return;
			
			CRSetup s = Setup.Select();

			if (s != null && s.DefaultCustomerClassID == row.CRCustomerClassID)
			{
				s.DefaultCustomerClassID = null;
				Setup.Update(s);
			}
		}

		protected virtual void CRCustomerClass_RowDeleting(PXCache sender, PXRowDeletingEventArgs e)
		{
			var row = e.Row as CRCustomerClass;
			if (row == null) return;
			
			if (!CanDelete(row))
			{
				throw new PXException(Messages.RecordIsReferenced);
			}
		}

		private bool CanDelete(CRCustomerClass row)
		{
			if (row != null)
			{
				BAccount c = PXSelect<BAccount, 
					Where<BAccount.classID, Equal<Required<BAccount.classID>>>>.
					SelectWindowed(this, 0, 1, row.CRCustomerClassID);
				if (c != null)
				{
					return false;
				}
			}

			return true;
		}
	}
}
