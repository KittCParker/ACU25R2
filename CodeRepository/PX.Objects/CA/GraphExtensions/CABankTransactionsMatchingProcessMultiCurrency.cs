using PX.Data;
using PX.Objects.Extensions.MultiCurrency;

namespace PX.Objects.CA.MultiCurrency
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public sealed class CABankTransactionsMatchingProcessMultiCurrency : CABankTransactionsBaseMultiCurrency<CABankMatchingProcess>
	{
		#region SettingUp

		protected override PXSelectBase[] GetChildren()
		{
			return new PXSelectBase[]
				{
					Base.TranMatch,
					Base.TranSplit
				};
		}

		#endregion
		protected override CurySource CurrentSourceSelect()
		{
			return CurySource.Current ?? CurySource.Select();
		}
	}
}
