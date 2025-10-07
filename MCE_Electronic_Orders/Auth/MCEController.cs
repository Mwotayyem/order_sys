using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Principal;

namespace MCE_Electronic_Orders.Auth
{
    public class MCEController : Controller
    {
        private ClaimsPrincipal claimsPrincipal;
        //public void SwitchPrincipal()
        //{
        //    this.claimsPrincipal = new MCEPrincipal(HttpContext.User.Identity);
        //}

        public new MCEPrincipal User
        {
            get
            {
                claimsPrincipal = new MCEPrincipal(HttpContext.User);
                return claimsPrincipal as MCEPrincipal;
            }
        }
    }
}
