using financial_tracker.Models;
using Microsoft.AspNet.Identity;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace financial_tracker.Controllers
{
    public class QuestViewModel
    {
        public List<QuestItemViewModel> DailyQuests { get; set; }
        public string MotivationMessage { get; set; }
        public int TotalPoints { get; set; }
    }

    public class QuestItemViewModel
    {
        public Quest Quest { get; set; }
        public int CurrentProgress { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsFailed { get; set; } 
        public bool IsCollected { get; set; }
        public bool CanCollectNow { get; set; }
        public int UniqueInstanceId { get; set; }
    }

    public class HomeController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        [Authorize]
        public ActionResult Index()
        {
            if (User.Identity.IsAuthenticated)
            {
                var userId = User.Identity.GetUserId<int>();
                var user = db.Users.FirstOrDefault(u => u.Id == userId);
                if (user != null)
                {
                    ViewBag.Balance = user.Balance;
                    ViewBag.Points = user.TotalPoints;
                    int usersAhead = db.Users.Count(u => u.TotalPoints > user.TotalPoints);
                    ViewBag.UserRank = usersAhead + 1;
                }
            }
            return View();
        }

        [Authorize]
        public ActionResult Quests()
        {
            var userId = User.Identity.GetUserId<int>();
            var user = db.Users.Find(userId);
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);

            var questPool = GetQuestPool();

            // ОСЬ ЦИХ ДВОХ РЯДКІВ ТОБІ НЕ ВИСТАЧАЛО (вони створюють числа для рандому)
            var seedToday = today.Day + today.Month + today.Year + userId;
            var seedYesterday = yesterday.Day + yesterday.Month + yesterday.Year + userId;

            // Рандом для сьогодні
            var rndToday = new Random(seedToday);
            var dailyQuests = questPool.OrderBy(x => rndToday.Next()).Take(3).ToList();

            // Рандом для вчора
            var rndYesterday = new Random(seedYesterday);
            var yesterdayQuests = questPool.OrderBy(x => rndYesterday.Next()).Take(3).ToList();

            var todayTransactions = db.Transactions.Where(t => t.UserId == userId && DbFunctions.TruncateTime(t.Date) == today).ToList();
            var yesterdayTransactions = db.Transactions.Where(t => t.UserId == userId && DbFunctions.TruncateTime(t.Date) == yesterday).ToList();

            var collectedIds = db.CompletedQuests.Where(cq => cq.UserId == userId).Select(cq => cq.QuestId).ToList();

            var modelList = new List<QuestItemViewModel>();

            foreach (var q in dailyQuests)
            {
                int progress = CalculateProgress(q, todayTransactions);
                int uniqueId = q.Id + seedToday; // Використовуємо seedToday

                bool failed = (q.Type == financial_tracker.Models.QuestType.Saving) && (progress > q.GoalValue);
                bool completedNow = (q.Type == financial_tracker.Models.QuestType.CountTransactions) && (progress >= q.GoalValue);

                modelList.Add(new QuestItemViewModel
                {
                    Quest = q,
                    CurrentProgress = progress,
                    IsCompleted = completedNow,
                    IsFailed = failed,
                    IsCollected = collectedIds.Contains(uniqueId),
                    CanCollectNow = completedNow,
                    UniqueInstanceId = uniqueId
                });
            }

            var userRegDate = user?.RegistrationDate ?? DateTime.MinValue;

            foreach (var q in yesterdayQuests.Where(x => x.Type == financial_tracker.Models.QuestType.Saving))
            {
                if (userRegDate.Date > yesterday) continue;

                int progress = CalculateProgress(q, yesterdayTransactions);
                bool success = progress <= q.GoalValue;
                int uniqueId = q.Id + seedYesterday; // Використовуємо seedYesterday

                if (success && !collectedIds.Contains(uniqueId))
                {
                    modelList.Add(new QuestItemViewModel
                    {
                        Quest = q,
                        CurrentProgress = progress,
                        IsCompleted = true,
                        IsFailed = false,
                        IsCollected = false,
                        CanCollectNow = true,
                        UniqueInstanceId = uniqueId
                    });
                }
            }

            return View(new QuestViewModel
            {
                DailyQuests = modelList,
                MotivationMessage = GetMotivationMessage(),
                TotalPoints = user?.TotalPoints ?? 0
            });
        }

        [Authorize]
        public ActionResult Analytics()
        {
            var userId = User.Identity.GetUserId<int>();
            var user = db.Users.FirstOrDefault(u => u.Id == userId);
            ViewBag.Balance = user?.Balance ?? 0;

            var transactions = db.Transactions
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.Date)
                .ToList();

            var expenses = transactions.Where(t => t.Amount < 0).ToList();

            if (expenses.Any())
            {
                var topCategory = expenses
                    .GroupBy(t => t.Category)
                    .Select(g => new {
                        CategoryName = g.Key,
                        TotalAmount = g.Sum(t => Math.Abs(t.Amount)),
                        TransCount = g.Count()
                    })
                    .OrderByDescending(x => x.TotalAmount)
                    .ThenByDescending(x => x.TransCount)
                    .FirstOrDefault();

                ViewBag.TopCategory = topCategory?.CategoryName;
            }

            return View(transactions);
        }

        [HttpPost]
        [Authorize]
        public ActionResult CollectReward(int questId, int reward)
        {
            var userId = User.Identity.GetUserId<int>();
            var user = db.Users.Find(userId);
            bool alreadyCollected = db.CompletedQuests.Any(cq => cq.UserId == userId && cq.QuestId == questId);

            if (user != null && !alreadyCollected)
            {
                user.TotalPoints += reward;
                db.CompletedQuests.Add(new CompletedQuest
                {
                    UserId = userId,
                    QuestId = questId,
                    PointsAwarded = reward,
                    CompletionDate = DateTime.Now
                });
                db.SaveChanges();
                return Json(new { success = true, newBalance = user.TotalPoints });
            }
            return Json(new { success = false });
        }

        private int CalculateProgress(Quest q, List<Transaction> trans)
        {
            if (q.Type == financial_tracker.Models.QuestType.CountTransactions)
            {
                if (q.Id == 1000) return trans.Count(t => !string.IsNullOrEmpty(t.Note));
                return trans.Count;
            }
            if (q.Type == financial_tracker.Models.QuestType.Saving)
            {
                return (int)trans.Where(t => t.Amount < 0 && (string.IsNullOrEmpty(q.CategoryName) || t.Category.Trim() == q.CategoryName.Trim()))
                                 .Sum(t => Math.Abs(t.Amount));
            }
            return 0;
        }

        private List<Quest> GetQuestPool()
        {
            return new List<Quest> {
        new Quest { Id = 100, Title = "📈 Фінансовий старт", Reward = 10, GoalValue = 1, Type = financial_tracker.Models.QuestType.CountTransactions, Description = "Запиши першу витрату за сьогодні" },
        new Quest { Id = 200, Title = "📊 Дисциплінований", Reward = 15, GoalValue = 3, Type = financial_tracker.Models.QuestType.CountTransactions, Description = "Зафіксуй мінімум 3 будь-які транзакції" },
        new Quest { Id = 300, Title = "🧠 Майстер деталей", Reward = 12, GoalValue = 1, Type = financial_tracker.Models.QuestType.CountTransactions, Description = "Додай хоча б одну нотатку до витрати" },
        new Quest { Id = 400, Title = "🕵️ Контролер", Reward = 20, GoalValue = 5, Type = financial_tracker.Models.QuestType.CountTransactions, Description = "Запиши 5 транзакцій для детального звіту" },
        new Quest { Id = 500, Title = "🥗 Домашня їжа", Reward = 15, GoalValue = 150, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🍕 Продукти", Description = "Витрати на продукти до 150 грн" },
        new Quest { Id = 600, Title = "🚶 Піша прогулянка", Reward = 20, GoalValue = 1, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🚗 Транспорт", Description = "Спробуй сьогодні 0 витрат на транспорт" },
        new Quest { Id = 700, Title = "🧗 Економ-розваги", Reward = 15, GoalValue = 100, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🎮 Розваги", Description = "Витрати на розваги не більше 100 грн" },
        new Quest { Id = 800, Title = "🙅‍♂️ Геть спокуси", Reward = 25, GoalValue = 1, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🛒 Покупки", Description = "День без необов'язкових покупок" },
        new Quest { Id = 900, Title = "🚕 Без спецсигналів", Reward = 15, GoalValue = 1, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🚕 Таксі", Description = "Обійдися сьогодні без таксі" },
        new Quest { Id = 1000, Title = "🏡 Побутовий ліміт", Reward = 20, GoalValue = 400, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🏠 Житло", Description = "Витрати на житло/побут до 400 грн" },
        new Quest { Id = 1100, Title = "💪 Залізний імунітет", Reward = 12, GoalValue = 300, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "💊 Здоров'я", Description = "Витрати на здоров'я до 300 грн" },
        new Quest { Id = 1200, Title = "🥨 Дрібний чек", Reward = 10, GoalValue = 80, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🍕 Продукти", Description = "Купи щось смачне, вклавшись у 80 грн" },
        new Quest { Id = 1300, Title = "👟 Громадський активіст", Reward = 12, GoalValue = 50, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🚗 Транспорт", Description = "Витрати на транспорт до 50 грн" },
        new Quest { Id = 1400, Title = "💎 Справжня вигода", Reward = 10, GoalValue = 500, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🛒 Покупки", Description = "Великий шопінг, але не дорожче 500 грн" },
        new Quest { Id = 1500, Title = "🕹️ Цифровий детокс", Reward = 15, GoalValue = 1, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🎮 Розваги", Description = "0 витрат на ігри чи підписки сьогодні" },
        new Quest { Id = 1600, Title = "📉 Дно графіка", Reward = 20, GoalValue = 200, Type = financial_tracker.Models.QuestType.Saving, Description = "Загальні витрати за день до 200 грн (будь-які)" },
        new Quest { Id = 1700, Title = "🐈 Кіт-економ", Reward = 15, GoalValue = 300, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🍕 Продукти", Description = "Закупи продуктів не більше ніж на 300 грн" },
        new Quest { Id = 1800, Title = "🔋 Енергозбереження", Reward = 10, GoalValue = 100, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "🏠 Житло", Description = "Дрібні витрати на побут до 100 грн" },
        new Quest { Id = 1900, Title = "🏹 Цільовий постріл", Reward = 20, GoalValue = 1000, Type = financial_tracker.Models.QuestType.Saving, CategoryName = "💊 Здоров'я", Description = "Спортивний бюджет або аптека до 1000 грн" },
        new Quest { Id = 2000, Title = "🛑 Стоп-кран", Reward = 25, GoalValue = 1, Type = financial_tracker.Models.QuestType.Saving, Description = "Взагалі нічого не витрачай сьогодні!" }
    };
        }

        private string GetMotivationMessage()
        {
            string[] m = {
        "Твій гаманець каже дякую! 😺",
        "Ти сьогодні молодець!",
        "Strike — це твій контроль!",
        "Кожна гривня має значення!",
        "Маленькі кроки ведуть до великих заощаджень! 📈",
        "Твій майбутній «я» подякує тобі за сьогоднішню стриманість.",
        "Контроль фінансів — це свобода, а не обмеження! 💸",
        "Ти на правильному шляху до своєї фінансової мети.",
        "Дисципліна сьогодні — це капітал завтра.",
        "Гроші люблять рахунок, а Strike любить тебе! 😉",
        "Кіт схвалює твої фінансові рішення! 🐾",
        "Твій баланс виглядає привабливо, як і ти сьогодні!",
        "Тримай хвіст пістолетом, а гаманець — на замку! 🐈"
        };

            return m[new Random().Next(m.Length)];
        }

        public ActionResult Rating()
        {
            var userId = User.Identity.GetUserId<int>();

            var topUsers = db.Users
                .Where(u => !u.IsHiddenInRating || u.Id == userId)
                .OrderByDescending(u => u.TotalPoints)
                .Take(10)
                .ToList();

            var currentUser = db.Users.Find(userId);
            ViewBag.IsHidden = currentUser?.IsHiddenInRating ?? false;

            return View(topUsers);
        }

        [HttpPost]
        [Authorize]
        public ActionResult ToggleRatingVisibility()
        {
            var userId = User.Identity.GetUserId<int>();
            var user = db.Users.Find(userId);
            if (user != null)
            {
                user.IsHiddenInRating = !user.IsHiddenInRating;
                db.SaveChanges();
                return Json(new { success = true, isHidden = user.IsHiddenInRating });
            }
            return Json(new { success = false });
        }
    }
}