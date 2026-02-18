using System;
using System.Linq;

using PX.Common;
using PX.Data;

namespace PX.Objects.Portals
{

	/// <summary>
	/// This attribute is used in conjuntion with selector attribute. This attribute can default the field value to the value from selector if only one option is available. It can also clear the value if the value is not valid.
	/// </summary>
	public class DependentOnFieldAttribute : PXEventSubscriberAttribute, IPXFieldDefaultingSubscriber
	{
		private Type dependentOn;
		private bool defaultOnSingleOptionInSelector;
		private bool clearValueIfInvalid;

		/// <summary>
		/// Initialize the attribute
		/// </summary>
		/// <param name="dependentOn">Specify another field that this attribute will monitor for changes</param>
		/// <param name="defaultOnSingleOptionInSelector">This field will be updated with the value from selector if only one option is available</param>
		/// <param name="clearValueIfInvalid">Field will be cleared if the current value is not a valid option</param>
		public DependentOnFieldAttribute(Type dependentOn, bool defaultOnSingleOptionInSelector = false, bool clearValueIfInvalid = true)
			: base()
		{
			this.dependentOn = dependentOn;
			this.defaultOnSingleOptionInSelector = defaultOnSingleOptionInSelector;
			this.clearValueIfInvalid=clearValueIfInvalid;
		}

		public override void CacheAttached(PXCache sender)
		{
			PXSelectorAttribute attr = sender.GetAttributesReadonly(_FieldName).OfType<PXSelectorAttribute>().FirstOrDefault();
			if (attr == null)
			{
				throw new PXException(SPMessages.AttributeCannotBeBound, GetType().Name, typeof(PXSelectorAttribute).Name, sender.GetItemType().FullName, _FieldName);
			}
			base.CacheAttached(sender);

			if (clearValueIfInvalid || defaultOnSingleOptionInSelector)
			{
				sender.Graph.FieldUpdated.RemoveHandler(sender.GetItemType(), dependentOn.Name, FieldUpdated);
				sender.Graph.FieldUpdated.AddHandler(sender.GetItemType(), dependentOn.Name, FieldUpdated);
			}
		}

		private void FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			object currentValue = cache.GetValue(e.Row, _FieldName);
			object? valueToSet = currentValue;

			var keys = SelectorAttributeHelper.GetKeys(cache, _FieldName);

			if (clearValueIfInvalid && !keys.Contains(currentValue))
			{
				valueToSet = null;
			}
			if (defaultOnSingleOptionInSelector && keys.Count() == 1)
			{
				valueToSet = keys.FirstOrDefault();
			}

			cache.SetValueExt(e.Row, _FieldName, valueToSet);
		}

		private bool _flagPreventRecursion = false;
		public void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			if (_flagPreventRecursion) return;

			try
			{
				_flagPreventRecursion = true;

				if (defaultOnSingleOptionInSelector)
				{
					var keys = SelectorAttributeHelper.GetKeys(sender, _FieldName);
					if (keys?.Count() == 1)
					{
						e.NewValue = keys.FirstOrDefault();
					}
				}

			}
			finally {
				_flagPreventRecursion = false;
			}
		}
	}
}
