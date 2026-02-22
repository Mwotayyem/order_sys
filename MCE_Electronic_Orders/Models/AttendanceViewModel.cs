using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class AttendanceViewModel
    {
        public int Id { get; set; }
        
        [Display(Name = "رقم الموظف")]
        public int EmpCode { get; set; }
        
        [Display(Name = "الرقم العسكري")]
        public string MilitaryNo { get; set; }
        
        [Display(Name = "وقت البصمة")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd HH:mm:ss}", ApplyFormatInEditMode = true)]
        public DateTime PunchTime { get; set; }
        
        [Display(Name = "اسم الجهاز")]
        public string TerminalAlias { get; set; }
    }

    public class AttendanceSearchModel
    {
        public int? EmpCode { get; set; }
        public string MilitaryNo { get; set; }
        public DateTime? SearchDate { get; set; }
    }
}
