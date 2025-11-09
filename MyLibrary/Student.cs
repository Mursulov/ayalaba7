namespace MyLibrary
{
    [Comment("Represents a student")]
    public class Student : Person
    {
        public string University { get; set; } = "";
        public void Study() { }
    }
}
