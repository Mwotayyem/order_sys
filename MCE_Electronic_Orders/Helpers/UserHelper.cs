using MCE_Electronic_Orders.Models;

namespace MCE_Electronic_Orders.Helpers
{
    public static class UserHelper
    {
        /// <summary>
        /// يتحقق ما إذا كان المستخدم يمتلك صلاحيات استكشاف كافة الأسواق (مدير أو مستودع)
        /// </summary>
        public static bool IsPowerUser(this AppUser user)
        {
            return user != null && (user.USERTYPE == 3 || user.BRANCHID == "990");
        }
    }
}
