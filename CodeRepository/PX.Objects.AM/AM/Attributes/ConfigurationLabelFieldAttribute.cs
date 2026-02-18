using PX.Data;

namespace PX.Objects.AM.Attributes
{
	/// <summary>
	/// Manufacturing Configuration Label field attribute that prevents leading and trailing spaces.
	/// </summary>
	[PXDBString(30, IsUnicode = true, InputMask = "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCC")]
	[PXUIField(DisplayName = "Label")]
	public class ConfigurationLabelFieldAttribute : PXEntityAttribute, IPXFieldUpdatingSubscriber
	{
		public virtual void FieldUpdating(PXCache sender, PXFieldUpdatingEventArgs e)
		{
			if (e.NewValue is string value)
			{
				e.NewValue = string.IsNullOrEmpty(value) ? value : value.Trim();
			}
		}
	}
}
