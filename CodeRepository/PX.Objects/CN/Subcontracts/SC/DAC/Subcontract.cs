using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CN.Subcontracts.SC.Graphs;
using PX.Objects.PO;
using System;
using Messages = PX.Objects.CN.Subcontracts.SC.Descriptor.Messages;
using PX.Objects.CN.Subcontracts.SC.Descriptor.Attributes;
using PX.Data.EP;

namespace PX.Objects.CN.Subcontracts.SC.DAC
{
	[PXPrimaryGraph(
		new Type[] { typeof(SubcontractEntry) },
		new Type[] { typeof(Select<POOrder,
						Where<POOrder.orderType, Equal<Current<Subcontract.orderType>>,
						And<POOrder.orderNbr, Equal<Current<Subcontract.orderNbr>>>>>) }
	)]
	[PXBreakInheritance]
	[PXCacheName(Messages.Subcontract.CacheName)]
	[PXProjection(typeof(SelectFrom<POOrder>.Where<POOrder.orderType.IsEqual<POOrderType.regularSubcontract>>))]
	public class Subcontract : POOrder
	{
		public new abstract class orderNbr : PX.Data.BQL.BqlString.Field<orderNbr> { }
		public new abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
		public new abstract class vendorID : PX.Data.BQL.BqlInt.Field<vendorID> { }
		public new abstract class orderTotal : PX.Data.BQL.BqlDecimal.Field<orderTotal> { }

		/// <inheritdoc cref="POOrder.OrderDesc"/>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public override String OrderDesc { get; set; }
		public new abstract class orderDesc : PX.Data.BQL.BqlString.Field<orderDesc> { }

		[PXNote(ShowInReferenceSelector = true, Selector = typeof(
				Search2<POOrder.orderNbr,
				LeftJoinSingleTable<Vendor,
					On<POOrder.vendorID, Equal<Vendor.bAccountID>,
					And<Match<Vendor, Current<AccessInfo.userName>>>>>,
				Where<
					Vendor.bAccountID, IsNotNull,
					And<POOrder.orderType, Equal<POOrderType.regularSubcontract>>>,
				OrderBy<Desc<POOrder.orderNbr>>>))]
		[SubcontractSearchable]
		public override Guid? NoteID { get; set; }
		public new abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		public new abstract class hasMultipleProjects : PX.Data.BQL.BqlBool.Field<hasMultipleProjects> {}
	}
}
