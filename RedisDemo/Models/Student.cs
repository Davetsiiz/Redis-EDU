namespace RedisDemo.Models;

public class Student
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public int Age { get; set; }
    public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow;
}
