using System;
using System.ComponentModel.DataAnnotations;

namespace HelpDeskApplication.Models
{
    public class Book
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Title { get; set; }

        [Required]
        [StringLength(100)]
        public string Author { get; set; }

        [StringLength(20)]
        public string ISBN { get; set; }

        public int CopyCount { get; set; }

        public int AvailableCopyCount { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        public DateTime PublishDate { get; set; }

        [StringLength(50)]
        public string Publisher { get; set; }

        public bool IsAvailable => AvailableCopyCount > 0;
    }
} 