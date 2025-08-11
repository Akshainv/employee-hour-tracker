using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

public class TimeEntry
{
    public string Id { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime StarTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public string EntryNotes { get; set; } = string.Empty;
    public DateTime? DeletedOn { get; set; }
}

public class Worker
{
    public string EmployeeName { get; set; } = string.Empty;
    public double TotalHoursWorked { get; set; }
}

public class Program
{
    public static async Task Main(string[] args)
    {
        string apiUrl = "https://rc-vault-fap-live-1.azurewebsites.net/api/gettimeentries?code=vO17RnE8vuzXzPJo5eaLLjXjmRW07law99QTD90zat9FfOQJKKUcgQ==";

        var httpClient = new HttpClient();
        var timeEntries = await httpClient.GetFromJsonAsync<List<TimeEntry>>(apiUrl);

        if (timeEntries == null || timeEntries.Count == 0)
        {
            Console.WriteLine("No data retrieved from API.");
            return;
        }

        // Calculate total hours per employee
        var workers = timeEntries
            .GroupBy(t => t.EmployeeName)
            .Select(g => new Worker
            {
                EmployeeName = g.Key,
                TotalHoursWorked = g.Sum(e =>
                {
                    var duration = e.EndTimeUtc - e.StarTimeUtc;
                    return duration.TotalHours;
                })
            })
            .OrderByDescending(w => w.TotalHoursWorked)
            .ToList();

        // Build table rows
        var tableRows = new StringBuilder();
        foreach (var worker in workers)
        {
            string rowClass = worker.TotalHoursWorked < 100 ? " class='low-hours'" : "";
            tableRows.AppendLine($"<tr{rowClass}><td>{worker.EmployeeName}</td><td>{Math.Round(worker.TotalHoursWorked, 2)}</td></tr>");
        }

        // Prepare chart data
        var chartLabels = workers.Select(w => w.EmployeeName).ToList();
        var chartData = workers.Select(w => Math.Round(w.TotalHoursWorked, 2)).ToList();

        // Read template and replace placeholders
        string templatePath = "template.html";
        string html = File.ReadAllText(templatePath);
        html = html.Replace("{{TABLE_ROWS}}", tableRows.ToString());
        html = html.Replace("{{CHART_LABELS}}", JsonSerializer.Serialize(chartLabels));
        html = html.Replace("{{CHART_DATA}}", JsonSerializer.Serialize(chartData));

        // Save final HTML
        string outputPath = "workers_report.html";
        File.WriteAllText(outputPath, html);

        Console.WriteLine($"HTML report created: {Path.GetFullPath(outputPath)}");
    }
}
