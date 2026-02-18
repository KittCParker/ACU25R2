using PX.Objects.AR;
using PX.Objects.Extensions;
using PX.Objects.IN;

namespace PX.Objects.SO.GraphExtensions.ARReleaseProcessExt
{
	/// <summary>
	/// Disabling of validation for decimal values for drop ship lines in IN Issue
	/// </summary>
	//Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class NonDecimalUnitsNoVerifyOnDropShipExt : NonDecimalUnitsNoVerifyOnDropShipExt<ARReleaseProcess, INTran>
	{
		protected override bool IsDropShipLine(INTran line) => line.SOShipmentType == SOShipmentType.DropShip;
	}
}
