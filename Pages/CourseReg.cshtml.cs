using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;

namespace UniversityWebsite.Pages
{
    public class CourseRegistrationModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public CourseRegistrationModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [BindProperty]
        public string RegNo { get; set; }

        [BindProperty]
        public Student Student { get; set; } 

        public List<Subject> Subjects { get; set; }
        public string Message { get; set; }
        public string ErrorMessage { get; set; }

        public void OnPostFetch()
        {
            if (string.IsNullOrEmpty(RegNo))
            {
                ErrorMessage = "Please enter Registration Number!";
                return;
            }

            string connectionString = _configuration.GetConnectionString("PTUConnection");
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();

                var cmd = new SqlCommand(@"
                    SELECT s.StudentId, s.RegNo, s.Name, s.Semester, s.PhotoFileName,
                           s.CourseId, s.DepartmentId, c.CourseName, d.DepartmentName
                    FROM Students s
                    INNER JOIN Courses c ON s.CourseId = c.CourseId
                    INNER JOIN Departments d ON s.DepartmentId = d.DepartmentId
                    WHERE s.RegNo = @reg", con);
                cmd.Parameters.AddWithValue("@reg", RegNo);
                var reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    Student = new Student
                    {
                        StudentId = (int)reader["StudentId"],
                        RegNo = reader["RegNo"].ToString(),
                        Name = reader["Name"].ToString(),
                        Semester = (int)reader["Semester"],
                        PhotoPath = reader["PhotoFileName"].ToString(),
                        CourseId = (int)reader["CourseId"],
                        CourseName = reader["CourseName"].ToString(),
                        DepartmentId = (int)reader["DepartmentId"],
                        DepartmentName = reader["DepartmentName"].ToString()
                    };
                }
                else
                {
                    ErrorMessage = "Invalid Registration Number!";
                    return;
                }
                reader.Close();

                Subjects = new List<Subject>();
                cmd = new SqlCommand(@"
                    SELECT * FROM Subjects 
                    WHERE CourseId = @courseId AND DepartmentId = @deptId AND Semester = @sem", con);
                cmd.Parameters.AddWithValue("@courseId", Student.CourseId);
                cmd.Parameters.AddWithValue("@deptId", Student.DepartmentId);
                cmd.Parameters.AddWithValue("@sem", Student.Semester);

                reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    Subjects.Add(new Subject
                    {
                        SubjectId = (int)reader["SubjectId"],
                        SubjectCode = reader["SubjectCode"].ToString(),
                        SubjectName = reader["SubjectName"].ToString(),
                        Credit = Convert.ToDecimal(reader["Credit"]),
                        THLab = reader["THLab"].ToString(),
                        Type = reader["Type"].ToString(),
                        AvailableStaff = new List<Staff>()
                    });
                }
                reader.Close();

                foreach (var sub in Subjects)
                {
                    cmd = new SqlCommand(@"
                        SELECT st.StaffId, st.StaffName 
                        FROM Staff st
                        INNER JOIN SubjectStaff ss ON st.StaffId = ss.StaffId
                        WHERE ss.SubjectId = @subId", con);
                    cmd.Parameters.AddWithValue("@subId", sub.SubjectId);
                    reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        sub.AvailableStaff.Add(new Staff
                        {
                            StaffId = (int)reader["StaffId"],
                            Name = reader["StaffName"].ToString()
                        });
                    }
                    reader.Close();
                }
            }
        }

        public void OnPostSubmit()
        {
            if (Student == null || Student.StudentId == 0)
            {
                ErrorMessage = "Student details are missing. Please fetch student first!";
                return;
            }

            var staffSelections = new Dictionary<int, int>();
            foreach (var key in Request.Form.Keys)
            {
                if (key.StartsWith("StaffSelections["))
                {
                    int subjectId = int.Parse(key.Substring(16, key.Length - 17));
                    if (int.TryParse(Request.Form[key], out int staffId))
                    {
                        staffSelections.Add(subjectId, staffId);
                    }
                }
            }

            if (staffSelections.Count == 0)
            {
                ErrorMessage = "Please select staff for subjects!";
                return;
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("PTUConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    foreach (var sel in staffSelections)
                    {
                        var cmd = new SqlCommand(@"
                            INSERT INTO CourseRegistration(StudentId, SubjectId, StaffId, Semester)
                            VALUES(@studentId, @subjectId, @staffId, @semester)", con);
                        cmd.Parameters.AddWithValue("@studentId", Student.StudentId);
                        cmd.Parameters.AddWithValue("@subjectId", sel.Key);
                        cmd.Parameters.AddWithValue("@staffId", sel.Value);
                        cmd.Parameters.AddWithValue("@semester", Student.Semester);
                        cmd.ExecuteNonQuery();
                    }
                }
                Message = "Course Registration Successful!";
            }
            catch
            {
                ErrorMessage = "Error during registration!";
            }
        }
    }

    public class Student
    {
        public int StudentId { get; set; }
        public string RegNo { get; set; }
        public string Name { get; set; }
        public int Semester { get; set; }
        public string PhotoPath { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }
    }

    public class Subject
    {
        public int SubjectId { get; set; }
        public string SubjectCode { get; set; }
        public string SubjectName { get; set; }
        public decimal Credit { get; set; }
        public string THLab { get; set; }
        public string Type { get; set; }
        public List<Staff> AvailableStaff { get; set; }
    }

    public class Staff
    {
        public int StaffId { get; set; }
        public string Name { get; set; }
    }
}
