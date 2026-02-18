using PX.Data;

namespace PX.Objects.TX
{
	public class TXSetupMaint : PXGraph<TXSetupMaint>
	{
		public PXSelect<TXSetup> TXSetupRecord;
		public PXSave<TXSetup> Save;
		public PXCancel<TXSetup> Cancel;

		public TXSetupMaint()
		{
		}
	}
}
