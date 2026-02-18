using PX.Data;
using System;

namespace PX.Objects.CS.Attributes
{
	[PXDBString(15, IsUnicode = true)]
	[PXRestrictor(typeof(Where<Carrier.isActive, Equal<True>>), null)]
	public class PXActiveCarrierSelectorAttribute : PXEntityAttribute
	{
		#region Ctor
		public PXActiveCarrierSelectorAttribute(Type type)
			: base()
		{
			PXSelectorAttribute attr = new PXSelectorAttribute(type);
			_Attributes.Add(attr);
			_SelAttrIndex = _Attributes.Count - 1;
		}

		public PXActiveCarrierSelectorAttribute(Type SearchType, params Type[] fields)
		{
			PXSelectorAttribute attr = new PXSelectorAttribute(SearchType, fields);
			_Attributes.Add(attr);
			_SelAttrIndex = _Attributes.Count - 1;
		}
		#endregion
	}

	[PXString(15, IsUnicode = true)]
	public class PXActiveCarrierSelectorUnboundAttribute : PXActiveCarrierSelectorAttribute
	{
		public PXActiveCarrierSelectorUnboundAttribute(Type type)
			: base(type)
		{
		}

		public PXActiveCarrierSelectorUnboundAttribute(Type SearchType, params Type[] fields) : base(SearchType, fields)
		{
		}
	}
}
