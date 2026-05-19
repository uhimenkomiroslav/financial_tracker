using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;
using financial_tracker.Models;
namespace financial_tracker.Controllers

{

    [Authorize]

    public class ManageController : Controller

    {
        private ApplicationSignInManager _signInManager;
        private ApplicationUserManager _userManager;
        public ManageController() { }
        public ApplicationUserManager UserManager
        {
            get => _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            private set => _userManager = value;
        }



        public ApplicationSignInManager SignInManager
        {
            get => _signInManager ?? HttpContext.GetOwinContext().Get<ApplicationSignInManager>();
            private set => _signInManager = value;
        }


        // --- ГОЛОВНА СТОРІНКА ПРОФІЛЮ ---

        public async Task<ActionResult> Index(ManageMessageId? message)

        {

            var userId = User.Identity.GetUserId<int>();

            var user = await UserManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction("Login", "Account");
            ViewBag.AvatarUrl = user.ProfileImagePath;
            ViewBag.UserEmail = user.Email;
            var model = new IndexViewModel

            {
                HasPassword = true,
                Logins = await UserManager.GetLoginsAsync(userId)
            };
            return View(model);

        }

        [HttpPost]

        [ValidateAntiForgeryToken]

        public async Task<ActionResult> UpdateName(string newName)

        {
            if (string.IsNullOrWhiteSpace(newName)) return Json(new { success = false });
            var userId = User.Identity.GetUserId<int>();

            var user = await UserManager.FindByIdAsync(userId);
            if (user != null)

            {

                user.UserName = newName;

                var result = await UserManager.UpdateAsync(user);

                if (result.Succeeded)

                {

                    await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);

                    return Json(new { success = true });

                }

            }

            return Json(new { success = false });

        }



        // --- ОНОВЛЕННЯ ПОШТИ ---

        [HttpPost]

        [ValidateAntiForgeryToken]

        public async Task<ActionResult> UpdateEmail(string newEmail)

        {

            if (string.IsNullOrWhiteSpace(newEmail)) return Json(new { success = false });
            var userId = User.Identity.GetUserId<int>();

            var user = await UserManager.FindByIdAsync(userId);

            if (user != null)

            {

                user.Email = newEmail;

                // Ми також оновлюємо UserName, щоб вхід по пошті працював стабільно

                user.UserName = newEmail;
                var result = await UserManager.UpdateAsync(user);

                if (result.Succeeded)

                {

                    await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);

                    return Json(new { success = true });

                }

            }

            return Json(new { success = false });

        }



        // --- ОНОВЛЕННЯ ПАРОЛЯ (Перейменовано для обходу автозаповнення Chrome) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SubmitSecureData(string secretPayload) // назва параметру теж змінена
        {
            if (string.IsNullOrWhiteSpace(secretPayload)) return Json(new { success = false });

            var userId = User.Identity.GetUserId<int>();

            // 1. Видаляємо старий пароль
            await UserManager.RemovePasswordAsync(userId);

            // 2. Встановлюємо новий пароль
            var result = await UserManager.AddPasswordAsync(userId, secretPayload);

            if (result.Succeeded)
            {
                var user = await UserManager.FindByIdAsync(userId);
                await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }



        // --- ОНОВЛЕННЯ АВАТАРА ---

        [HttpPost]

        [ValidateAntiForgeryToken]

        public async Task<ActionResult> UpdateAvatar(string avatarName)

        {

            if (string.IsNullOrEmpty(avatarName)) return Json(new { success = false });
            var userId = User.Identity.GetUserId<int>();

            var user = await UserManager.FindByIdAsync(userId);
            if (user != null)

            {

                user.ProfileImagePath = "/Content/Images/" + avatarName;

                var result = await UserManager.UpdateAsync(user);

                if (result.Succeeded) return Json(new { success = true });

            }

            return Json(new { success = false });

        }



        protected override void Dispose(bool disposing)

        {

            if (disposing)

            {
                if (_userManager != null) _userManager.Dispose();
                if (_signInManager != null) _signInManager.Dispose();

            }
            base.Dispose(disposing);
        }
        public enum ManageMessageId { ChangePasswordSuccess, Error }
        private IAuthenticationManager AuthenticationManager => HttpContext.GetOwinContext().Authentication;
    }
}