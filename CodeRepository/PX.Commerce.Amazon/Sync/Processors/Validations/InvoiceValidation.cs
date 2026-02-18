using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Commerce.Amazon
{
	public class InvoiceValidation : BCBaseValidator, ILocalValidator
	{
        public int Priority { get { return 0; } }

		public void Validate(IProcessor iproc, ILocalEntity ilocal)
		{
			Validate<AmazonInvoiceProcessor, SalesInvoice>(iproc, ilocal, (processor, entity) =>
			{
				if (PXAccess.FeatureInstalled<FeaturesSet.advancedSOInvoices>() == false)
				{
					throw new PXException(AmazonMessages.CannotProcessBecauseofAdvancedSOInvoices, entity.ExternalRef.Value);
				}
			});
			
		}


	}
}
