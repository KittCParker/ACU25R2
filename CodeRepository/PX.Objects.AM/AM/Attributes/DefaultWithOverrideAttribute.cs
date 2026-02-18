using PX.Data;
using System;

namespace PX.Objects.AM.Attributes
{
	public class DefaultWithOverrideAttribute : PXDefaultAttribute
	{
		protected Type _overrideField;

		public DefaultWithOverrideAttribute(Type overrideField, Type sourceType) : base(sourceType)
		{
			_overrideField = overrideField ?? throw new PXArgumentException(nameof(overrideField), ErrorMessages.ArgumentNullException);
		}

		public DefaultWithOverrideAttribute(Type overrideField, object constant) : base(constant)
		{
			_overrideField = overrideField ?? throw new PXArgumentException(nameof(overrideField), ErrorMessages.ArgumentNullException);
		}

		public DefaultWithOverrideAttribute(Type overrideField, object constant, Type sourceType) : base(constant, sourceType)
		{
			_overrideField = overrideField ?? throw new PXArgumentException(nameof(overrideField), ErrorMessages.ArgumentNullException);
		}

		public override void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			if (GetOverrideValue(sender, e.Row))
			{
				// No cancel, but no change of value
				return;
			}

			base.FieldDefaulting(sender, e);
		}

		public virtual bool GetOverrideValue(PXCache cache, object row)
		{
			var overrideValue = cache.GetValue(row, _overrideField.Name);
			if (overrideValue is bool boolVal)
			{
				return boolVal;
			}

			return false;
		}
	}
}
