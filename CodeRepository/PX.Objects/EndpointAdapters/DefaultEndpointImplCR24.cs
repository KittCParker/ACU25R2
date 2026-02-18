using PX.Api;

namespace PX.Objects.EndpointAdapters
{
	[PXVersion("24.200.001", "Default")]
	internal class DefaultEndpointImplCR24 : DefaultEndpointImplCR23
	{
		public DefaultEndpointImplCR24(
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
