using PX.Api;

namespace PX.Objects.EndpointAdapters
{
	[PXVersion("25.200.001", "Default")]
	internal class DefaultEndpointImplCR25 : DefaultEndpointImplCR24
	{
		public DefaultEndpointImplCR25(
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
