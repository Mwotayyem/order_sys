using System.Security.Claims;
using System.Security.Principal;

namespace MCE_Electronic_Orders.Auth
{
    public class MCEPrincipal : ClaimsPrincipal
    {
        public MCEPrincipal(ClaimsPrincipal principal) : base(principal)
        {
        }

        public override bool IsInRole(string role)
        {
            return HasClaim(ClaimTypes.Role, role);
        }
    }
}
