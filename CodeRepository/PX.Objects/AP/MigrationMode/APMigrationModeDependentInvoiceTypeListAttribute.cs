using PX.Data;

namespace PX.Objects.AP.MigrationMode
{
	public class APMigrationModeDependentInvoiceTypeListAttribute : APInvoiceType.ListAttribute
	{
		public APMigrationModeDependentInvoiceTypeListAttribute()
			: base()
		{ }

		public override void CacheAttached(PXCache sender)
		{
			APSetup setup = PXSelectReadonly<APSetup>.Select(sender.Graph);

            if (setup == null || setup.MigrationMode != true)
            {
                base.CacheAttached(sender);
                return;
            }

			_AllowedValues = new[] { APDocType.Invoice, APDocType.DebitAdj, APDocType.CreditAdj, APDocType.Prepayment, APDocType.PrepaymentInvoice };
			_AllowedLabels = new[] { Messages.Invoice, Messages.DebitAdj, Messages.CreditAdj, Messages.Prepayment, Messages.PrepaymentInvoice };
			_NeutralAllowedLabels = new[] { Messages.Invoice, Messages.DebitAdj, Messages.CreditAdj, Messages.Prepayment, Messages.PrepaymentInvoice };

			base.CacheAttached(sender);
		}
	}
}
