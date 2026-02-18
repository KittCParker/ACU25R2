using PX.Data;
using PX.Objects.Common.GraphExtensions;
using System;
using System.Collections.Generic;

namespace PX.Objects.PO.GraphExtensions.POOrderEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SkipNullTextWhenImportLines : SkipNullTextWhenImportLines<POOrderEntry>
	{
		protected override PXSelectBase LinesView => Base.Transactions;

		protected override IEnumerable<Type> FieldsWithNullText()
		{
			yield return typeof(POLine.subItemID);
			yield return typeof(POLine.lotSerialNbr);
		}
	}
}
