using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Data.Sqlite;
using Dapper;
using MyLibrary;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

string DbFile = Path.Combine(AppContext.BaseDirectory, "Reflection.db");

// === Step 1: Reflection & DB Generation ===
if (File.Exists(DbFile)) File.Delete(DbFile);
using var conn = new SqliteConnection($"Data Source={DbFile}");
conn.Open();

// Create schema
conn.Execute(@"
CREATE TABLE Classes (Id INTEGER PRIMARY KEY, Name TEXT, Comment TEXT);
CREATE TABLE Properties (Id INTEGER PRIMARY KEY, ClassId INTEGER, Name TEXT, Type TEXT);
CREATE TABLE Methods (Id INTEGER PRIMARY KEY, ClassId INTEGER, Name TEXT, Signature TEXT);
CREATE TABLE Attributes (Id INTEGER PRIMARY KEY, ClassId INTEGER, Type TEXT, Data TEXT);
CREATE TABLE Instances (Id INTEGER PRIMARY KEY, ClassName TEXT, JsonData TEXT);
");

Assembly asm = Assembly.GetAssembly(typeof(Person))!;
foreach (var type in asm.GetTypes().Where(t => t.IsClass))
{
    var comment = type.GetCustomAttribute<CommentAttribute>()?.Comment ?? "";
    long classId = conn.ExecuteScalar<long>(
        "INSERT INTO Classes (Name, Comment) VALUES (@n, @c); SELECT last_insert_rowid();",
        new { n = type.FullName, c = comment });

    foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        conn.Execute("INSERT INTO Properties (ClassId, Name, Type) VALUES (@cid,@n,@t)",
            new { cid = classId, n = prop.Name, t = prop.PropertyType.Name });

    foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
    {
        if (m.IsSpecialName) continue;
        string sig = $"{m.ReturnType.Name} {m.Name}({string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name))})";
        conn.Execute("INSERT INTO Methods (ClassId, Name, Signature) VALUES (@cid,@n,@s)",
            new { cid = classId, n = m.Name, s = sig });
    }

    foreach (var attr in type.GetCustomAttributes())
        conn.Execute("INSERT INTO Attributes (ClassId, Type, Data) VALUES (@cid,@t,@d)",
            new { cid = classId, t = attr.GetType().Name, d = attr.ToString() });
}

// === Step 2: Fill DB with 20 demo objects ===
var random = new Random();
string[] names = { "Alice", "Bob", "Charlie", "David", "Eve", "Frank", "Grace", "Helen", "Ivan", "Julia", "Kevin", "Laura", "Mike", "Nina", "Oscar", "Paul", "Quinn", "Rita", "Sam", "Tina" };
string[] unis = { "MIT", "Stanford", "Harvard", "Oxford", "Cambridge" };
string[] subjects = { "Math", "Physics", "CS", "Biology", "History" };
string[] courses = { "Programming 101", "Databases", "AI Basics", "Networking", "Philosophy" };

// 10 студентов
for (int i = 0; i < 10; i++)
{
    var student = new Student
    {
        Name = names[random.Next(names.Length)],
        Age = random.Next(18, 25),
        University = unis[random.Next(unis.Length)]
    };
    var json = System.Text.Json.JsonSerializer.Serialize(student);
    conn.Execute("INSERT INTO Instances (ClassName, JsonData) VALUES (@c,@j)", new { c = "Student", j = json });
}

// 5 преподавателей
for (int i = 0; i < 5; i++)
{
    var teacher = new Teacher
    {
        Name = names[random.Next(names.Length)],
        Age = random.Next(30, 60),
        Subject = subjects[random.Next(subjects.Length)]
    };
    var json = System.Text.Json.JsonSerializer.Serialize(teacher);
    conn.Execute("INSERT INTO Instances (ClassName, JsonData) VALUES (@c,@j)", new { c = "Teacher", j = json });
}

// 5 курсов
for (int i = 0; i < 5; i++)
{
    var course = new
    {
        Title = courses[random.Next(courses.Length)],
        Credits = random.Next(1, 6)
    };
    var json = System.Text.Json.JsonSerializer.Serialize(course);
    conn.Execute("INSERT INTO Instances (ClassName, JsonData) VALUES (@c,@j)", new { c = "Course", j = json });
}

Console.WriteLine("✅ Database filled with 20 demo objects.");
Console.WriteLine($"📁 Database created: {DbFile}");
Console.WriteLine("🌐 Starting web server...");

// === Step 3: Web API Endpoints ===
app.MapGet("/", () => Results.Text("Reflection DB Viewer — open /classes, /properties, /methods, /instances"));
app.MapGet("/classes", () => conn.Query("SELECT * FROM Classes"));
app.MapGet("/properties", () => conn.Query("SELECT * FROM Properties"));
app.MapGet("/methods", () => conn.Query("SELECT * FROM Methods"));
app.MapGet("/attributes", () => conn.Query("SELECT * FROM Attributes"));
app.MapGet("/instances", () => conn.Query("SELECT * FROM Instances"));
app.MapGet("/dbdump", () =>
{
    var result = new
    {
        Classes = conn.Query("SELECT * FROM Classes"),
        Properties = conn.Query("SELECT * FROM Properties"),
        Methods = conn.Query("SELECT * FROM Methods"),
        Attributes = conn.Query("SELECT * FROM Attributes"),
        Instances = conn.Query("SELECT * FROM Instances")
    };
    return Results.Json(result);
});

app.Run("http://localhost:5000");
