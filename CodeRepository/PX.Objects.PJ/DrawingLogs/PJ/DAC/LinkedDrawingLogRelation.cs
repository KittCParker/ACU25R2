using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.Common.Descriptor.Attributes;
using System;

namespace PX.Objects.PJ.DrawingLogs.PJ.DAC
{
    [PXCacheName("Linked Drawing Log Relation")]
    public class LinkedDrawingLogRelation : DrawingLogRelation, IPXSelectable
    {
        [PXBool]
        [UiInformationField]
        public bool? Selected
        {
            get;
            set;
        }

        public abstract class selected : BqlBool.Field<selected>
        {
        }

		public abstract class noteID : BqlGuid.Field<noteID> { }

		[PXNote]
		public virtual Guid? NoteID
		{
			get => DocumentId;
			set => DocumentId = value;
		}
	}
}
