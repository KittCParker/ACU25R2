using PX.Data;
using System;
using System.Linq;

namespace PX.Objects.PR
{
	[AttributeUsage(AttributeTargets.Property)]
	public class DefaultSourceAttribute : PXEventSubscriberAttribute, IPXFieldSelectingSubscriber
	{
		private Type _DefaultFlagExpression;
		private Type _DefaultSourceField;
		private Type[] _SourceKeys;
		private Type[] _DestinationKeys;
		private Type _ShowCondition;

		private Type[] Search
		{
			get
			{
				return new Type[]
				{
					typeof(Search<>),
					_DefaultSourceField,
				};
			}
		}

		public DefaultSourceAttribute(Type defaultFlagExpression, Type defaultSourceField, Type[] sourceKeys, Type[] destinationKeys, Type showCondition = null)
		{
			_DefaultFlagExpression = defaultFlagExpression;
			_DefaultSourceField = defaultSourceField;
			_SourceKeys = sourceKeys;
			_DestinationKeys = destinationKeys;
			_ShowCondition = showCondition;
		}

		public void FieldSelecting(PXCache cache, PXFieldSelectingEventArgs e)
		{
			object row = e.Row;

			if (row != null && _ShowCondition != null && !ConditionEvaluator.GetResult(cache, row, _ShowCondition))
			{
				e.ReturnValue = null;
				return;
			}

			if (ConditionEvaluator.GetResult(cache, row, _DefaultFlagExpression) == true)
			{
				Type searchBql = BqlCommand.Compose(Search);
				BqlCommand cmd = BqlCommand.CreateInstance(searchBql);
				System.Collections.Generic.IEnumerable<object> keyValues = _DestinationKeys.Select(x => cache.GetValue(row, x.Name));

				if (keyValues.Any(x => x == null))
				{
					return;
				}

				foreach (Type key in _SourceKeys)
				{
					cmd = cmd.WhereAnd(BqlCommand.Compose(typeof(Where<,>), key, typeof(Equal<>), typeof(Required<>), key));
				}

				PXView view = new PXView(cache.Graph, false, cmd);
				object result = view.SelectSingle(keyValues.ToArray());
				object value = cache.Graph.Caches[_DefaultSourceField.DeclaringType.Name].GetValue(result, _DefaultSourceField.Name);
				cache.SetValue(row, FieldName, value);
				e.ReturnValue = value;
			}
		}
	}
}
