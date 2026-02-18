using PX.Api;

namespace PX.Objects.EndpointAdapters
{
	[PXVersion("22.200.001", "Default")]
	internal class DefaultEndpointImplCR22 : DefaultEndpointImplCR20
	{
		public DefaultEndpointImplCR22(
			CbApiWorkflowApplicator.CaseApplicator caseApplicator,
			CbApiWorkflowApplicator.OpportunityApplicator opportunityApplicator,
			CbApiWorkflowApplicator.LeadApplicator leadApplicator) 
			: base(
				caseApplicator,
				opportunityApplicator,
				leadApplicator)
		{
		}
	}
}
