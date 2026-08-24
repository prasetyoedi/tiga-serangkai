using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace tiga.Models
{
    public class Department
    {
        [Key]
        public int DepartmentId { get; set; }

        [Required, MaxLength(100)]
        public string DepartmentName { get; set; }

        public ICollection<User> Users { get; set; }
        public ICollection<Booking> Bookings { get; set; }
    }
}