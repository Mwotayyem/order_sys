using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MCE_Electronic_Orders.Controllers
{
    public class ShiftController : Controller
    {
        private readonly ModelContext _context;
        private readonly IWebHostEnvironment _hostingEnvironment;

        public ShiftController(ModelContext context, IWebHostEnvironment hostingEnvironment)
        {
            _context = context;
            _hostingEnvironment = hostingEnvironment;
        }

        public IActionResult Index(int? year, int? month)
        {
            var selectedYear = year ?? DateTime.Now.Year;
            var selectedMonth = month ?? DateTime.Now.Month;

            ViewData["Year"] = selectedYear;
            ViewData["Month"] = selectedMonth;

            var assignments = _context.ShiftAssignments
                .Where(sa => sa.Year == selectedYear && sa.Month == selectedMonth)
                .Include(sa => sa.Person)
                .OrderBy(sa => sa.ShiftDate)
                .ToList();

            return View(assignments);
        }

        [HttpPost]
        public async Task<IActionResult> GenerateShifts(int year, int month)
        {
            try
            {
                // 1. Clear existing assignments for this month/year (Explicitly materialize to ensure removal)
                var existingAssignments = await _context.ShiftAssignments
                    .Where(s => s.Year == year && s.Month == month)
                    .ToListAsync();

                if (existingAssignments.Any())
                {
                    _context.ShiftAssignments.RemoveRange(existingAssignments);
                    await _context.SaveChangesAsync(); 
                }

                // 2. Get all persons
                var persons = await _context.Persons.ToListAsync();
                if (!persons.Any())
                {
                    TempData["Error"] = "لا يوجد موظفين في قاعدة البيانات.";
                    return RedirectToAction("Index", new { year, month });
                }

                int daysInMonth = DateTime.DaysInMonth(year, month);
                var random = new Random();
                var assignments = new List<ShiftAssignment>();

                // Track how many people are assigned to each day (to balance load)
                // Index 0 unused, 1..31 used
                int[] dailyLoad = new int[daysInMonth + 1];

                // Calculate Previous Month info for rotation
                var currentMonthDate = new DateTime(year, month, 1);
                var prevMonthDate = currentMonthDate.AddMonths(-1);
                int prevYear = prevMonthDate.Year;
                int prevMonth = prevMonthDate.Month;

                // Shuffle persons to ensure fairness in priority
                persons = persons.OrderBy(x => random.Next()).ToList();

                // 3. Assign 2 days to each person
                foreach (var person in persons)
                {
                    // Get 'DayOfWeek's used last month
                    var prevMonthDays = await _context.ShiftAssignments
                        .Where(s => s.PersonId == person.Id && s.Year == prevYear && s.Month == prevMonth)
                        .Select(s => s.ShiftDate.DayOfWeek)
                        .Distinct()
                        .ToListAsync();

                    var assignedDaysForPerson = new List<int>();

                    // We need to pick 2 days
                    for (int i = 0; i < 2; i++)
                    {
                        // Create candidate pool: All days 1..End
                        var candidates = Enumerable.Range(1, daysInMonth).ToList();

                        // Filter 1: Exclude days already picked for this person
                        candidates.RemoveAll(d => assignedDaysForPerson.Contains(d));

                        // Filter 2: Min Gap Rule (if this is the 2nd day)
                        if (assignedDaysForPerson.Any())
                        {
                            int existingDay = assignedDaysForPerson.First();
                            // Enforce at least 7 days gap
                            candidates.RemoveAll(d => Math.Abs(d - existingDay) < 7);
                        }

                        // Filter 3: Rotation (Avoid prev month DayOfWeeks) - SOFT Filter
                        // We prefer days that don't match, but if we must, we take them.
                        var preferredCandidates = candidates.Where(d => 
                        {
                            var date = new DateTime(year, month, d);
                            return !prevMonthDays.Contains(date.DayOfWeek);
                        }).ToList();

                        // If we have preferred candidates, use them. Else fall back to all candidates.
                        var finalCandidates = preferredCandidates.Any() ? preferredCandidates : candidates;

                        if (!finalCandidates.Any())
                        {
                            // Could not find a suitable day matching constraints. 
                            // Fallback: Pick purely based on load from original candidates (ignoring rotation/gap if desperate, but let's keep gap)
                            // If gap excludes everything, we might handle it, but for n=2 it shouldn't happen often 
                            // unless month is very short or constraint is too huge.
                             if (candidates.Any()) finalCandidates = candidates;
                             else 
                             {
                                 // Absolute fallback: pick any day not already taken by person
                                 finalCandidates = Enumerable.Range(1, daysInMonth).Except(assignedDaysForPerson).ToList();
                             }
                        }

                        // Selection: Pick the day with the LOWEST dailyLoad
                        // If multiple have same low load, pick randomly among them
                        var bestDay = finalCandidates
                            .OrderBy(d => dailyLoad[d])           // Primary: Balance
                            .ThenBy(d => random.Next())           // Secondary: Randomness
                            .First();

                        assignedDaysForPerson.Add(bestDay);
                        dailyLoad[bestDay]++;
                    }

                    foreach (var day in assignedDaysForPerson)
                    {
                        assignments.Add(new ShiftAssignment
                        {
                            PersonId = person.Id,
                            Year = year,
                            Month = month,
                            ShiftDate = new DateTime(year, month, day)
                        });
                    }
                }

                // 4. Save to DB
                _context.ShiftAssignments.AddRange(assignments);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"تم توليد المناوبات لشهر {month}/{year} بنجاح. (تم توزيع الأحمال وتطبيق فاصل زمني بين المناوبات)";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "حدث خطأ أثناء التوليد: " + ex.Message;
            }

            return RedirectToAction("Index", new { year, month });
        }

        public async Task<IActionResult> DownloadReport(int year, int month)
        {
            var shifts = await _context.ShiftAssignments
                .Include(s => s.Person)
                .Where(s => s.Year == year && s.Month == month)
                .OrderBy(s => s.ShiftDate)
                .ToListAsync();

            if (!shifts.Any())
            {
                TempData["Error"] = "لا توجد مناوبات لهذه الفترة. الرجاء توليد المناوبات أولاً.";
                return RedirectToAction("Index", new { year, month });
            }

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Shifts");
                
                // Headers
                worksheet.Cell(1, 1).Value = "التاريخ";
                worksheet.Cell(1, 2).Value = "اسم الموظف";
                worksheet.Cell(1, 3).Value = "اليوم";

                var headerRange = worksheet.Range("A1:C1");
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;


                // Content
                for (int i = 0; i < shifts.Count; i++)
                {
                    var shift = shifts[i];
                    var row = i + 2;
                    worksheet.Cell(row, 1).Value = shift.ShiftDate.ToString("yyyy-MM-dd");
                    worksheet.Cell(row, 2).Value = shift.Person.Name;
                    worksheet.Cell(row, 3).Value = shift.ShiftDate.ToString("dddd", new System.Globalization.CultureInfo("ar-SA"));
                }

                // Removed AdjustToContents() to avoid System.Drawing.Common exception on some platforms
                // worksheet.Columns().AdjustToContents();
                worksheet.Column(1).Width = 15;
                worksheet.Column(2).Width = 30;
                worksheet.Column(3).Width = 15;

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Shifts_{year}_{month}.xlsx");
                }
            }
        }
    }
}