using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using static System.Net.Mime.MediaTypeNames;
using PersonnelWorkflow.Attributes;

namespace PersonnelWorkflow.Models
{
    public class UserAccount
    {
        public string Account { get; set; }
        public string Password { get; set; }
    }

    
}
