using System;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.PJ.DrawingLogs.Descriptor;
using PX.Objects.PJ.DrawingLogs.PJ.DAC;
using PX.Objects.PJ.DrawingLogs.PJ.Descriptor;
using PX.Objects.PJ.DrawingLogs.PJ.Descriptor.DataView;
using PX.Objects.PJ.DrawingLogs.PJ.Services;
using PX.Objects.PJ.ProjectManagement.Descriptor;
using PX.Objects.PJ.ProjectManagement.PJ.GraphExtensions;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Services;
using PX.Objects.CS;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Objects.PJ.ProjectManagement.PJ.DAC;
using static PX.Objects.PJ.PhotoLogs.PJ.Graphs.PhotoLogSetupMaintExt;

namespace PX.Objects.PJ.DrawingLogs.PJ.GraphExtensions
{
    public class DrawingLogsSetupMaintExt : StatusSetupMaintBaseExt<ProjectManagementSetupMaint, DrawingLog, DrawingLogStatus>
    {
        public PXSelect<DrawingLogSetup> DrawingLogSetup;

        public DisciplinesOrderedSelect<DrawingLogSetup, DrawingLogDiscipline,
            OrderBy<Asc<DrawingLogDiscipline.sortOrder>>> DrawingLogDisciplines;

        public PXSelect<DrawingLogStatus> DrawingLogStatuses;

		/// <exclude/>
		[PXHidden]
		[PXBreakInheritance]
		public class DrawingLogsAttributeGroup : CSAttributeGroup { }

		public PXSelectJoin<DrawingLogsAttributeGroup,
            InnerJoin<CSAttribute, On<CSAttribute.attributeID, Equal<DrawingLogsAttributeGroup.attributeID>>>,
            Where<DrawingLogsAttributeGroup.entityType, Equal<DrawingLog.typeName>,
                And<DrawingLogsAttributeGroup.entityClassID, Equal<DrawingLog.drawingLogClassId>>>,
            OrderBy<Asc<DrawingLogsAttributeGroup.sortOrder>>> DrawingLogAttributes;

        private DrawingLogDataProvider drawingLogDataProvider;
        private CommonAttributesService<DrawingLogsAttributeGroup> commonAttributesService;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.constructionProjectManagement>();
		}

		public override void Initialize()
		{
			base.Initialize();

			drawingLogDataProvider = new DrawingLogDataProvider(Base);
			commonAttributesService = new CommonAttributesService<DrawingLogsAttributeGroup>(Base, DrawingLogAttributes);
		}

        protected override PXSelectBase<DrawingLogStatus> Statuses => DrawingLogStatuses;

        protected override string DocumentName => DrawingLogMessages.DrawingLogDocuments;

		public virtual void _(Events.RowInserted<ProjectManagementSetup> args)
		{
			DrawingLogSetup.Insert(new DrawingLogSetup());
		}

		public virtual void _(Events.RowPersisting<DrawingLogDiscipline> args)
        {
            var drawings =
                drawingLogDataProvider.GetDrawingLogs<DrawingLog.disciplineId>(args.Row.DrawingLogDisciplineId);
            if (args.Operation == PXDBOperation.Delete && drawings.Any())
            {
                throw new Exception(DrawingLogMessages.DisciplineAlreadyInUse);
            }
        }

        public virtual void _(Events.RowSelected<DrawingLogDiscipline> args)
        {
            if (args.Row?.IsDefault == true)
            {
                PXUIFieldAttribute.SetEnabled<DrawingLogDiscipline.name>(args.Cache, args.Row, false);
            }
        }

        public virtual void _(Events.RowInserting<DrawingLogsAttributeGroup> args)
        {
            commonAttributesService.InitializeInsertedAttribute<DrawingLog>(args.Row, Constants.DrawingLogClassId);
        }

        public virtual void _(Events.RowDeleting<DrawingLogsAttributeGroup> args)
        {
            commonAttributesService.DeleteAnswersIfRequired<DrawingLog>(args);
        }

        public virtual void _(Events.FieldSelecting<DrawingLogsAttributeGroup, DrawingLogsAttributeGroup.defaultValue> args)
        {
			if (args.Row is DrawingLogsAttributeGroup attributeGroup)
			{
				args.ReturnState = commonAttributesService.GetNewReturnState(args.ReturnState, attributeGroup);
			}
		}

        public virtual void _(Events.FieldDefaulting<DrawingLogDiscipline.sortOrder> args)
        {
            if (DrawingLogSetup.Current != null && args.Row is DrawingLogDiscipline)
            {
                var maxSortOrder = drawingLogDataProvider.GetDisciplineSortOrders().Max();
                args.NewValue = maxSortOrder + 1;
            }
        }

        public virtual void _(Events.RowDeleting<DrawingLogDiscipline> args)
        {
            if (args.Row.IsDefault.GetValueOrDefault())
            {
                throw new Exception(ProjectManagementMessages.SystemRecordCannotBeDeleted);
            }
            if (args.Row.IsActive.GetValueOrDefault())
            {
                throw new Exception(DrawingLogMessages.ActiveDisciplineCannotBeDeleted);
            }
            if (drawingLogDataProvider.GetDrawingLogs<DrawingLog.disciplineId>(args.Row.DrawingLogDisciplineId).Any())
            {
                throw new Exception(DrawingLogMessages.DisciplineAlreadyInUse);
            }
        }

        protected override IEnumerable<DrawingLog> GetDocuments(int? statusId)
        {
            return drawingLogDataProvider.GetDrawingLogs<DrawingLog.statusId>(statusId);
        }

        protected override DrawingLogStatus GetDefaultStatus()
        {
            return SelectFrom<DrawingLogStatus>
                .Where<DrawingLogStatus.isDefault.IsEqual<True>>.View.Select(Base);
        }
    }
}
