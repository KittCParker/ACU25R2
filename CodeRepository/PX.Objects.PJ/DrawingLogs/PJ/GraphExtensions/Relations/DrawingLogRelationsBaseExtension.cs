using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using PX.Objects.PJ.Common.Descriptor;
using PX.Objects.PJ.DrawingLogs.Descriptor;
using PX.Objects.PJ.DrawingLogs.PJ.DAC;
using PX.Objects.PJ.ProjectManagement.PJ.DAC;
using PX.Objects.PJ.ProjectsIssue.PJ.DAC;
using PX.Objects.PJ.ProjectsIssue.PJ.Descriptor.Attributes;
using PX.Objects.PJ.RequestsForInformation.PJ.DAC;
using PX.Objects.PJ.RequestsForInformation.PJ.Descriptor.Attributes;
using PX.Api;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.PJ.Common.Mappers;
using PX.Objects.PM;

namespace PX.Objects.PJ.DrawingLogs.PJ.GraphExtensions.Relations
{
    public abstract class DrawingLogRelationsBaseExtension<TGraph> : PXGraphExtension<TGraph>
        where TGraph : PXGraph, new()
    {
        [PXCopyPasteHiddenView]
        public PXSelect<LinkedDrawingLogRelation> LinkedDrawingLogRelations;

        public PXSelect<RequestForInformationDrawingLog> RequestForInformationDrawingLog;
        public PXSelect<ProjectIssueDrawingLog> ProjectIssueDrawingLog;

        private IMapper mapper;

        protected IMapper Mapper => mapper ?? (mapper = CreateMapper());

        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.constructionProjectManagement>();
        }

        public List<LinkedDrawingLogRelation> linkedDrawingLogRelations()
        {
            var relations = GetLinkedDrawingLogRelations();
            InitializeRelationsInCache(relations, LinkedDrawingLogRelations.Cache);
            return new List<LinkedDrawingLogRelation>((IEnumerable<LinkedDrawingLogRelation>) LinkedDrawingLogRelations.Cache.Cached);
        }

        public virtual void _(Events.RowPersisted<DrawingLog> args)
        {
            var drawingLog = args.Row;
            if (args.Cache.GetOriginal(drawingLog) is DrawingLog originalDrawingLog)
            {
                UnLinkRelationsIfRequired(drawingLog, originalDrawingLog);
            }
        }

        protected void UnLinkRelations(List<DrawingLogRelation> selectedRelations)
        {
            DeleteDrawingLogReference(selectedRelations, GetRequestForInformationReferences);
            DeleteDrawingLogReference(selectedRelations, GetProjectIssueReferences);
            selectedRelations.ForEach(DeleteRelationsFromCache);
            Base.Caches<DrawingLog>().IsDirty = true;
        }

        protected void ClearCache<TEntity>()
        {
            Base.Caches[typeof(TEntity)].Clear();
            Base.Caches[typeof(TEntity)].ClearQueryCache();
        }

        protected static void InitializeRelationsInCache<TEntity>(IEnumerable<TEntity> relations, PXCache cache)
        {
            relations.ForEach(entity => cache.SetStatus(entity, PXEntryStatus.Held));
        }

        protected static List<Guid?> GetSelectedDocumentIds(List<DrawingLogRelation> selectedRelations,
            string documentType)
        {
            return selectedRelations
                .Where(relation => relation.DocumentType == documentType)
                .Select(relation => relation.DocumentId).ToList();
        }

        protected List<TEntity> GetDrawingLogRelation<TEntity>(
            List<RequestForInformation> requestForInformation, List<ProjectIssue> projectIssues)
        {
            var linkedRelations = requestForInformation.Select(Mapper.Map<TEntity>).ToList();
            linkedRelations.AddRange(projectIssues.Select(Mapper.Map<TEntity>));
            return linkedRelations;
        }

        protected abstract DrawingLog GetCurrentDrawingLog();

        protected abstract WebDialogResult ShowConfirmationDialog(string message);

        private static IMapper CreateMapper()
        {
            var configuration = new MapperConfiguration(cfg => cfg.AddProfile<DrawingLogRelationMapperProfile>());
            return configuration.CreateMapper();
        }

        private List<RequestForInformationDrawingLog> GetRequestForInformationReferences(
            List<DrawingLogRelation> selectedRelations)
        {
            var selectedDocumentIds = GetSelectedDocumentIds(selectedRelations,
                CacheNames.RequestForInformation);
            return GetRequestForInformationReferences(selectedDocumentIds);
        }

        private List<ProjectIssueDrawingLog> GetProjectIssueReferences(
            List<DrawingLogRelation> selectedLinkedRelations)
        {
            var selectedDocumentIds = GetSelectedDocumentIds(selectedLinkedRelations,
                CacheNames.ProjectIssue);
            return GetProjectIssueReferences(selectedDocumentIds);
        }

        private List<RequestForInformationDrawingLog> GetRequestForInformationReferences(
            List<Guid?> documentIds)
        {
			var drawingLogId = GetCurrentDrawingLog().DrawingLogId;

			var requestForInformationIds = RequestForInformationDrawingLog.Select().FirstTableItems
				.Where(reference => reference.DrawingLogId == drawingLogId)
				.Select(rfi => rfi.RequestForInformationId).ToArray();

			var requestsForInformation = SelectFrom<RequestForInformation>
				.Where<RequestForInformation.requestForInformationId.IsIn<P.AsInt>
					.And<RequestForInformation.noteID.IsIn<P.AsGuid>>>
				.View.Select(Base, requestForInformationIds, documentIds).Cast<RequestForInformation>()
				.Select(rfi => new RequestForInformationDrawingLog()
				{
					RequestForInformationId = rfi.RequestForInformationId,
					DrawingLogId = drawingLogId
				});

			return requestsForInformation.ToList();
		}

        private List<RequestForInformation> GetLinkedRequestsForInformation()
        {
			var requestForInformationIds = RequestForInformationDrawingLog.Select().FirstTableItems
				.Where(reference => reference.DrawingLogId == GetCurrentDrawingLog().DrawingLogId)
				.Select(rfi => rfi.RequestForInformationId).ToArray();

			return SelectFrom<RequestForInformation>
				.InnerJoin<PMProject>
					.On<RequestForInformation.projectId.IsEqual<PMProject.contractID>>
				.Where<RequestForInformation.requestForInformationId.IsIn<P.AsInt>
					.And<RequestForInformation.status.IsNotEqual<P.AsString>>>
				.View.Select(Base, requestForInformationIds, RequestForInformationStatusAttribute.ClosedStatus)
				.Cast<RequestForInformation>().ToList();
		}

        private List<LinkedDrawingLogRelation> GetLinkedDrawingLogRelations()
        {
            var existingRelations = GetExistingLinkedDrawingLogRelations();
            LinkedDrawingLogRelations.Cache.Cached.Select<LinkedDrawingLogRelation>()
                .Where(relation => LinkedDrawingLogRelations.Cache.GetStatus(relation) == PXEntryStatus.Held)
                .ForEach(relation => RefreshCachedRelation(existingRelations, relation));
            return existingRelations;
        }

        private void RefreshCachedRelation(List<LinkedDrawingLogRelation> existingRelations,
            LinkedDrawingLogRelation linkedRelation)
        {
            var existingRelation = existingRelations
                .SingleOrDefault(relation => relation.DocumentId == linkedRelation.DocumentId);
            if (existingRelation != null)
            {
                Mapper.Map(existingRelation, linkedRelation);
            }
            else
            {
                LinkedDrawingLogRelations.Cache.Remove(linkedRelation);
            }
        }

        private List<LinkedDrawingLogRelation> GetExistingLinkedDrawingLogRelations()
        {
            if (GetCurrentDrawingLog() == null)
            {
                return new List<LinkedDrawingLogRelation>();
            }
            var requestsForInformation = GetLinkedRequestsForInformation();
            var projectIssues = GetLinkedProjectIssueDrawingLog();
            return GetDrawingLogRelation<LinkedDrawingLogRelation>(requestsForInformation, projectIssues);
        }

        private void DeleteDrawingLogReference<TEntity>(List<DrawingLogRelation> selectedRelations,
            Func<List<DrawingLogRelation>, List<TEntity>> getDrawingLogReference)
        {
            var drawingLogReference = getDrawingLogReference(selectedRelations);
			foreach (var item in drawingLogReference)
			{
				Base.Caches[typeof(TEntity)].Delete(item);
			}
        }

        private void DeleteRelationsFromCache(DrawingLogRelation relation)
        {
            LinkedDrawingLogRelations.Cache.Remove(relation);
        }

        private List<ProjectIssue> GetLinkedProjectIssueDrawingLog()
        {
			var projectIssueIds = ProjectIssueDrawingLog.Select().FirstTableItems
				.Where(reference => reference.DrawingLogId == GetCurrentDrawingLog().DrawingLogId)
				.Select(projectIssue => projectIssue.ProjectIssueId).ToArray();

			return SelectFrom<ProjectIssue>
				.InnerJoin<PMProject>
					.On<ProjectIssue.projectId.IsEqual<PMProject.contractID>>
				.Where<ProjectIssue.projectIssueId.IsIn<P.AsInt>
					.And<ProjectIssue.status.IsNotEqual<P.AsString>>>
				.View.Select(Base, projectIssueIds, ProjectIssueStatusAttribute.Closed)
				.Cast<ProjectIssue>().ToList();
		}

        private List<ProjectIssueDrawingLog> GetProjectIssueReferences(List<Guid?> documentIds)
        {
			var drawingLogId = GetCurrentDrawingLog().DrawingLogId;

			var projectIssueIds = ProjectIssueDrawingLog.Select().FirstTableItems
				.Where(reference => reference.DrawingLogId == drawingLogId)
				.Select(projectIssue => projectIssue.ProjectIssueId).ToArray();

			var projectIssues = SelectFrom<ProjectIssue>
				.Where<ProjectIssue.projectIssueId.IsIn<P.AsInt>
					.And<ProjectIssue.noteID.IsIn<P.AsGuid>>>
				.View.Select(Base, projectIssueIds, documentIds).Cast<ProjectIssue>()
				.Select(projectIssue => new ProjectIssueDrawingLog()
				{
					ProjectIssueId = projectIssue.ProjectIssueId,
					DrawingLogId = drawingLogId
				}).ToList();

			return projectIssues;
		}

        private void UnLinkRelationsIfRequired(IProjectManagementDocumentBase drawingLog,
            IProjectManagementDocumentBase originalDrawingLog)
        {
            if (ShouldUnlinkRelations(originalDrawingLog, drawingLog))
            {
                var relations = LinkedDrawingLogRelations.Select().FirstTableItems
                    .Select(Mapper.Map<DrawingLogRelation>).ToList();
                UnLinkRelations(relations);
            }
        }

        private bool ShouldUnlinkRelations(IProjectManagementDocumentBase originalDrawingLog,
            IProjectManagementDocumentBase drawingLog)
        {
            if (Base.HasErrors() || originalDrawingLog == null || !LinkedDrawingLogRelations.Any()
                || originalDrawingLog.ProjectId == drawingLog.ProjectId)
            {
                return false;
            }
            return ShowConfirmationDialog(DrawingLogMessages.UnlinkRelationIfProjectChanged).IsPositive();
        }
    }
}
