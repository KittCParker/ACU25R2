using PX.Data;
using PX.Objects.CA;
using PX.Objects.Localizations.CA.RBC.ACH094.DirectDepositTypes;

namespace PX.Objects.Localizations.CA
{
	public class EFTExportMethod : ACHExportMethod
	{
		public class ListAttribute : PXStringListAttribute, IPXFieldSelectingSubscriber
		{
			public ListAttribute() : base(_allowedValues, _allowedLabels)
			{ }

			public virtual void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
			{
				var pm = (PaymentMethod)e.Row;

				switch(pm?.DirectDepositFileFormat)
				{
					case EFTDirectDepositType.Code:
						e.ReturnState = (PXStringState)PXStringState.CreateInstance(e.ReturnState, null, null, null, null, null, null, _allowedValues, EFTDirectDepositType.CustomAllowedLabes, null, null, null);
						break;
					case ACH094DirectDepositType.Code:
						e.ReturnState = (PXStringState)PXStringState.CreateInstance(e.ReturnState, null, null, null, null, null, null, _allowedValues, ACH094DirectDepositType.CustomAllowedLabes, null, null, null);
						break;
					default:
						e.ReturnState = (PXStringState)PXStringState.CreateInstance(e.ReturnState, null, null, null, null, null, null, _allowedValues, _allowedLabels, null, null, null);
						break;
				}
			}
		}
	}
}
