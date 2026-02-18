using PX.Commerce.Objects;
using PX.Data.BQL;

namespace PX.Commerce.Amazon.Constants
{
	/// <summary>
	/// Provides list of constants for a BQL query.
	/// </summary>
	public class FeeType
	{
		/// <summary>
		/// Holds a constant value for non-order related fee type.
		/// </summary>
		public const string NonOrderRelated = "NF";

		/// <summary>
		/// Holds a constant value for order related fee type.
		/// </summary>
		public const string OrderRelated = "OF";

		/// <summary>
		/// Holds a constant value for refund related fee type.
		/// </summary>
		public const string RefundRelated = "RF";

		/// <summary>
		/// Defines a class that represents an order fee type BQL constant for the <see cref="BCFeeMapping.FeeType"/> field.
		/// </summary>
		public class orderFeeType : BqlType<IBqlString, string>.Constant<orderFeeType>
		{
			/// <summary>
			/// Initializes a new instance of the <see cref="orderFeeType"/>.
			/// </summary>
			public orderFeeType()
				: base(OrderRelated) { }
		}

		/// <summary>
		/// Defines a class that represents a non-order fee type BQL constant for the <see cref="BCFeeMapping.FeeType"/> field.
		/// </summary>
		public class nonOrderFeeType : BqlType<IBqlString, string>.Constant<nonOrderFeeType>
		{
			/// <summary>
			/// Initializes a new instance of the <see cref="nonOrderFeeType"/>.
			/// </summary>
			public nonOrderFeeType()
				: base(NonOrderRelated) { }
		}

		/// <summary>
		/// Defines a class that represents a refund fee type BQL constant for the <see cref="BCFeeMapping.FeeType"/> field.
		/// </summary>
		public class refundFeeType : BqlType<IBqlString, string>.Constant<refundFeeType>
		{
			/// <summary>
			/// Initializes a new instance of the <see cref="refundFeeType"/>.
			/// </summary>
			public refundFeeType()
				: base(RefundRelated) { }
		}
	}
}
