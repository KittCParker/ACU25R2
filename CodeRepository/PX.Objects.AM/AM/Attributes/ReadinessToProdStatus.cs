using PX.Data;

namespace PX.Objects.AM
{
	public class ReadinessToProdStatus
	{
		/// <summary>
		/// Can Produce
		/// </summary>
		public const string Ready = "Y";
		/// <summary>
		/// Cannot Produce
		/// </summary>
		public const string NotReady = "N";
		/// <summary>
		/// Ready to start
		/// </summary>
		public const string ReadyToStart = "S";
		/// <summary>
		/// Partially Ready
		/// </summary>
		public const string PartiallyReady = "P";

		/// <summary>
		/// Description/labels for identifiers
		/// </summary>
		public static class Desc
		{
			/// <summary>
			/// Can Produce
			/// </summary>
			public static string Ready => Messages.GetLocal(Messages.Ready);

			/// <summary>
			/// Cannot Produce
			/// </summary>
			public static string NotReady => Messages.GetLocal(Messages.NotReady);
			/// <summary>
			/// Description/labels for ReadyToStart
			/// </summary>
			public static string ReadyToStart => Messages.GetLocal(Messages.ReadyToStart);
			/// <summary>
			/// Description/labels for Partially Ready
			/// </summary>
			public static string PartiallyReady => Messages.GetLocal(Messages.PartiallyReady);
		}

		/// <summary>
		///  Can Produce
		/// </summary>
		public class ready : PX.Data.BQL.BqlString.Constant<ready>
		{
			public ready() : base(Ready) {; }
		}
		/// <summary>
		/// Cannot Produce
		/// </summary>
		public class notReady : PX.Data.BQL.BqlString.Constant<notReady>
		{
			public notReady() : base(NotReady) {; }
		}
		/// <summary>
		/// Ready to start
		/// </summary>
		public class readyToStart : PX.Data.BQL.BqlString.Constant<readyToStart>
		{
			public readyToStart() : base(ReadyToStart) {; }
		}
		/// <summary>
		/// Partially ready
		/// </summary>
		public class partiallyReady : PX.Data.BQL.BqlString.Constant<partiallyReady>
		{
			public partiallyReady() : base(PartiallyReady) {; }
		}

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
					new string[] {
						Ready,
						NotReady,
						ReadyToStart,
						PartiallyReady
					},
					new string[] {
						Messages.Ready,
						Messages.NotReady,
						Messages.ReadyToStart,
						Messages.PartiallyReady
					})
			{ }
		}
	}
}
