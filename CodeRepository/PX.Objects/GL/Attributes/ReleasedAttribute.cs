using PX.Data;

namespace PX.Objects.GL
{
	[PXDBBool]
	public class ReleasedAttribute : PXAggregateAttribute, IPXRowDeletingSubscriber
	{
		public bool PreventDeletingReleased { get; set; } = false;

		public void RowDeleting(PXCache sender, PXRowDeletingEventArgs e)
		{
			if (PreventDeletingReleased
				&& sender.GetValue(e.Row, _FieldName) != null
				&& (bool?)sender.GetValue(e.Row, _FieldName) == true)
			{
				throw new PXException(InfoMessages.ReleasedDocCannotBeDeleted);
			}
		}
	}
}
