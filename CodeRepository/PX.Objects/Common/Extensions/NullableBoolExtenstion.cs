namespace PX.Objects.Common.Extensions
{
	public static class NullableBoolExtenstion
	{
		/// <summary>
		/// Returns <c>true</c> if the value is not null and is equal true. Owervise returns <c>false</c>.
		/// </summary>
		public static bool IsTrue(this bool? value) => value == true;

		/// <summary>
		/// Returns <c>true</c> if the value is not null and is equal false. Owervise returns <c>false</c>.
		/// </summary>
		public static bool IsFalse(this bool? value) => value == false;
	}
}
