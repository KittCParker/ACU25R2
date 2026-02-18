using PX.Data;

namespace PX.Objects.CR
{
	public class Quarter
	{
		public class ListAttribute : PXIntListAttribute
		{
			public ListAttribute() : base(
				new int[] { 1, 2, 3, 4 },
				new string[]
				{
					PXMessages.LocalizeFormatNoPrefix(GL.Messages.QuarterDescr, 1),
					PXMessages.LocalizeFormatNoPrefix(GL.Messages.QuarterDescr, 2),
					PXMessages.LocalizeFormatNoPrefix(GL.Messages.QuarterDescr, 3),
					PXMessages.LocalizeFormatNoPrefix(GL.Messages.QuarterDescr, 4)
				})
			{
			}
		}
	}
}