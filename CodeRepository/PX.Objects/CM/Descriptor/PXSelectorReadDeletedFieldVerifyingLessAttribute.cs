using PX.Data;
using System;

namespace PX.Objects.CM
{
	internal class PXSelectorReadDeletedFieldVerifyingLessAttribute : PXSelectorAttribute
	{
		public PXSelectorReadDeletedFieldVerifyingLessAttribute(Type type) : base(type)
		{
		}

		public override void ReadDeletedFieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{

		}
	}
}
