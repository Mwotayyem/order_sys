using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders
{
    public class WindowsUserClaimHandler : IClaimsTransformation
    {
        private readonly UserManager<AppUser> _userManager;

        public WindowsUserClaimHandler(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            
            var identity = (ClaimsIdentity)principal.Identity;
            var username = principal.Identity.Name;
            var appUser = await _userManager.FindByNameAsync(username);

            if (appUser == null)
                return principal;

            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, appUser.Id));

            var roles = await _userManager.GetRolesAsync(appUser);

            foreach (var role in roles)
            {
                if (!identity.HasClaim(ClaimTypes.Role, role))
                {
                    identity.AddClaim(new Claim(ClaimTypes.Role, role));
                }
            }
            
            return principal;
        }
    }
}
