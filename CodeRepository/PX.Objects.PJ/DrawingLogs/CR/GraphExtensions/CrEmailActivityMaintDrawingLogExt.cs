using System.Collections;
using PX.Objects.PJ.Common.GraphExtensions;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.SM;

namespace PX.Objects.PJ.DrawingLogs.CR.GraphExtensions
{
    public class CrEmailActivityMaintDrawingLogExt : PXGraphExtension<CrEmailActivityMaintExt, CREmailActivityMaint>
    {
        /// Overrides <seealso cref="CREmailActivityMaint.send(PXAdapter)"/>
        [PXOverride]
        public IEnumerable send(PXAdapter adapter,
            CrEmailActivityMaintExt.SendDelegate base_send) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            if (Base1.IsDrawingLogEmail())
            {
                Base.Persist();
                var graph = PXGraph.CreateInstance<UploadFileMaintenance>();
                Base1.EmailFileAttachService.AttachDrawingLogArchive(graph);
            }
            return base_send(adapter);
        }

        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.constructionProjectManagement>();
        }
    }
}
