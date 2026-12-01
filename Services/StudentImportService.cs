using NPOI.SS.UserModel;
using STI_VoterSystem.Data;
using STI_VoterSystem.Helpers;
using STI_VoterSystem.Models;

namespace STI_VoterSystem.Services;

public class StudentImportResult
{
    public int Imported { get; set; }
    public int SkippedBlankRows { get; set; }
    public int SkippedDuplicates { get; set; }
    public int TotalRowsRead { get; set; }
}

public interface IStudentImportService
{
    StudentImportResult Import(string filePath);
}

/// <summary>
/// One-time importer for the official "Students_Master.xls" workbook. Reads
/// every sheet, skips blank rows and duplicates, and stores each student in
/// RegisteredStudents under a normalized name.
/// </summary>
public class StudentImportService : IStudentImportService
{
    private readonly ApplicationDbContext _context;

    public StudentImportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public StudentImportResult Import(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new InvalidOperationException("Enter the path to the master student list.");

        filePath = Environment.ExpandEnvironmentVariables(filePath.Trim());

        if (!File.Exists(filePath))
            throw new FileNotFoundException("The student list file was not found.", filePath);

        var result = new StudentImportResult();

        var knownNames = _context.RegisteredStudents
            .Select(r => r.NormalizedName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        using var stream = File.OpenRead(filePath);
        using IWorkbook workbook = WorkbookFactory.Create(stream);
        var formatter = new DataFormatter();

        var newStudents = new List<RegisteredStudent>();

        for (var sheetIndex = 0; sheetIndex < workbook.NumberOfSheets; sheetIndex++)
        {
            var sheet = workbook.GetSheetAt(sheetIndex);
            if (sheet == null)
                continue;

            var headerSkipped = false;

            for (var rowIndex = sheet.FirstRowNum; rowIndex <= sheet.LastRowNum; rowIndex++)
            {
                var row = sheet.GetRow(rowIndex);
                var name = GetCellText(row, 0, formatter).Trim();

                if (!headerSkipped && name.Equals("NAME", StringComparison.OrdinalIgnoreCase))
                {
                    headerSkipped = true;
                    continue;
                }

                if (row == null)
                {
                    result.SkippedBlankRows++;
                    continue;
                }

                result.TotalRowsRead++;

                if (string.IsNullOrWhiteSpace(name))
                {
                    result.SkippedBlankRows++;
                    continue;
                }

                var normalizedName = StudentNameNormalizer.Normalize(name);
                if (string.IsNullOrWhiteSpace(normalizedName))
                {
                    result.SkippedBlankRows++;
                    continue;
                }

                if (!knownNames.Add(normalizedName))
                {
                    result.SkippedDuplicates++;
                    continue;
                }

                newStudents.Add(new RegisteredStudent
                {
                    FullName = name,
                    Program = GetCellText(row, 1, formatter).Trim(),
                    YearLevel = GetCellText(row, 2, formatter).Trim(),
                    NormalizedName = normalizedName
                });
            }
        }

        if (newStudents.Count > 0)
        {
            _context.RegisteredStudents.AddRange(newStudents);
            _context.SaveChanges();
        }

        result.Imported = newStudents.Count;
        return result;
    }

    private static string GetCellText(IRow? row, int cellIndex, DataFormatter formatter)
    {
        if (row == null)
            return string.Empty;

        var cell = row.GetCell(cellIndex, MissingCellPolicy.RETURN_BLANK_AS_NULL);
        return cell == null ? string.Empty : formatter.FormatCellValue(cell);
    }
}
