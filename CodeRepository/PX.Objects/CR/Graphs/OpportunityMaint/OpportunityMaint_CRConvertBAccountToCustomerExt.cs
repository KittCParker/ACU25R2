using PX.Data;
using PX.Objects.CR.Extensions.CRConvertLinkedEntityActions;

namespace PX.Objects.CR.OpportunityMaint_Extensions
{
	/// <inheritdoc/>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class OpportunityMaint_CRConvertBAccountToCustomerExt : CRConvertBAccountToCustomerExt<OpportunityMaint, CROpportunity>
	{
		public override void Initialize()
		{
			base.Initialize();

			Addresses = new PXSelectExtension<CR.Extensions.CRCreateActions.DocumentAddress>(Base.Opportunity_Address);
			Contacts = new PXSelectExtension<CR.Extensions.CRCreateActions.DocumentContact>(Base.Opportunity_Contact);
		}

		protected override DocumentMapping GetDocumentMapping()
		{
			return new DocumentMapping(typeof(CROpportunity)) { RefContactID = typeof(CROpportunity.contactID) };
		}
		protected override DocumentContactMapping GetDocumentContactMapping()
		{
			return new DocumentContactMapping(typeof(CRContact));
		}
		protected override DocumentAddressMapping GetDocumentAddressMapping()
		{
			return new DocumentAddressMapping(typeof(CRAddress));
		}
	}
}
