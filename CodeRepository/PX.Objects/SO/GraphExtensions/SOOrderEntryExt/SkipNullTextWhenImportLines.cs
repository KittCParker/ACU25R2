using PX.Data;
using PX.Objects.Common.GraphExtensions;
using System;
using System.Collections.Generic;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SkipNullTextWhenImportLines : SkipNullTextWhenImportLines<SOOrderEntry>
	{
		protected override PXSelectBase LinesView => Base.Transactions;

		protected override IEnumerable<Type> FieldsWithNullText()
		{
			yield return typeof(SOLine.subItemID);
			yield return typeof(SOLine.locationID);
			yield return typeof(SOLine.lotSerialNbr);
		}
	}
}
