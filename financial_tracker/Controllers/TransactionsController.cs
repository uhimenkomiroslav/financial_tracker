using System;
using System.Linq;
using System.Web.Mvc;
using financial_tracker.Models;
using Microsoft.AspNet.Identity;
using System.Data.Entity;

namespace financial_tracker.Controllers
{
    [Authorize]
    public class TransactionsController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index(string category = null, DateTime? dateFrom = null, DateTime? dateTo = null, decimal? minAmount = null, decimal? maxAmount = null)
        {
            var userId = Convert.ToInt32(User.Identity.GetUserId());

            // Починаємо запит
            var query = db.Transactions.Where(t => t.UserId == userId);

            // Фільтр по категорії
            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(t => t.Category == category);
            }

            // Фільтр по датах
            if (dateFrom.HasValue)
            {
                query = query.Where(t => t.Date >= dateFrom.Value);
            }
            if (dateTo.HasValue)
            {
                // Додаємо кінець дня, щоб захопити транзакції за останню обрану дату
                var endOfDay = dateTo.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(t => t.Date <= endOfDay);
            }

            // Фільтр по сумі (враховуємо модуль, щоб фільтрувати і витрати, і доходи разом)
            if (minAmount.HasValue)
            {
                query = query.Where(t => Math.Abs(t.Amount) >= minAmount.Value);
            }
            if (maxAmount.HasValue)
            {
                query = query.Where(t => Math.Abs(t.Amount) <= maxAmount.Value);
            }

            var transactions = query.OrderByDescending(t => t.Date).ToList();

            // Передаємо список категорій для випадаючого списку у фільтрі
            ViewBag.Categories = db.Transactions
                .Where(t => t.UserId == userId)
                .Select(t => t.Category)
                .Distinct()
                .ToList();

            return View(transactions);
        }

        // УНІВЕРСАЛЬНИЙ МЕТОД: Створення та Редагування
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Save(int id, string amount, string type, string category, string note, string date)
        {
            var userId = Convert.ToInt32(User.Identity.GetUserId());
            DateTime transDate = DateTime.TryParse(date, out var dt) ? dt : DateTime.Now;

            // ВИПРАВЛЕННЯ: Читаємо суму незалежно від коми чи крапки
            string normalizedAmount = amount.Replace(",", ".");
            decimal parsedAmount = decimal.Parse(normalizedAmount, System.Globalization.CultureInfo.InvariantCulture);

            decimal finalAmount = type == "Expense" ? -Math.Abs(parsedAmount) : Math.Abs(parsedAmount);

            var categoryObj = db.Categories.FirstOrDefault(c => c.Name == category)
                             ?? db.Categories.Add(new Category { Name = category, Icon = "💰" });
            db.SaveChanges();

            var user = db.Users.Find(userId);

            if (id == 0) // НОВИЙ ЗАПИС
            {
                var transaction = new Transaction
                {
                    UserId = userId,
                    Amount = finalAmount,
                    Type = type,
                    Category = category,
                    Note = note ?? "",
                    Date = transDate,
                    Category_Id = categoryObj.Id
                };
                if (user != null) user.Balance += finalAmount;
                db.Transactions.Add(transaction);
            }
            else // РЕДАГУВАННЯ
            {
                var trans = db.Transactions.FirstOrDefault(t => t.Id == id && t.UserId == userId);
                if (trans != null)
                {
                    if (user != null) user.Balance = (user.Balance - trans.Amount) + finalAmount;
                    trans.Amount = finalAmount;
                    trans.Type = type;
                    trans.Category = category;
                    trans.Note = note ?? "";
                    trans.Date = transDate;
                    trans.Category_Id = categoryObj.Id;
                }
            }

            db.SaveChanges();
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var userId = Convert.ToInt32(User.Identity.GetUserId());
            var transaction = db.Transactions.FirstOrDefault(t => t.Id == id && t.UserId == userId);

            if (transaction != null)
            {
                var user = db.Users.Find(userId);
                if (user != null) user.Balance -= transaction.Amount;
                db.Transactions.Remove(transaction);
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}