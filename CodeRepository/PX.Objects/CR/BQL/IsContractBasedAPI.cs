using PX.Data;
using PX.Data.SQLTree;
using System.Collections.Generic;

namespace PX.Objects.CR
{
	class IsContractBasedAPI : IBqlOperand, IBqlCreator
	{
		public void Verify(PXCache cache, object item, List<object> pars, ref bool? result, ref object value)
		{
			value = cache.Graph.IsContractBasedAPI;
		}

		public bool AppendExpression(ref SQLExpression exp, PXGraph graph, BqlCommandInfo info, BqlCommand.Selection selection)
		{
			return true;
		}
	}
}