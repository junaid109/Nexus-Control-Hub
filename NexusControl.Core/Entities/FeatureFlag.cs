using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexusControl.Core.Entities
{
    public class FeatureFlag
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(50)]
        public string Key { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }

        [Column(TypeName = "jsonb")]
        public string? RulesJson { get; set; }
    }
}

