using System;

namespace MCE_Electronic_Orders.Models
{
    public class UserViewModel
    {
        public string Id { get; set; }
        public string PhoneNum { get; set; }
        public string BranchId { get; set; }
        public string MarketName { get; set; }
        public int UserType { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string ArabicName { get; set; }  // الاسم العربي
    }
}
