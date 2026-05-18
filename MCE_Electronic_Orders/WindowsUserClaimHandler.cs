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

          
            if (!identity.HasClaim(c => c.Type == ClaimTypes.NameIdentifier))
            {
                identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, appUser.Id));
            }

            var roles = await _userManager.GetRolesAsync(appUser);

            foreach (var role in roles)
            {
                var trimmedRole = role?.Trim();
                if (!string.IsNullOrEmpty(trimmedRole))
                {
                    // ✅ إضافة الدور بطريقتين لضمان التوافق (النسخة النظيفة بدون مسافات)
                    if (!identity.HasClaim(ClaimTypes.Role, trimmedRole))
                    {
                        identity.AddClaim(new Claim(ClaimTypes.Role, trimmedRole));
                    }

                    if (!identity.HasClaim(identity.RoleClaimType, trimmedRole))
                    {
                        identity.AddClaim(new Claim(identity.RoleClaimType, trimmedRole));
                    }

                    // ✅ إضافة أيضاً النسخة الأصلية بالفراغات لو كانت مختلفة
                    if (role != trimmedRole)
                    {
                        if (!identity.HasClaim(ClaimTypes.Role, role))
                        {
                            identity.AddClaim(new Claim(ClaimTypes.Role, role));
                        }

                        if (!identity.HasClaim(identity.RoleClaimType, role))
                        {
                            identity.AddClaim(new Claim(identity.RoleClaimType, role));
                        }
                    }
                }
            }

            return principal;
        }
    }
}