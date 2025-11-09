using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Data.Sqlite;
using Dapper;
using MyLibrary;
using Xunit;

public class ReflectionWebTests
{
    [Fact]
    public void ReflectionCanLoadAssembly()
    {
        Assembly asm = Assembly.GetAssembly(typeof(Person));
        Assert.NotNull(asm);
        
        var types = asm.GetTypes().Where(t => t.IsClass).ToList();
        Assert.True(types.Count >= 3, "Should have at least 3 classes");
    }
    
    [Fact]
    public void PersonClassHasCommentAttribute()
    {
        var type = typeof(Person);
        var attr = type.GetCustomAttribute<CommentAttribute>();
        
        Assert.NotNull(attr);
        Assert.Equal("Base person class", attr.Comment);
    }
    
    [Fact]
    public void StudentHasUniversityProperty()
    {
        var type = typeof(Student);
        var prop = type.GetProperty("University");
        
        Assert.NotNull(prop);
        Assert.Equal(typeof(string), prop.PropertyType);
    }
    
    [Fact]
    public void TeacherHasTeachMethod()
    {
        var type = typeof(Teacher);
        var method = type.GetMethod("Teach");
        
        Assert.NotNull(method);
        Assert.Equal(typeof(void), method.ReturnType);
    }
    
    [Fact]
    public void CanCreateDatabaseWithReflection()
    {
        string dbFile = Path.GetTempFileName();
        
        try
        {
            using var conn = new SqliteConnection($"Data Source={dbFile}");
            conn.Open();
            
            conn.Execute(@"
                CREATE TABLE Classes (Id INTEGER PRIMARY KEY, Name TEXT, Comment TEXT);
                CREATE TABLE Properties (Id INTEGER PRIMARY KEY, ClassId INTEGER, Name TEXT, Type TEXT);
            ");
            
            Assembly asm = Assembly.GetAssembly(typeof(Person))!;
            foreach (var type in asm.GetTypes().Where(t => t.IsClass))
            {
                var comment = type.GetCustomAttribute<CommentAttribute>()?.Comment ?? "";
                long classId = conn.ExecuteScalar<long>(
                    "INSERT INTO Classes (Name, Comment) VALUES (@n, @c); SELECT last_insert_rowid();",
                    new { n = type.FullName, c = comment });
                
                foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    conn.Execute("INSERT INTO Properties (ClassId, Name, Type) VALUES (@cid,@n,@t)",
                        new { cid = classId, n = prop.Name, t = prop.PropertyType.Name });
                }
            }
            
            var classCount = conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Classes");
            Assert.True(classCount >= 3, "Should have at least 3 classes in database");
        }
        finally
        {
            if (File.Exists(dbFile))
                File.Delete(dbFile);
        }
    }
    
    [Fact]
    public void CanSerializeAndDeserializeStudent()
    {
        var student = new Student
        {
            Name = "Alice",
            Age = 20,
            University = "MIT"
        };
        
        var json = System.Text.Json.JsonSerializer.Serialize(student);
        Assert.Contains("Alice", json);
        Assert.Contains("MIT", json);
        
        var deserialized = System.Text.Json.JsonSerializer.Deserialize<Student>(json);
        Assert.NotNull(deserialized);
        Assert.Equal("Alice", deserialized.Name);
        Assert.Equal(20, deserialized.Age);
    }
}
