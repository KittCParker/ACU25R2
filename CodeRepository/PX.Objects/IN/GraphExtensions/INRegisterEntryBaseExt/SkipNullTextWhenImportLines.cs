using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.Common.GraphExtensions;

namespace PX.Objects.IN.GraphExtensions.INRegisterEntryBaseExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SkipNullTextWhenImportLines : SkipNullTextWhenImportLines<INRegisterEntryBase>
	{
		protected override PXSelectBase LinesView => Base.INTranDataMember;

		protected override IEnumerable<Type> FieldsWithNullText()
		{
			yield return typeof(INTran.subItemID);
			yield return typeof(INTran.locationID);
			yield return typeof(INTran.lotSerialNbr);
		}
	}
}
