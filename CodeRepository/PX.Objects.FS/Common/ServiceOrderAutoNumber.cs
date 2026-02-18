using PX.Data;
using PX.Objects.CS;
using System;

namespace PX.Objects.FS
{
    public class ServiceOrderAutoNumberAttribute : AutoNumberAttribute, IPXRowInsertingSubscriber
    {
        public ServiceOrderAutoNumberAttribute(Type setupField, Type dateField) : base(setupField, dateField) { }

		void IPXRowInsertingSubscriber.RowInserting(PXCache sender, PXRowInsertingEventArgs e) { }
	}
}
