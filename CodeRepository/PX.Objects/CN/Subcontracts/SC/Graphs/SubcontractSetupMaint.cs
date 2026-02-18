using System.Collections;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Helpers;
using PX.Objects.CN.Common.Services;
using PX.Objects.CN.Subcontracts.PO.CacheExtensions;
using PX.Objects.CN.Subcontracts.SC.DAC;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.PO;
using CRMessages = PX.Objects.CR.Messages;
using Messages = PX.Objects.CN.Subcontracts.SC.Descriptor.Messages;

namespace PX.Objects.CN.Subcontracts.SC.Graphs
{
    public class SubcontractSetupMaint : POSetupMaint
    {
		#region DAC overrides

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(
			typeof(Search<
				EPAssignmentMap.assignmentMapID,
				Where<
					EPAssignmentMap.entityType, Equal<AssignmentMapType.AssignmentMapTypePurchaseOrder>,
					And<EPAssignmentMap.mapType, NotEqual<EPMapType.assignment>>>>),
			DescriptionField = typeof(EPAssignmentMap.name),
			SelectorMode = PXSelectorMode.DisplayModeText)]
		protected virtual void _(Events.CacheAttached<POSetupApproval.assignmentMapID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(PX.SM.Notification.notificationID),
			DescriptionField = typeof(PX.SM.Notification.name),
			SelectorMode = PXSelectorMode.DisplayModeText)]
		protected virtual void _(Events.CacheAttached<POSetupApproval.assignmentNotificationID> e) { } 
		#endregion

		public PXSelectJoin<CSAnswers,
            RightJoin<POOrder, On<CSAnswers.refNoteID, Equal<POOrder.noteID>>>> Answers;

		public SelectFrom<CSAttributeGroup>
			.InnerJoin<CSAttribute>
				.On<CSAttribute.attributeID.IsEqual<CSAttributeGroup.attributeID>>
			.Where<CSAttributeGroup.entityClassID.IsEqual<PoOrderExt.subcontractClass>
				.And<CSAttributeGroup.entityType.IsEqual<PoOrderExt.pOOrderExtTypeName>>>
			.View Attributes;

		public new CRNotificationSetupList<SubcontractNotification> Notifications;

        public new PXSelect<NotificationSetupRecipient,
            Where<NotificationSetupRecipient.setupID, Equal<Current<SubcontractNotification.setupID>>>> Recipients;

        public PXSetup<POSetup> PurchaseOrderSetup;

		private CommonAttributesService<CSAttributeGroup> commonAttributesService;

		public SubcontractSetupMaint()
        {
            FeaturesSetHelper.CheckConstructionFeature();
            var dummy = PurchaseOrderSetup.Current;
			commonAttributesService = new CommonAttributesService<CSAttributeGroup>(this, Attributes);
		}

		public IEnumerable setup()
        {
            return PXSelect<POSetup>.Select(this).FirstTableItems.Select(UpdateSubcontractSetupStatusIfRequired);
        }

        public override void Persist()
        {
            if (SetupApproval.Current != null
                && SetupApproval.Current.AssignmentMapID == null
                && SetupApproval.Current.AssignmentNotificationID == null)
            {
                SetupApproval.Delete(SetupApproval.Current);
            }
            base.Persist();
        }

		public virtual void _(Events.FieldSelecting<CSAttributeGroup.defaultValue> e)
		{
			if (e.Row is CSAttributeGroup attributeGroup)
			{
				e.ReturnState = commonAttributesService.GetNewReturnState(e.ReturnState, attributeGroup);
			}
		}

		public virtual void _(Events.RowInserting<POSetupApproval> args)
        {
            args.Row.OrderType = POOrderType.RegularSubcontract;
        }

        public virtual void _(Events.RowInserting<CSAttributeGroup> args)
        {
            args.Row.EntityClassID = Messages.SubcontractClassId;
            args.Row.EntityType = typeof(PoOrderExt).FullName;
        }

        public virtual void _(Events.RowDeleting<CSAttributeGroup> args)
        {
            var attributeGroup = args.Row;
            if (attributeGroup == null)
            {
                return;
            }
            if (attributeGroup.IsActive == true)
            {
                throw new PXSetPropertyException(CRMessages.AttributeCannotDeleteActive);
            }
            if (IsDeleteConfirmed())
            {
                DeleteAnswers(attributeGroup.AttributeID);
            }
            else
            {
                args.Cancel = true;
            }
        }

        private void DeleteAnswers(string attributeId)
        {
            foreach (var answer in Answers.SelectMain().Where(a => a.AttributeID == attributeId))
            {
                Answers.Cache.Delete(answer);
            }
        }

        private bool IsDeleteConfirmed()
        {
            return Attributes.Ask(Messages.AttributeDeleteWarningHeader,
                CRMessages.AttributeDeleteWarning, MessageButtons.OKCancel) == WebDialogResult.OK;
        }

        private POSetup UpdateSubcontractSetupStatusIfRequired(POSetup setup)
        {
	        PoSetupExt poSetupExt = Setup.Cache.GetExtension<PoSetupExt>(setup);
            if (!poSetupExt.IsSubcontractSetupSaved.GetValueOrDefault())
            {
                poSetupExt.IsSubcontractSetupSaved = true;

                Setup.Cache.SetDefaultExt<PoSetupExt.requireSubcontractControlTotal>(setup);
                Setup.Cache.SetDefaultExt<PoSetupExt.subcontractNumberingID>(setup);
                
                Setup.Cache.Update(setup);
            }
            return setup;
        }
    }
}
