
namespace PX.Objects.IN.AffectedAvailability
{
	public class EntityType
	{
		public class soOrder : PX.Data.BQL.BqlString.Constant<soOrder>
		{
			public soOrder() : base(SOOrder) { }
		}

		public class soShipment : PX.Data.BQL.BqlString.Constant<soShipment>
		{
			public soShipment() : base(SOShipment) { }
		}

		public class inRegister : PX.Data.BQL.BqlString.Constant<inRegister>
		{
			public inRegister() : base(INRegister) { }
		}

		public class inKitRegister : PX.Data.BQL.BqlString.Constant<inKitRegister>
		{
			public inKitRegister() : base(INKitRegister) { }
		}

		public static readonly string SOOrder = typeof(PX.Objects.SO.SOOrder).FullName;

		public static readonly string SOShipment = typeof(PX.Objects.SO.SOShipment).FullName;

		public static readonly string INRegister = typeof(PX.Objects.IN.INRegister).FullName;

		public static readonly string INKitRegister = typeof(PX.Objects.IN.INKitRegister).FullName;
	}
}
