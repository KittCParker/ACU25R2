using PX.Data;
using PX.Data.SQLTree;
using System;
using System.Collections.Generic;

namespace PX.Objects.AR.BQL
{
	class HasUnreleasedIncomingApplication<TDocTypeField, TRefNbrField> : IBqlUnary
		where TDocTypeField : IBqlOperand
		where TRefNbrField : IBqlOperand
	{
		private readonly static IBqlCreator where = new Where<
					ARAdjust.adjdDocType, Equal<TDocTypeField>,
					And<ARAdjust.adjdRefNbr, Equal<TRefNbrField>,
					And<ARAdjust.released, NotEqual<True>>>>();

		private static Type SelectType => typeof(Select<,>).MakeGenericType(typeof(ARAdjust), where.GetType());

		public static BqlCommand Select => (BqlCommand)Activator.CreateInstance(SelectType);

		private static readonly IBqlCreator exist = (IBqlCreator)Activator.CreateInstance(typeof(Exists<>).MakeGenericType(SelectType));

		public bool AppendExpression(ref SQLExpression exp, PXGraph graph, BqlCommandInfo info, BqlCommand.Selection selection)
		{
			return exist.AppendExpression(ref exp, graph, info, selection);
		}

		public void Verify(PXCache cache, object item, List<object> pars, ref bool? result, ref object value)
		{
			exist.Verify(cache, item, pars, ref result, ref value);
		}
	}
}
