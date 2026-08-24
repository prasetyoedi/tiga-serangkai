using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace tiga.Models
{
    public class Room
    {
        [Key]
        public int RoomId { get; set; }

        [Required, MaxLength(50)]
        public string RoomName { get; set; }

        [Required, MaxLength(20)]
        public string RoomCode { get; set; }

        public int Capacity { get; set; }

        [MaxLength(500)]
        public string Facilities { get; set; }

        public ICollection<Booking> Bookings { get; set; }
    }
}