using System.Collections.Generic;
using PX.Data;
using PX.Data.SQLTree;

namespace PX.Objects.AP.BQL
{
	/// <summary>
	/// A BQL function that returns <see cref="APDocType.SignAmount(string)"/>
	/// </summary>
	public sealed class SignAmount<TDocType> : BqlFunction, IBqlOperand, IBqlCreator
		where TDocType : IBqlOperand
	{
		private IBqlCreator _source;

		/// <exclude/>
		public void Verify(PXCache cache, object item, List<object> pars, ref bool? result, ref object value)
		{
			if (!getValue<TDocType>(ref _source, cache, item, pars, ref result, out value) || value == null)
				return;
			value = APDocType.SignAmount((string)value);
		}

		/// <exclude />
		public bool AppendExpression(ref SQLExpression exp, PXGraph graph, BqlCommandInfo info, BqlCommand.Selection selection) => true;
	}
}
