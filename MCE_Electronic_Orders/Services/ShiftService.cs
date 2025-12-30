using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MCE_Electronic_Orders.Models;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

namespace MCE_Electronic_Orders.Services
{
    public class ShiftService
    {
        private readonly ModelContext _context;

        public ShiftService(ModelContext context)
        {
            _context = context;
        }

        public List<Person> LoadPersonsFromExcel(string filePath)
        {
            var persons = new List<Person>();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var package = new ExcelPackage(new FileInfo(filePath)))
            {
                var worksheet = package.Workbook.Worksheets[0]; // افتراض الورقة الأولى
                var rowCount = worksheet.Dimension.Rows;

                for (int row = 2; row <= rowCount; row++) // افتراض الصف الأول هو العناوين
                {
                    var name = worksheet.Cells[row, 1].Text; // العمود A: الاسم
                    Console.WriteLine($"Row {row}: Name = {name}");

                    if (!string.IsNullOrEmpty(name))
                    {
                        // البحث عن الشخص أو إنشاؤه
                        var person = _context.Persons.FirstOrDefault(p => p.Name == name);
                        if (person == null)
                        {
                            person = new Person { Name = name };
                            _context.Persons.Add(person);
                            _context.SaveChanges(); // حفظ للحصول على Id
                        }

                        // قراءة التواريخ من العمود B فصاعداً
                        for (int col = 2; col <= worksheet.Dimension.End.Column; col++)
                        {
                            var shiftDateText = worksheet.Cells[row, col].Text;
                            Console.WriteLine($"  Col {col}: ShiftDateText = '{shiftDateText}'");
                            if (!string.IsNullOrEmpty(shiftDateText))
                            {
                                // محاولة تحليل التاريخ مباشرة
                                if (DateTime.TryParse(shiftDateText, out var shiftDate))
                                {
                                    Console.WriteLine($"    Parsed Date: {shiftDate}");
                                    // تحقق من عدم وجود مناوبة مكررة
                                    var existing = _context.ShiftAssignments.FirstOrDefault(sa => sa.PersonId == person.Id && sa.ShiftDate == shiftDate);
                                    if (existing == null)
                                    {
                                        _context.ShiftAssignments.Add(new ShiftAssignment
                                        {
                                            PersonId = person.Id,
                                            ShiftDate = shiftDate,
                                            Month = shiftDate.Month,
                                            Year = shiftDate.Year
                                        });
                                    }
                                }
                                else
                                {
                                    Console.WriteLine($"    Failed to parse date: {shiftDateText}");
                                }
                            }
                        }

                        if (!persons.Any(p => p.Id == person.Id))
                        {
                            persons.Add(person);
                        }
                    }
                }

                _context.SaveChanges();
            }

            return persons;
        }

        public void GenerateMonthlyShifts(int year, int month)
        {
            var persons = _context.Persons.ToList();
            if (!persons.Any()) return;

            var daysInMonth = DateTime.DaysInMonth(year, month);
            var shiftsPerPerson = 2; // كل شخص يومان
            var totalShiftsNeeded = daysInMonth;
            var numPersons = persons.Count;

            // حساب عدد الأشخاص المطلوبين: totalShiftsNeeded / shiftsPerPerson
            // لكن إذا لم يكن متساويًا، قد نحتاج إلى تعديل

            // للتوزيع العادل، سنستخدم خوارزمية لتوزيع الأيام بشكل عشوائي لكن عادل

            var random = new Random();
            var availableDays = Enumerable.Range(1, daysInMonth).ToList();
            var assignments = new List<ShiftAssignment>();

            // خلط الأيام
            availableDays = availableDays.OrderBy(x => random.Next()).ToList();

            var personIndex = 0;
            var shiftsAssigned = new Dictionary<int, int>();

            // الحصول على المناوبات الموجودة لهذا الشهر
            var existingAssignments = _context.ShiftAssignments
                .Where(sa => sa.Year == year && sa.Month == month)
                .ToList();

            var assignedDays = existingAssignments.Select(sa => sa.ShiftDate.Day).ToHashSet();

            foreach (var day in availableDays)
            {
                if (assignedDays.Contains(day)) continue; // تخطي الأيام المحجوزة
                // اختيار شخص لم يصل إلى الحد الأقصى
                var eligiblePersons = persons.Where(p => shiftsAssigned[p.Id] < shiftsPerPerson).ToList();
                if (!eligiblePersons.Any()) break;

                var selectedPerson = eligiblePersons[personIndex % eligiblePersons.Count];
                assignments.Add(new ShiftAssignment
                {
                    PersonId = selectedPerson.Id,
                    ShiftDate = new DateTime(year, month, day),
                    Month = month,
                    Year = year
                });
                shiftsAssigned[selectedPerson.Id]++;
                personIndex++;
            }

            _context.ShiftAssignments.AddRange(assignments);
            _context.SaveChanges();
        }

        public byte[] GenerateExcelReport(int year, int month)
        {
            var assignments = _context.ShiftAssignments
                .Where(sa => sa.Year == year && sa.Month == month)
                .Include(sa => sa.Person)
                .OrderBy(sa => sa.ShiftDate)
                .ToList();

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("مناوبات الشهر");

                worksheet.Cells[1, 1].Value = "التاريخ";
                worksheet.Cells[1, 2].Value = "الاسم";

                int row = 2;
                foreach (var assignment in assignments)
                {
                    worksheet.Cells[row, 1].Value = assignment.ShiftDate.ToString("yyyy-MM-dd");
                    worksheet.Cells[row, 2].Value = assignment.Person.Name;
                    row++;
                }

                return package.GetAsByteArray();
            }
        }
    }
}