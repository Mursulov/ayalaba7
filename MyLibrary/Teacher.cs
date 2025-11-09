namespace MyLibrary
{
    [Comment("Represents a teacher")]
    public class Teacher : Person
    {
        public string Subject { get; set; } = "";
        public void Teach() { }
    }
}
