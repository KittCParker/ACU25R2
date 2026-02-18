using System;
using PX.Data;

namespace PX.Objects.CA.Descriptor
{
	public class PXSelectorAllowEmptyAttribute : PXSelectorAttribute
	{
		public PXSelectorAllowEmptyAttribute(Type type):base(type){}

		public override void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if(e.NewValue as string == "") return;

			base.FieldVerifying(sender, e);
		}
	}
}
