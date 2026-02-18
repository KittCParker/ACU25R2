using PX.Data;

namespace PX.Objects.EP
{
	public abstract class CrewTimeEntryGraph<TGraph, TPrimary> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TPrimary : class, IBqlTable, new()
	{
		public PXSelect<EPTimeActivitiesSummary> ActivitiesSummary;
		public PXSelect<EPWeeklyCrewTimeActivity> CrewActivitiesDocument;
	}
}
