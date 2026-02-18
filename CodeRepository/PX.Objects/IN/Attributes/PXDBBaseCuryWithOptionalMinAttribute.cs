using System;
using PX.Data;

namespace PX.Objects.IN.Attributes
{
	public class PXDBBaseCuryWithOptionalMinAttribute: PX.Objects.CM.PXDBBaseCuryAttribute
	{
		protected override void VerifyMinValue(PXCache sender, object row, decimal value)
		{
			// To restore the old behavior (24R2 and earlier), we need to skip the validation of the base class.
		}

		protected override void VerifyMaxValue(PXCache sender, object row, decimal value)
		{
			// To restore the old behavior (24R2 and earlier), we need to skip the validation of the base class.
		}
	}
}
