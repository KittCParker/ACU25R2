using System;
using PX.Data;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CN.ProjectAccounting.PM.Services;

namespace PX.Objects.CN.ProjectAccounting.PM.Descriptor.Attributes
{
    public class ProjectTaskTypeValidationAttribute : PXEventSubscriberAttribute, IPXRowPersistingSubscriber
    {
        private IProjectTaskDataProvider projectTaskDataProvider;

        public Type ProjectIdField
        {
            get;
            set;
        }

		public Type ProjectTaskIdField
		{
			get;
			set;
		}

		public string WrongProjectTaskType
        {
            get;
            set;
        }

        public string Message
        {
            get;
            set;
        }

        public void RowPersisting(PXCache cache, PXRowPersistingEventArgs args)
        {
            if (cache.GetValue(args.Row, ProjectIdField) is int projectId &&
				cache.GetValue(args.Row, _FieldName) is int projectTaskId)
            {
                ValidateProjectTaskType(cache, args.Row, projectId, projectTaskId);
            }
        }

        private void ValidateProjectTaskType(PXCache cache, object row, int? projectId, int? projectTaskId)
        {
            projectTaskDataProvider = cache.Graph.GetService<IProjectTaskDataProvider>();
            var projectTask = projectTaskDataProvider.GetProjectTask(cache.Graph, projectId, projectTaskId);
            if (projectTask != null)
            {
                if (projectTask.Type == WrongProjectTaskType)
                {
                    cache.RaiseException(_FieldName, row, Message, projectTask.TaskCD);
                }
            }
        }
    }
}
