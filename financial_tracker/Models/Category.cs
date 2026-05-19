using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace financial_tracker.Models
{
    [Table("Categories")]
    public class Category
    {
        public Category()
        {
            Transactions = new HashSet<Transaction>();
        }

        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        public string Icon { get; set; }

        public string Color { get; set; }

        public virtual ICollection<Transaction> Transactions { get; set; }
    }
}