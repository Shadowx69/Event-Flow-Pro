namespace EventFlowPro.Api.Models
{
    public record LoginRequest(string Email, string Password);
    public record LoginResponse(string Token, string Name, string Email);

    public record EventCreateDto(string Title, string? Description, DateTime Date, string Location, int CategoryId, bool IsActive = true);
    public record EventDto(int Id, string Title, string? Description, DateTime Date, string Location, int CategoryId, string CategoryName, bool IsActive);

    public record CategoryDto(int Id, string Name);
    public record CategoryCreateDto(string Name);

    public record AttendeeCreateDto(string Name, string Email, string? Phone, string? Company);
    public record AttendeeDto(int Id, string Name, string Email, string? Phone, string? Company);

    public record RegistrationCreateDto(int EventId, int AttendeeId);
    public record RegistrationDto(int EventId, int AttendeeId, string EventTitle, string AttendeeName, DateTime RegisteredAt, string QrCodeValue);

    public record ManualCheckInRequest(int EventId, int AttendeeId);

    public record QrRequest(string Content, int? PixelsPerModule);

    public record CheckInDto(int Id, int EventId, int AttendeeId, DateTime CheckInTime);
    public record ScanRequest(string Payload);

    public record StatsResponse(int TotalEvents, int TotalAttendees, int TotalCheckIns, Dictionary<string, int> EventsByCategory);

    public record CsvImportSummary(int Inserted, int Skipped);

    public record SelfRegisterRequest(int EventId, string Name, string Email, string? Phone, string? Company, string Format = "png", int? Size = null);

    public record CheckedInAttendeeDto(int Id, string Name, string Email);
    public record CheckInsByEventDto(int EventId, string EventTitle, DateTime EventDate, List<CheckedInAttendeeDto> Attendees);

    public record AttendeeStatusDto(int Id, string FullName, bool CheckedIn, DateTime? CheckedInAt, DateTime? CheckedOutAt, string? CheckedOutBy = null);
}