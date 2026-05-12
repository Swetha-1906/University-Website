using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace UniversityWebsite.Pages
{
    public class FeePortalModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;

        public FeePortalModel(IConfiguration configuration, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _env = env;
        }

        [BindProperty]
        public string RegistrationNumber { get; set; }

        [BindProperty]
        public string TransactionId { get; set; } 

        [BindProperty]
        public IFormFile PaymentScreenshot { get; set; } 

        public string Message { get; set; }

        public string PhotoPath { get; set; }
        public string Name { get; set; }
        public string Course { get; set; }
        public int Semester { get; set; }
        public decimal TuitionFee { get; set; }
        public decimal LabFee { get; set; }
        public decimal LibraryFee { get; set; }
        public decimal HostelFee { get; set; }
        public decimal OtherCharges { get; set; }
        public decimal TotalFee => TuitionFee + LabFee + LibraryFee + HostelFee + OtherCharges;

        public bool ShowFeeDetails { get; set; } = false;
        public bool ShowPayButton { get; set; } = false;

        public void OnGet() { }

        public void OnPost()
        {
            string connStr = _configuration.GetConnectionString("PTUConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string studentQuery = @"SELECT s.StudentId, s.RegNo, s.Name, s.Semester, s.IsFeePaid, 
                                               s.PhotoFileName, c.CourseName 
                                        FROM Students s 
                                        INNER JOIN Courses c ON s.CourseId = c.CourseId 
                                        WHERE s.RegNo=@RegNo";

                using (SqlCommand cmd = new SqlCommand(studentQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@RegNo", RegistrationNumber);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            PhotoPath = GetValue(reader["PhotoFileName"], "");
                            Name = GetValue(reader["Name"], "");
                            Course = GetValue(reader["CourseName"], "");
                            Semester = GetValue(reader["Semester"], 0);
                            bool isPaid = GetValue(reader["IsFeePaid"], false);
                            int studentId = GetValue(reader["StudentId"], 0);

                            reader.Close();

                            string feeQuery = "SELECT * FROM StudentFees WHERE StudentId=@StudentId";
                            using (SqlCommand feeCmd = new SqlCommand(feeQuery, conn))
                            {
                                feeCmd.Parameters.AddWithValue("@StudentId", studentId);
                                using (SqlDataReader feeReader = feeCmd.ExecuteReader())
                                {
                                    if (feeReader.Read())
                                    {
                                        TuitionFee = GetValue(feeReader["TuitionFee"], 0m);
                                        LabFee = GetValue(feeReader["LabFee"], 0m);
                                        LibraryFee = GetValue(feeReader["LibraryFee"], 0m);
                                        HostelFee = GetValue(feeReader["HostelFee"], 0m);
                                        OtherCharges = GetValue(feeReader["OtherCharges"], 0m);

                                        ShowFeeDetails = true;
                                        ShowPayButton = !isPaid;

                                        if (isPaid)
                                            Message = "Fees already paid!";
                                    }
                                    else
                                    {
                                        Message = "Fee details not found!";
                                    }
                                }
                            }
                        }
                        else
                        {
                            Message = "Invalid Registration Number!";
                        }
                    }
                }
            }
        }

        public IActionResult OnPostPay()
        {
            string connStr = _configuration.GetConnectionString("PTUConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string studentQuery = "SELECT StudentId, IsFeePaid FROM Students WHERE RegNo=@RegNo";
                int studentId = 0;
                bool isPaid = false;

                using (SqlCommand cmd = new SqlCommand(studentQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@RegNo", RegistrationNumber);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            studentId = GetValue(reader["StudentId"], 0);
                            isPaid = GetValue(reader["IsFeePaid"], false);
                        }
                        else
                        {
                            Message = "Invalid Registration Number!";
                            ShowFeeDetails = false;
                            ShowPayButton = false;
                            return Page();
                        }
                    }
                }

                if (!isPaid)
                {
                    string screenshotPath = null;
                    if (PaymentScreenshot != null && PaymentScreenshot.Length > 0)
                    {
                        string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                        if (!Directory.Exists(uploadsFolder))
                            Directory.CreateDirectory(uploadsFolder);

                        string fileName = $"{Guid.NewGuid()}_{PaymentScreenshot.FileName}";
                        string filePath = Path.Combine(uploadsFolder, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            PaymentScreenshot.CopyTo(stream);
                        }

                        screenshotPath = "uploads/" + fileName;
                    }


                    string updateQuery = @"UPDATE Students 
                                           SET IsFeePaid=1, 
                                               TransactionId=@TransactionId, 
                                               PaymentScreenshot=@Screenshot 
                                           WHERE StudentId=@StudentId";

                    using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@StudentId", studentId);
                        updateCmd.Parameters.AddWithValue("@TransactionId", TransactionId ?? "");
                        updateCmd.Parameters.AddWithValue("@Screenshot", (object?)screenshotPath ?? DBNull.Value);
                        updateCmd.ExecuteNonQuery();
                    }

                    Message = "Payment submitted successfully!";
                }
                else
                {
                    Message = "Fees were already paid!";
                }


                return Page();
            }

        }

        private T GetValue<T>(object dbValue, T defaultValue)
        {
            return dbValue != DBNull.Value ? (T)Convert.ChangeType(dbValue, typeof(T)) : defaultValue;
        }
    }
}
