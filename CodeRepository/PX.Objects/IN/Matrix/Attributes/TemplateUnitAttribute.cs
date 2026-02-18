using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using System;

namespace PX.Objects.IN.Matrix.Attributes
{
	public class TemplateUnitAttribute : INUnitAttribute
	{
		public TemplateUnitAttribute(Type inventoryID, Type templateID)
			: base(VerifyingMode.InventoryUnitConversion)
		{
			InventoryType = inventoryID;

			var searchType = BqlTemplate.OfCommand<
				SearchFor<INUnit.fromUnit>
				.Where<INUnit.unitType.IsEqual<INUnitType.inventoryItem>
					.And<INUnit.inventoryID.IsEqual<BqlPlaceholder.A.AsField.AsOptional.NoDefault>
						.Or<BqlPlaceholder.A.AsField.AsOptional.NoDefault.IsNull.
							And<INUnit.inventoryID.IsEqual<BqlPlaceholder.B.AsField.AsOptional.NoDefault>>>>>>
				.Replace<BqlPlaceholder.A>(inventoryID)
				.Replace<BqlPlaceholder.B>(templateID).ToType();

			Init(searchType, searchType);
		}
	}
}
