using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.AM.GraphExtensions
{
	public class INSetupMaintAMExtension : PXGraphExtension<INSetupMaint>
	{
		public static bool IsActive() => Features.ManufacturingEnabled();

		public PXSetupOptional<AMPSetup> ProdSetup;

		public override void Initialize()
		{
			base.Initialize();
			var prodSetup = ProdSetup.Current;
			if (prodSetup != null && prodSetup.UseNewReleaseProcess == true)
			{
				PXUIFieldAttribute.SetVisibility<INSetup.manufacturingNumberingID>(Base.setup.Cache, null, PXUIVisibility.Visible);
				PXUIFieldAttribute.SetVisible<INSetup.manufacturingNumberingID>(Base.setup.Cache, null, true);
			}
		}
	}
}
