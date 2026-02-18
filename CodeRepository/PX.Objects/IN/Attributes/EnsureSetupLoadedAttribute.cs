using PX.Data;
using System;

namespace PX.Objects.IN.Attributes
{
	public class EnsureSetupLoadedAttribute : PXEventSubscriberAttribute
	{
		private Type _setupType;

		public EnsureSetupLoadedAttribute(Type setupType)
		{
			_setupType = setupType;
		}
		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			if (sender.Graph.Caches[_setupType].Current == null)
			{
				var graph = sender.Graph;

				if (!graph.Defaults.TryGetValue(_setupType, out var defaultDelegate) || defaultDelegate == null)
				{
					var selectType = typeof(PXSetupOptional<>).MakeGenericType(_setupType);
					var setup = (PXSelectBase)Activator.CreateInstance(selectType, sender.Graph);
				}
				graph.Defaults[_setupType]?.Invoke();
			}
		}
	}
}
