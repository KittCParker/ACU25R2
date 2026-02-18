using PX.Data;
using PX.Objects.CA;

namespace PX.Objects.Localizations.GB.BACS.CA
{
	public class BACSExportMethod : ACHExportMethod
	{
		public class ListAttribute : PXStringListAttribute, IPXFieldSelectingSubscriber
		{
			public ListAttribute() : base(_allowedValues, _allowedLabels)
			{ }

			public virtual void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
			{
				var pm = (PaymentMethod)e.Row;

				if (pm?.DirectDepositFileFormat == HSBCDirectDepositType.Code)
				{
					e.ReturnState = (PXStringState)PXStringState.CreateInstance(e.ReturnState, null, null, null, null, null, null, _allowedValues, _customAllowedLabelsHSBC, null, null, null);
				}
				else if (pm?.DirectDepositFileFormat == LloydsDirectDepositType.Code)
				{
					e.ReturnState = (PXStringState)PXStringState.CreateInstance(e.ReturnState, null, null, null, null, null, null, _allowedValues, _customAllowedLabelsLloyds, null, null, null);
				}
				else
				{
					e.ReturnState = (PXStringState)PXStringState.CreateInstance(e.ReturnState, null, null, null, null, null, null, _allowedValues, _allowedLabels, null, null, null);
				}
			}
		}

		protected static string[] _customAllowedLabelsHSBC = new string[] { "Export Scenario", "BACS HSBC Plug-In", };
		protected static string[] _customAllowedLabelsLloyds = new string[] { "Export Scenario", "BACS Lloyds Plug-In", };
	}
}
