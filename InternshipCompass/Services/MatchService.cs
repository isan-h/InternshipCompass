using InternshipCompass.Models;
namespace InternshipCompass.Services;
public record MatchResult(int Score, string Explanation);
public class MatchService
{
    public static string[] Tokens(string? source) => (source ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    public MatchResult? Score(ApplicationUser? student, Internship job)
    {
        if (student is null) return null;
        var required = Tokens(job.Skills);
        var skills = Tokens(student.Skills);
        var interests = Tokens(student.Interests);
        int matched = required.Count(x => skills.Contains(x, StringComparer.OrdinalIgnoreCase));
        bool field = student.PreferredFieldId == job.FieldId;
        bool interest = interests.Contains(job.Field.Name, StringComparer.OrdinalIgnoreCase);
        bool mode = student.PreferredMode == job.Mode;
        bool city = string.Equals(student.City?.Trim(), job.City.Trim(), StringComparison.OrdinalIgnoreCase) || job.Mode == WorkMode.Remote;
        // Only preferences supplied by the student contribute; missing job skill data is excluded.
        double earned = 0, possible = 0;
        List<string> reasons = [];
        if (skills.Length > 0 && required.Length > 0) { possible += 50; earned += 50d * matched / required.Length; reasons.Add($"{matched}/{required.Length} skills"); }
        if (student.PreferredFieldId.HasValue || interests.Length > 0) { possible += 25; earned += field || interest ? 25 : 0; reasons.Add(field || interest ? "field match" : "different field"); }
        if (student.PreferredMode.HasValue) { possible += 15; earned += mode ? 15 : 0; reasons.Add(mode ? "preferred work mode" : "different work mode"); }
        if (!string.IsNullOrWhiteSpace(student.City)) { possible += 10; earned += city ? 10 : 0; reasons.Add(city ? "location match" : "different city"); }
        return possible == 0 ? null : new MatchResult((int)Math.Round(earned / possible * 100, MidpointRounding.AwayFromZero), string.Join(" · ", reasons));
    }
}
