using PX.Data.SQLTree;
using PX.Data;
using System.Collections.Generic;
using PX.Objects.AR;
using PX.Data.BQL;

namespace PX.Objects.SO.BQL
{
	public class SuggestRelatedItemsIsTrue<TranType, Released, CustomerID> : IBqlUnary
		where TranType : IBqlOperand
		where Released : IBqlOperand
		where CustomerID : IBqlOperand
	{
		private IBqlCreator formula = new Where2<Where<TranType, Equal<ARDocType.invoice>,
														Or<TranType, Equal<ARDocType.cashSale>>>,
												And<Released, NotEqual<True>,
												And<Use<Selector<CustomerID, Customer.suggestRelatedItems>>.AsBool, Equal<True>>>>();
		public bool AppendExpression(ref SQLExpression exp, PXGraph graph, BqlCommandInfo info, BqlCommand.Selection selection)
			=> formula.AppendExpression(ref exp, graph, info, selection);

		public void Verify(PXCache cache, object item, List<object> pars, ref bool? result, ref object value)
			=> formula.Verify(cache, item, pars, ref result, ref value);
	}
}
