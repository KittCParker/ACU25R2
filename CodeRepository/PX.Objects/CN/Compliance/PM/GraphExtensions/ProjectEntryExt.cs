using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CN.Compliance.CL.DAC;
using PX.Objects.CN.Compliance.CL.Graphs;
using PX.Objects.CN.Compliance.CL.Services;
using PX.Objects.CS;
using PX.Objects.PM;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.CN.Compliance.PM.GraphExtensions
{
    public abstract class ProjectEntryBaseExt<TProjectEntryGraph> : PXGraphExtension<ComplianceViewEntityExtension<TProjectEntryGraph, PMProject>, TProjectEntryGraph>
		where TProjectEntryGraph : ProjectEntryBase<TProjectEntryGraph>
	{
		[PXFilterable]
		[PXCopyPasteHiddenView]
        public PXSelect<ComplianceDocument,
            Where<ComplianceDocument.projectID, Equal<Current<PMProject.contractID>>>> ComplianceDocuments;

        public PXSelect<CSAttributeGroup,
            Where<CSAttributeGroup.entityType, Equal<ComplianceDocument.typeName>,
                And<CSAttributeGroup.entityClassID, Equal<ComplianceDocument.complianceClassId>>>> ComplianceAttributeGroups;

        public PXSelect<ComplianceAnswer> ComplianceAnswers;

		[PXCopyPasteHiddenView]
		public PXSelect<ComplianceDocumentBill> LinkToBills;

		private ComplianceDocumentService service;

        public override void Initialize()
        {
            base.Initialize();
            service = new ComplianceDocumentService(Base, ComplianceAttributeGroups, ComplianceDocuments,
                nameof(ComplianceDocuments));
			// Acuminator disable once PX1085 DatabaseQueriesInPXGraphInitialization [Justification]
			service.GenerateColumns(ComplianceDocuments.Cache, nameof(ComplianceAnswers));
            service.AddExpirationDateEventHandlers();
            ComplianceDocumentFieldVisibilitySetter.HideFieldsForProject(ComplianceDocuments.Cache);
        }

        public IEnumerable complianceDocuments()
        {
            var documents = GetComplianceDocuments().ToList();
            service.ValidateComplianceDocuments(null, documents, ComplianceDocuments.Cache);
            return documents;
        }

        public virtual void _(Events.RowUpdated<ComplianceDocument> args)
        {
            ComplianceDocuments.View.RequestRefresh();
        }

		protected virtual void PmProject_RowSelected(PXCache cache, PXRowSelectedEventArgs args,
			PXRowSelected baseHandler)
		{
			if (!(args.Row is PMProject))
			{
				return;
			}
			baseHandler(cache, args);
			ComplianceDocuments.Select();

			var isProjectClosed = ((PMProject)args.Row).Status == ProjectStatus.Closed;
			ComplianceDocuments.AllowInsert = !Base.Project.Cache.Inserted.Any_() && !isProjectClosed;
			ComplianceDocuments.AllowUpdate = !isProjectClosed;
			ComplianceDocuments.AllowDelete = !isProjectClosed;
        }

        protected virtual void _(Events.RowSelecting<PMProject> args)
        {
            var documents = GetComplianceDocuments();
            service?.ValidateComplianceDocuments(args.Cache, documents, ComplianceDocuments.Cache);
        }

        protected virtual void _(Events.RowDeleted<PMProject> args)
        {
            var project = args.Row;
            if (project == null)
            {
                return;
            }
            var documents = GetComplianceDocuments();
            foreach (var document in documents)
            {
                document.ProjectID = null;
                ComplianceDocuments.Update(document);
            }
        }

        protected virtual void _(Events.RowSelected<ComplianceDocument> args)
        {
            service.UpdateExpirationIndicator(args.Row);

			if (args.Row != null)
			{
				ComplianceDocument lw = args.Row;

				ComplianceAttributeType lwType = PXSelect<ComplianceAttributeType,
					Where<ComplianceAttributeType.type, Equal<Required<ComplianceAttributeType.type>>>>.Select(Base, ComplianceDocumentType.LienWaiver);

				if (lw.DocumentType == lwType.ComplianceAttributeTypeID && lw.ThroughDate != null
						&& lw.ThroughDate < Base.Accessinfo.BusinessDate && lw.Received != true)
				{
					Vendor vendor = PXSelect<Vendor, Where<Vendor.bAccountID, Equal<Required<Vendor.bAccountID>>>>.Select(Base, lw.VendorID);

					args.Cache.RaiseExceptionHandling<ComplianceDocument.throughDate>(lw, lw.ThroughDate,
						new PXSetPropertyException<ComplianceDocument.throughDate>(Descriptor.ComplianceMessages.LienWaiver.OutstandingLienWaiver, PXErrorLevel.Warning, vendor.AcctName));
				}
			}
		}
        protected virtual void _(Events.RowInserting<ComplianceDocument> args)
        {
            var project = Base.Project.Current;
            var complianceDocument = args.Row;
            if (project != null && complianceDocument != null)
            {
                FillProjectInfo(complianceDocument, project);
            }
        }

        private void FillProjectInfo(ComplianceDocument complianceDocument, PMProject project)
        {
            complianceDocument.ProjectID = project.ContractID;
            complianceDocument.CustomerID = project.CustomerID;
            complianceDocument.CustomerName = GetCustomerName(complianceDocument.CustomerID);
        }

        private IEnumerable<ComplianceDocument> GetComplianceDocuments()
        {
            if (Base.Project.Current != null)
            {
                using (new PXConnectionScope())
                {
                    return new PXSelect<ComplianceDocument,
                        Where<ComplianceDocument.projectID,
                            Equal<Required<PMProject.contractID>>>>(Base)
                        .Select(Base.Project.Current.ContractID).FirstTableItems.ToList();
                }
            }
            return new PXResultset<ComplianceDocument>().FirstTableItems.ToList();
        }

        private string GetCustomerName(int? customerId)
        {
            if (!customerId.HasValue)
            {
                return null;
            }
            Customer customer = PXSelect<Customer,
                Where<Customer.bAccountID, Equal<Required<Customer.bAccountID>>>>.Select(Base, customerId);
            return customer?.AcctName;
        }

    }

	public class ProjectEntryExt : ProjectEntryBaseExt<ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>();
		}
	}

	public class ProjectOverviewExt : ProjectEntryBaseExt<ProjectOverview>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>();
		}

		public PXAction<PMProject> openCompliance;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable OpenCompliance(PXAdapter adapter)
		{
			ComplianceDocumentEntry graph = PXGraph.CreateInstance<ComplianceDocumentEntry>();
			ProjectAccountingService.NavigateToView(graph, "Documents", "", DataViewFilter.Create(nameof(ComplianceDocument.projectID), PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		protected override void _(Events.RowSelected<ComplianceDocument> e)
		{
			// Acuminator disable once PX1049 DatabaseQueriesInRowSelected [Justification]
			base._(e);

			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}
	}
}
