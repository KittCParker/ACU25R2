using System;
using PX.Data;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// <see cref="PXIntAttribute"/> time field which has no formating.
	/// </summary>
	[PXInt]
	[PXUIField(Visibility = PXUIVisibility.Invisible)]
	public class RawTimeFieldAttribute : PXEntityAttribute, IPXFieldVerifyingSubscriber
	{
		public int RawMinValue = 0;
		public int RawMaxValue = int.MaxValue;
		protected readonly Type DependsOnField;

		public RawTimeFieldAttribute(Type dependsOnField)
		{
			DependsOnField = dependsOnField ?? throw new ArgumentNullException(nameof(dependsOnField));
			this.UIAttribute.MapErrorTo = dependsOnField;
		}

		public void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (!sender.Graph.IsImport && !sender.Graph.IsContractBasedAPI)
			{
				return;
			}

			var newValueInt = (int?)e.NewValue;
			if (newValueInt == null)
			{
				return;
			}

			if (newValueInt < RawMinValue)
			{
				throw new PXSetPropertyException(Messages.ValueCannotBeLessThan, PXUIFieldAttribute.GetDisplayName(sender, DependsOnField.Name), newValueInt, RawMinValue);
			}

			if (newValueInt > RawMaxValue)
			{
				throw new PXSetPropertyException(Messages.ValueCannotBeGreaterThan, PXUIFieldAttribute.GetDisplayName(sender, DependsOnField.Name), newValueInt, RawMinValue);
			}
		}
	}
}
