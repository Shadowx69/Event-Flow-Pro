using CsvHelper;
using CsvHelper.Configuration;
using EventFlowPro.Api.Data;
using EventFlowPro.Api.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.IO.Compression;

namespace EventFlowPro.Api.Services
{
    public interface ICsvService
    {
        Task<byte[]> ExportAttendeesAsync(IEnumerable<Attendee> attendees);
        Task<List<Attendee>> ImportAttendeesAsync(Stream csvStream);
        Task<byte[]> ExportRegistrationsAsync(IEnumerable<Registration> regs);
    }

    public interface IReportService
    {
        Task<(int events, int attendees, int checkIns)> GetCountsAsync();
        Task<Dictionary<string, int>> GetEventsByCategoryAsync();
        Task<byte[]> GenerateAttendancePdfAsync(int eventId);
    }

    public class CsvService : ICsvService
    {
        public async Task<byte[]> ExportAttendeesAsync(IEnumerable<Attendee> attendees)
        {
            await using var ms = new MemoryStream();
            await using var sw = new StreamWriter(ms);
            using var csv = new CsvWriter(sw, CultureInfo.InvariantCulture);
            csv.WriteHeader<AttendeeExport>();
            await csv.NextRecordAsync();
            foreach (var a in attendees)
            {
                csv.WriteRecord(new AttendeeExport { Name = a.Name, Email = a.Email, Phone = a.Phone, Company = a.Company });
                await csv.NextRecordAsync();
            }
            await sw.FlushAsync();
            return ms.ToArray();
        }

        public async Task<List<Attendee>> ImportAttendeesAsync(Stream csvStream)
        {
            using var sr = new StreamReader(csvStream);
            using var csv = new CsvReader(sr, CultureInfo.InvariantCulture);
            var records = csv.GetRecords<AttendeeExport>();
            return await Task.FromResult(records.Select(r => new Attendee
            {
                Name = r.Name ?? string.Empty,
                Email = r.Email ?? string.Empty,
                Phone = r.Phone,
                Company = r.Company
            }).ToList());
        }

        public async Task<byte[]> ExportRegistrationsAsync(IEnumerable<Registration> regs)
        {
            await using var ms = new MemoryStream();
            await using var sw = new StreamWriter(ms);
            using var csv = new CsvWriter(sw, CultureInfo.InvariantCulture);
            csv.WriteHeader<RegistrationExport>();
            await csv.NextRecordAsync();
            foreach (var r in regs)
            {
                csv.WriteRecord(new RegistrationExport
                {
                    EventId = r.EventId,
                    AttendeeId = r.AttendeeId,
                    EventTitle = r.Event?.Title ?? string.Empty,
                    AttendeeName = r.Attendee?.Name ?? string.Empty,
                    RegisteredAt = r.RegisteredAt
                });
                await csv.NextRecordAsync();
            }
            await sw.FlushAsync();
            return ms.ToArray();
        }

        private record AttendeeExport
        {
            public string? Name { get; set; }
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public string? Company { get; set; }
        }

        private record RegistrationExport
        {
            public int EventId { get; set; }
            public int AttendeeId { get; set; }
            public string EventTitle { get; set; } = string.Empty;
            public string AttendeeName { get; set; } = string.Empty;
            public DateTime RegisteredAt { get; set; }
        }
    }

    public class ReportService : IReportService
    {
        private readonly EventFlowDbContext _db;
        public ReportService(EventFlowDbContext db)
        {
            _db = db;
        }

        public async Task<(int events, int attendees, int checkIns)> GetCountsAsync()
        {
            var ev = await _db.Events.CountAsync();
            var at = await _db.Attendees.CountAsync();
            var ci = await _db.CheckIns.CountAsync();
            return (ev, at, ci);
        }

        public async Task<Dictionary<string, int>> GetEventsByCategoryAsync()
        {
            return await _db.Events.Include(e => e.Category)
                .GroupBy(e => e.Category!.Name)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Name, x => x.Count);
        }

        public async Task<byte[]> GenerateAttendancePdfAsync(int eventId)
        {
            var ev = await _db.Events.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == eventId);
            if (ev == null) return Array.Empty<byte>();
            var regs = await _db.Registrations.Include(r => r.Attendee).Where(r => r.EventId == eventId).ToListAsync();
            var checkins = await _db.CheckIns.Where(c => c.EventId == eventId).ToListAsync();

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(20);
                    page.Header().Text($"Attendance Report - {ev.Title}").FontSize(18).SemiBold();
                    page.Content().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(40);
                            c.RelativeColumn();
                            c.RelativeColumn();
                            c.ConstantColumn(120);
                        });
                        t.Header(h =>
                        {
                            h.Cell().Text("#");
                            h.Cell().Text("Name");
                            h.Cell().Text("Email");
                            h.Cell().Text("Check-in Time");
                        });
                        int i = 1;
                        foreach (var r in regs)
                        {
                            var ci = checkins.FirstOrDefault(c => c.AttendeeId == r.AttendeeId);
                            t.Cell().Text(i++.ToString());
                            t.Cell().Text(r.Attendee?.Name ?? "");
                            t.Cell().Text(r.Attendee?.Email ?? "");
                            t.Cell().Text(ci != null ? ci.CheckInTime.ToString("u") : "-");
                        }
                    });
                    page.Footer().AlignRight().Text(x =>
                    {
                        x.Span("Generated ");
                        x.Span(DateTime.UtcNow.ToString("u"));
                    });
                });
            });
            return doc.GeneratePdf();
        }
    }
}