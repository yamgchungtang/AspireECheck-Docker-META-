using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("appendix_doc")]
    public partial class AppendixDoc
    {
        [Key]
        [Column("nilobid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Nilobid { get; set; } = null!;
        [Key]
        [Column("imageName")]
        [StringLength(30)]
        [Unicode(false)]
        public string ImageName { get; set; } = null!;
        [Column("imageType")]
        [StringLength(50)]
        [Unicode(false)]
        public string? ImageType { get; set; }
    }
}
