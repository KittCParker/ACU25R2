using PX.Data;

namespace PX.Objects.CA
{
	[PXHidden]
	public class PlugInFilter : PXBqlTable, IBqlTable
	{
		#region PaymentMethodID
		public abstract class paymentMethodID : PX.Data.BQL.BqlString.Field<paymentMethodID> { }

		[PXDBString(10, IsUnicode = true, IsKey = true)]
		[PXDefault(typeof(PaymentMethod.paymentMethodID))]
		public virtual string PaymentMethodID
		{
			get;
			set;
		}
		#endregion
		#region PlugInTypeName
		public abstract class plugInTypeName : PX.Data.BQL.BqlGuid.Field<plugInTypeName> { }

		[PXDBString(255, IsKey = true)]
		[PXDefault(typeof(PaymentMethod.aPBatchExportPlugInTypeName))]
		public virtual string PlugInTypeName
		{
			get;
			set;
		}
		#endregion
		#region ShowAllSettings
		public abstract class showAllSettings : PX.Data.BQL.BqlBool.Field<showAllSettings> { }

		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Show All Settings")]
		public virtual bool? ShowAllSettings
		{
			get;
			set;
		}
		#endregion
		#region ShowOffsetSettings
		public abstract class showOffsetSettings : PX.Data.BQL.BqlBool.Field<showOffsetSettings> { }

		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Show Offset Settings", Visible = false)]
		public virtual bool? ShowOffsetSettings
		{
			get;
			set;
		}
		#endregion
	}
}
