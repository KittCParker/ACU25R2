using PX.Objects.Extensions;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.SO;

namespace PX.Objects.IN.GraphExtensions.INReleaseProcessExt
{
	/// <summary>
	/// Disabling of validation for decimal values for drop ship lines in IN Issue
	/// </summary>
	//Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class NonDecimalUnitsNoVerifyOnDropShipExt : NonDecimalUnitsNoVerifyOnDropShipExt<INReleaseProcess, INTran>
	{
		protected override bool IsDropShipLine(INTran line) => line.SOShipmentType == SOShipmentType.DropShip;
	}
}
