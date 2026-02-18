#nullable enable

using System;

using PX.Data;
using PX.SM;

namespace PX.Objects.PJ.ProjectFiles.FileEntryForms
{
	public class PMReadableSizeAttribute : PXEventSubscriberAttribute, IPXRowSelectingSubscriber
	{
		private readonly Type _sizeField;

		public PMReadableSizeAttribute(Type sizeField)
		{
			_sizeField = sizeField;
		}

		public void RowSelecting(PXCache sender, PXRowSelectingEventArgs e)
		{
			var value = (int?) sender.GetValue(e.Row, _sizeField.Name);
			var size = value.GetValueOrDefault() * 1024L;
			sender.SetValue(e.Row, _FieldOrdinal, WikiFileMaintenance.GetDataSize(size));
		}
	}
}
