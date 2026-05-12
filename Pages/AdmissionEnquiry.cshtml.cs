using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;


namespace UniversityWebsite.Pages
{
    public class AdmissionEnquiryModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public AdmissionEnquiryModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [BindProperty]
        public string Name { get; set; }

        [BindProperty]
        public string Email { get; set; }

        [BindProperty]
        public string Phone { get; set; }

        [BindProperty]
        public string Course { get; set; }

        [BindProperty]
        public string Query { get; set; }

        public string Message { get; set; }

        public void OnGet()
        {
        }

        public void OnPost()
        {
            if (string.IsNullOrEmpty(Name) || string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Phone) || string.IsNullOrEmpty(Course))
            {
                Message = "Please fill all required fields!";
                return;
            }

            string connectionString = _configuration.GetConnectionString("PTUConnection");

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string sql = "INSERT INTO AdmissionEnquiry (Name, Email, Phone, Course, Query) " +
                             "VALUES (@Name, @Email, @Phone, @Course, @Query)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", Name);
                    cmd.Parameters.AddWithValue("@Email", Email);
                    cmd.Parameters.AddWithValue("@Phone", Phone);
                    cmd.Parameters.AddWithValue("@Course", Course);
                    cmd.Parameters.AddWithValue("@Query", Query ?? string.Empty);

                    cmd.ExecuteNonQuery();
                }
            }

            Message = "Enquiry submitted successfully!";
            Name = Email = Phone = Course = Query = string.Empty;
        }
    }
}
