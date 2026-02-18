using PX.Data;
using PX.Data.BQL;
using PX.Objects.IN;
using System;

namespace PX.Objects.CS.Attributes
{

	[PXDBString(15, IsUnicode = true, InputMask = ">aaaaaaaaaaaaaaa")]
	[PXRestrictor(typeof(Where<CarrierPlugin.isActive, Equal<True>>), null)]
	public class PXActiveCarrierPluginSelectorAttribute : PXEntityAttribute
	{
		#region Ctor
		public PXActiveCarrierPluginSelectorAttribute(Type type)
			: base()
		{
			PXSelectorAttribute attr = new PXSelectorAttribute(type);
			_Attributes.Add(attr);
			_SelAttrIndex = _Attributes.Count - 1;
		}

		public PXActiveCarrierPluginSelectorAttribute(Type SearchType, params Type[] fields)
		{
			PXSelectorAttribute attr = new PXSelectorAttribute(SearchType, fields);
			_Attributes.Add(attr);
			_SelAttrIndex = _Attributes.Count - 1;
		}
		#endregion
	}

	[PXString(15, IsUnicode = true, InputMask = ">aaaaaaaaaaaaaaa")]
	public class PXActiveCarrierPluginSelectorUnboundAttribute : PXActiveCarrierPluginSelectorAttribute
	{
		#region Ctor
		public PXActiveCarrierPluginSelectorUnboundAttribute(Type type)
			: base(type)
		{
		}

		public PXActiveCarrierPluginSelectorUnboundAttribute(Type SearchType, params Type[] fields) : base(SearchType, fields)
		{
		}
		#endregion
	}
}
