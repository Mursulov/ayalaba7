using System;

namespace MyLibrary
{
    [AttributeUsage(AttributeTargets.Class)]
    public class CommentAttribute : Attribute
    {
        public string Comment { get; }
        public CommentAttribute(string comment) => Comment = comment;
    }
}
