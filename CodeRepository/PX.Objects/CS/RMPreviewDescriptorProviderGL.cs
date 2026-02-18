using PX.Data;
using PX.CS;
using PX.Reports.ARm;
using static PX.CS.RMPreviewAttribute;

namespace PX.Objects.CS
{
	public abstract class RMPreviewDescriptorProviderGLExt<TGraph> : RMPreviewDescriptorProviderExt<TGraph>
		where TGraph : PXGraph
	{
		public delegate PreviewItemDescriptor[] GetPreviewDescriptionDelegate();
		public static PreviewItemDescriptor[] GetPreviewDescriptionStatic()
		{
			var descriptor = new PreviewItemDescriptor[] {
				new PreviewItemDescriptor(Messages.Ledger, nameof(RMDataSourceGL.LedgerID)),
				new PreviewItemDescriptor(Messages.AccountClass, nameof(RMDataSourceGL.AccountClassID)),
				new PreviewItemDescriptor(Messages.AccountShort, nameof(RMDataSourceGL.StartAccount), nameof(RMDataSourceGL.EndAccount)),
				new PreviewItemDescriptor(Messages.SubShort, nameof(RMDataSourceGL.StartSub), nameof(RMDataSourceGL.EndSub)),
				new PreviewItemDescriptor("" /*Messages.AmountType*/, nameof(RMDataSource.AmountType), null, BalanceType.NotSet),
				new PreviewItemDescriptor(Messages.PeriodShort, nameof(RMDataSourceGL.StartPeriod), nameof(RMDataSourceGL.EndPeriod)),
				new PreviewItemDescriptor(Messages.Company, nameof(RMDataSourceGL.OrganizationID)),
				new PreviewItemDescriptor(Messages.Branch, nameof(RMDataSourceGL.StartBranch),nameof(RMDataSourceGL.EndBranch)),
				new PreviewItemDescriptor(Messages.OffsetYears, nameof(RMDataSourceGL.StartPeriodYearOffset), nameof(RMDataSourceGL.EndPeriodYearOffset)),
				new PreviewItemDescriptor(Messages.OffsetPeriod, nameof(RMDataSourceGL.StartPeriodOffset), nameof(RMDataSourceGL.EndPeriodOffset)),
			};
			return descriptor;
		}
	}

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class RMColumnSetPreviewDescriptorProviderGL : RMPreviewDescriptorProviderGLExt<RMColumnSetMaint>
	{
		public override PreviewItemDescriptor[] GetPreviewDescription(string reportType, PreviewItemDescriptor[] description)
		{
			if (reportType != "GL" || description != null)
			{
				return description;
			}
			return GetPreviewDescriptionStatic();
		}
	}

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class RMRowSetPreviewDescriptorProviderGL : RMPreviewDescriptorProviderGLExt<RMRowSetMaint>
	{
		public override PreviewItemDescriptor[] GetPreviewDescription(string reportType, PreviewItemDescriptor[] description)
		{
			if (reportType != "GL" || description != null)
			{
				return description;
			}
			return GetPreviewDescriptionStatic();
		}
	}
}
