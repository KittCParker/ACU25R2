using PX.Data;

namespace PX.Objects.PO.GraphExtensions.APReleaseProcessExt
{
	public class POLinePlanOpen : POReceiptEntryExt.POLinePlanOpen<AP.APReleaseProcess>
	{
		/// Overrides <seealso cref="AP.APReleaseProcess.PerformPersist"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void PerformPersist(PXGraph.IPersistPerformer persister)
		{
			persister.Insert(PlanCache);
			persister.Update(PlanCache);
			persister.Delete(PlanCache);
		}
	}
}
