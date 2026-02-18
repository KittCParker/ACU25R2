using PX.Api;

namespace PX.Objects.EndpointAdapters
{
	[PXVersion("23.200.001", "Default")]
	internal class DefaultEndpointImplCR23 : DefaultEndpointImplCR22
	{
		public DefaultEndpointImplCR23(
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
