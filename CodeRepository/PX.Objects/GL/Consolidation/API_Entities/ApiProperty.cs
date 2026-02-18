namespace PX.Objects.GL.Consolidation
{
	internal class ApiProperty<T>
	{
		public T value { get; set; }
		public string error { get; set; }
		public ApiProperty() { }
		public ApiProperty(T value)
		{
			this.value = value;
		}
		public ApiProperty(T value, string error)
		{
			this.value = value;
			this.error = error;
		}
	}
}
