using PX.Data;

namespace PX.Objects.CR
{
	public class CRSMEmailMaint : PXGraph<CRSMEmailMaint>
	{
		public PXSelectReadonly<SMEmail> Email;

		public PXCancelClose<SMEmail> CancelClose;
		public PXDelete<SMEmail> Delete;

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		protected virtual void _(Events.CacheAttached<SMEmail.subject> e) { }

		protected virtual void SMEmail_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			SMEmail row = (SMEmail)e.Row;
			
			Delete.SetEnabled(row != null && row.MPStatus != MailStatusListAttribute.Processed);

			// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod [Localization is not possible]
			// Acuminator disable once PX1051 NonLocalizableString [Localization is not possible]
			cache.RaiseExceptionHandling(nameof(SMEmail.exception), row, null, string.IsNullOrEmpty(row.Exception)
				? null
				: new PXSetPropertyException(row.Exception, PXErrorLevel.RowError));
		}
	}
}
