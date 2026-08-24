using Microsoft.EntityFrameworkCore;
using tiga.Models;
using tiga.Models.Enums;
using System.Collections.Generic;
using System.Reflection.Emit;
using tiga.Models;

namespace tiga.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Department> Departments { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Booking> Bookings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Seed Departments
            modelBuilder.Entity<Department>().HasData(
                new Department { DepartmentId = 1, DepartmentName = "Engineering" },
                new Department { DepartmentId = 2, DepartmentName = "Sales" },
                new Department { DepartmentId = 3, DepartmentName = "Marketing" },
                new Department { DepartmentId = 4, DepartmentName = "HR" }
            );

            // Seed Rooms
            modelBuilder.Entity<Room>().HasData(
                new Room { RoomId = 1, RoomCode = "R-01", RoomName = "Meeting A", Capacity = 10, Facilities = "Projector, Whiteboard" },
                new Room { RoomId = 2, RoomCode = "R-02", RoomName = "Meeting B", Capacity = 8, Facilities = "TV, Conference Phone" },
                new Room { RoomId = 3, RoomCode = "R-03", RoomName = "Conf. Hall", Capacity = 50, Facilities = "Stage, Sound System" },
                new Room { RoomId = 4, RoomCode = "R-04", RoomName = "Lab B", Capacity = 15, Facilities = "Computers, Lab Equipment" },
                new Room { RoomId = 5, RoomCode = "R-05", RoomName = "Training", Capacity = 20, Facilities = "Projector, Tables" }
            );

            // Seed Users (simplified passwords, use hashing in real)
            modelBuilder.Entity<User>().HasData(
                new User { UserId = 1, FullName = "Admin User", Email = "admin@roombook.com", PasswordHash = "Admin123!", Role = UserRole.Admin, DepartmentId = 1 },
                new User { UserId = 2, FullName = "User One", Email = "user1@roombook.com", PasswordHash = "User123!", Role = UserRole.User, DepartmentId = 2 },
                new User { UserId = 3, FullName = "User Two", Email = "user2@roombook.com", PasswordHash = "User123!", Role = UserRole.User, DepartmentId = 3 }
            );

            // Seed some sample bookings
            modelBuilder.Entity<Booking>().HasData(
                new Booking { BookingId = 1, RoomId = 1, UserId = 2, DepartmentId = 2, StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(9), EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11), Status = BookingStatus.Approved, RejectionReason = "" },
                new Booking { BookingId = 2, RoomId = 3, UserId = 3, DepartmentId = 3, StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(13), EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(15), Status = BookingStatus.Approved, RejectionReason = "" },
                new Booking { BookingId = 3, RoomId = 4, UserId = 2, DepartmentId = 2, StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(13), EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(15), Status = BookingStatus.Pending, RejectionReason = "" }
            );
        }
    }
}