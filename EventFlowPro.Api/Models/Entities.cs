using System.ComponentModel.DataAnnotations;

namespace EventFlowPro.Api.Models
{
    public class Admin
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty; // plain text per requirement
    }

    public class EventCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<Event> Events { get; set; } = new List<Event>();
    }

    public class Event
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime Date { get; set; }
        public string Location { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        public int CategoryId { get; set; }
        public EventCategory? Category { get; set; }

        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    }

    public class Attendee
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Company { get; set; }

        // New checkout-related fields
        public bool CheckedIn { get; set; } = false;
        public DateTime? CheckedInAt { get; set; }
        public DateTime? CheckedOutAt { get; set; }
        public string? CheckedOutBy { get; set; }
        [Timestamp]
        public byte[]? RowVersion { get; set; }

        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    }

    public class Registration
    {
        public int EventId { get; set; }
        public Event? Event { get; set; }
        public int AttendeeId { get; set; }
        public Attendee? Attendee { get; set; }
        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
        public string QrCodeValue { get; set; } = string.Empty; // unique per event-attendee

        public ICollection<CheckIn> CheckIns { get; set; } = new List<CheckIn>();
    }

    public class CheckIn
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public int AttendeeId { get; set; }
        public DateTime CheckInTime { get; set; } = DateTime.UtcNow;

        public Registration? Registration { get; set; }
    }

    public class ActivityLog
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty; // Registration, CheckIn, etc.
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int? EventId { get; set; }
        public int? AttendeeId { get; set; }
    }
}