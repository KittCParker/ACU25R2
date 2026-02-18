using System;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.RelatedItems;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
    public class ValidateRequiredRelatedItems: ValidateRequiredRelatedItems<SOShipmentEntry, SOOrder, SOLine>
    {
        public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.relatedItems>();

        public override void ThrowError() 
        {
            if (IsMassProcessing)
                throw new PXException(IN.RelatedItems.Messages.ShipmentCannotBeCreatedOnProcessingScreen);
            throw new PXException(IN.RelatedItems.Messages.ShipmentCannotBeCreated);
        }
    }

	public class ValidateRequiredRelatedItemsInSalesOrder : PXGraphExtension<CreateShipmentSOExtension, ValidateRequiredRelatedItems, SOShipmentEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.relatedItems>();

		/// Overrides <seealso cref="CreateShipmentSOExtension.ValidateLineBeforeShipment"/>
		[PXOverride]
		public bool ValidateLineBeforeShipment(SOLine line,
			Func<SOLine, bool> base_ValidateLineBeforeShipment)
		{
			if (!Base1.Validate(line))
			{
				return false;
			}

			return base_ValidateLineBeforeShipment(line);
		}
	}
}
