using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace financial_tracker.Models
{
    public enum QuestType
    {
        Saving,
        CountTransactions,
        NoTaxi
    }

    [Table("Quests")]
    public class Quest
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Title { get; set; }
        [Required]
        public int Reward { get; set; }
        [Required]
        public int GoalValue { get; set; }

        [NotMapped]
        public string Description { get; set; }
        [NotMapped]
        public QuestType Type { get; set; }
        [NotMapped]
        public string CategoryName { get; set; }
    }

    // Нова модель для збереження результатів
    [Table("CompletedQuests")]
    public class CompletedQuest
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        public int QuestId { get; set; }
        public DateTime CompletionDate { get; set; }
        public int PointsAwarded { get; set; }
    }
}