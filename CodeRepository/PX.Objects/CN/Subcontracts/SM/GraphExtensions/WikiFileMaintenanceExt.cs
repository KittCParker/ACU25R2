using System;
using System.Collections;
using PX.Data;
using PX.Objects.CN.Subcontracts.SC.Graphs;
using PX.Objects.CN.Subcontracts.SM.Descriptor;
using PX.Objects.CS;
using PX.Objects.PO;
using PX.SM;

namespace PX.Objects.CN.Subcontracts.SM.GraphExtensions
{
    public class WikiFileMaintenanceExt : PXGraphExtension<WikiFileMaintenance>
    {
	    public static bool IsActive()
	    {
		    return PXAccess.FeatureInstalled<FeaturesSet.construction>();
	    }

		public PXSelect<NoteDoc> Entities;
        public PXAction<UploadFileWithIDSelector> ViewEntityGraph;

        private EntityHelper entityHelper;

        public override void Initialize()
        {
            entityHelper = new EntityHelper(Base);
        }

	    internal protected IEnumerable entitiesRecords()
	    {
		    foreach (NoteDoc noteDocument in Base.entitiesRecords())
		    {
			    UpdateNoteDocumentForSubcontract(noteDocument);
			    yield return noteDocument;
		    }
		}

        /// Overrides <seealso cref="WikiFileMaintenance.viewEntity(PXAdapter)"/>
        [PXOverride]
        public IEnumerable viewEntity(PXAdapter adapter,
            Func<PXAdapter, IEnumerable> base_viewEntity)
        {
            if (Entities.Current != null)
            {
                var commitment = GetCommitment(Entities.Current);
                if (commitment?.OrderType == POOrderType.RegularSubcontract)
                {
                    RedirectToSubcontractEntry(commitment);
                }
            }
			return base_viewEntity(adapter);
		}

        private static void RedirectToSubcontractEntry(POOrder subcontract)
        {
            var graph = PXGraph.CreateInstance<SubcontractEntry>();
            graph.Document.Current = subcontract;
            throw new PXRedirectRequiredException(graph, string.Empty)
            {
                Mode = PXBaseRedirectException.WindowMode.NewWindow
            };
        }

        private void UpdateNoteDocumentForSubcontract(NoteDoc noteDocument)
        {
            var commitment = GetCommitment(noteDocument);
            if (commitment?.OrderType == POOrderType.RegularSubcontract)
            {
                noteDocument.EntityName = Constants.SubcontractTypeName;
                noteDocument.EntityRowValues = GetRewrittenEntityRowValues(commitment);
            }
        }

        private string GetRewrittenEntityRowValues(POOrder subcontract)
        {
            var cache = Base.Caches<POOrder>();
            PXUIFieldAttribute.SetVisibility<POOrder.orderType>(cache, null, PXUIVisibility.Invisible);
            var description = entityHelper.DescriptionEntity(typeof(POOrder), subcontract);
            PXUIFieldAttribute.SetVisibility<POOrder.orderType>(cache, null, PXUIVisibility.SelectorVisible);
            return description;
        }

        private POOrder GetCommitment(NoteDoc noteDocument)
        {
            var query = new PXSelect<POOrder,
                Where<POOrder.noteID, Equal<Required<POOrder.noteID>>>>(Base);
            return query.SelectSingle(noteDocument.NoteID);
        }
    }
}
