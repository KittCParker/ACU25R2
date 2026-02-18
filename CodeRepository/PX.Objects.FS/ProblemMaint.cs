using PX.Data;

namespace PX.Objects.FS
{
    public class ProblemMaint : PXGraph<ProblemMaint>
    {
		public PXSave<FSProblem> Save;
		public PXCancel<FSProblem> Cancel;

		[PXImport(typeof(FSProblem))]
        public PXSelect<FSProblem> ProblemRecords;
    }
}
