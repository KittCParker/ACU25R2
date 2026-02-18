using PX.Data;
using PX.SM;

namespace PX.Objects.SM
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class ScaleWeightConversionExt : PXGraphExtension<ScaleMaint>
	{
		protected virtual void _(Events.RowSelected<SMScale> e)
		{
			if (e.Row == null)
				return;

			if (!Base.IsImport)
				RaiseConversionError(e.Row);
		}

		protected virtual void RaiseConversionError(SMScale scale)
		{
			var scaleExt = scale.GetExtension<SMScaleWeightConversion>();

			PXSetPropertyException uomError = null;
			PXSetPropertyException weightError = null;
			if (scaleExt?.CompanyUOM == null)
				uomError = new PXSetPropertyException(IN.Messages.BaseCompanyUomIsNotDefined);
			else if (scale.LastWeight != null && scaleExt.CompanyLastWeight == null)
				weightError = new PXSetPropertyException(IN.Messages.MissingGlobalUnitConversion, scale.UOM, scaleExt.CompanyUOM);

			Base.Scale.Cache.RaiseExceptionHandling<SMScaleWeightConversion.companyUOM>(scale, scaleExt.CompanyUOM, uomError);
			Base.Scale.Cache.RaiseExceptionHandling<SMScaleWeightConversion.companyLastWeight>(scale, scaleExt.CompanyLastWeight, weightError);
		}
	}
}
