using System.Collections.Generic;
using PX.Objects.PJ.PhotoLogs.Descriptor;
using PX.Objects.PJ.PhotoLogs.PJ.DAC;
using PX.Objects.PJ.PhotoLogs.PJ.Services;
using PX.Objects.PJ.ProjectManagement.PJ.GraphExtensions;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Services;
using PX.Objects.CS;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Objects.PJ.ProjectManagement.PJ.DAC;

namespace PX.Objects.PJ.PhotoLogs.PJ.Graphs
{
    public class PhotoLogSetupMaintExt : StatusSetupMaintBaseExt<ProjectManagementSetupMaint, PhotoLog, PhotoLogStatus>
    {
        public SelectFrom<PhotoLogSetup>.View PhotoLogSetup;
        public SelectFrom<PhotoLogStatus>.View PhotoLogStatuses;

		/// <exclude/>
		[PXHidden]
		[PXBreakInheritance]
		public class PhotoLogAttributeGroup : CSAttributeGroup { }

        public SelectFrom<PhotoLogAttributeGroup>
            .InnerJoin<CSAttribute>.On<CSAttribute.attributeID.IsEqual<PhotoLogAttributeGroup.attributeID>>
            .Where<PhotoLogAttributeGroup.entityType.IsEqual<Photo.typeName>
                .And<PhotoLogAttributeGroup.entityClassID.IsEqual<Photo.photoClassId>>>
            .OrderBy<Asc<PhotoLogAttributeGroup.sortOrder>>.View PhotoLogAttributes;

        private CommonAttributesService<PhotoLogAttributeGroup> commonAttributesService;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.constructionProjectManagement>();
		}

		public override void Initialize()
		{
			base.Initialize();

			commonAttributesService = new CommonAttributesService<PhotoLogAttributeGroup>(Base, PhotoLogAttributes);
		}

		[InjectDependency]
        public IPhotoLogDataProvider PhotoLogDataProvider
        {
            get;
            set;
        }

        protected override PXSelectBase<PhotoLogStatus> Statuses => PhotoLogStatuses;

        protected override string DocumentName => PhotoLogMessages.PhotoLogs;

		public virtual void _(Events.RowInserted<ProjectManagementSetup> args)
		{
			PhotoLogSetup.Insert(new PhotoLogSetup());
		}

		public virtual void _(Events.RowInserting<PhotoLogAttributeGroup> args)
        {
            commonAttributesService.InitializeInsertedAttribute<Photo>(args.Row, Constants.PhotoClassId);
        }

        public virtual void _(Events.RowDeleting<PhotoLogAttributeGroup> args)
        {
            commonAttributesService.DeleteAnswersIfRequired<Photo>(args);
        }

        public virtual void _(Events.FieldSelecting<PhotoLogAttributeGroup, PhotoLogAttributeGroup.defaultValue> args)
        {
			if (args.Row is PhotoLogAttributeGroup attributeGroup)
			{
				args.ReturnState = commonAttributesService.GetNewReturnState(args.ReturnState, attributeGroup);
			}
        }

        protected override IEnumerable<PhotoLog> GetDocuments(int? statusId)
        {
            return PhotoLogDataProvider.GetPhotoLogs(statusId);
        }

        protected override PhotoLogStatus GetDefaultStatus()
        {
            return PhotoLogDataProvider.GetDefaultStatus();
        }
    }
}
